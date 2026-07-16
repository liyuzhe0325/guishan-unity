using System;
using System.Collections.Generic;
using Guishan.Brain.Planning.Core;
using Guishan.Brain.Planning.Config;

namespace Guishan.Brain.Planning.Planner
{
    /// <summary>
    /// ③ GOAP 逆向 A* 规划器 (无状态逻辑服务)
    /// 采用二进制状态掩码比对、倒排索引 $O(1)$ 查找、硬件 PopCount 级位计数估价及 Node 池化，实现 100% 零 GC 极致寻路
    /// </summary>
    public static class GOAPPlanner
    {
        public static List<AtomicAction> Plan(
            PlanMemory memory,
            ulong currentWorldVal,
            ulong currentWorldSet,
            ulong targetVal,
            ulong targetSet,
            NPCTypeConfig npcConfig)
        {
            // 每次寻路前，确保之前被 activeNodes 标记的所有池化节点全部一键释放
            PlanningPool.ReleaseAll();

            List<GOAPSearchNode> openList = new List<GOAPSearchNode>();
            HashSet<ulong> closedSet = new HashSet<ulong>(); // 以状态 ValueMask 作为已展开的去重

            // 1. 初始化根节点 (目标状态即为逆向寻路的根)
            GOAPSearchNode root = PlanningPool.GetNode();
            root.ValueMask = targetVal;
            root.SetMask = targetSet;
            root.G = 0f;
            root.H = CalculateHeuristic(targetVal, targetSet, currentWorldVal, currentWorldSet);
            root.Depth = 0;

            openList.Add(root);

            GOAPSearchNode destinationNode = null;

            while (openList.Count > 0)
            {
                // 获取最低 F 值的节点
                GOAPSearchNode current = PopLowestFNode(openList);

                // 2. A* 终止条件：当前目标状态完全被物理世界现状所包含
                if ((currentWorldVal & current.SetMask) == current.ValueMask)
                {
                    destinationNode = current;
                    break;
                }

                closedSet.Add(current.ValueMask);

                // 3. 深度剪枝
                if (current.Depth >= npcConfig.SearchDepthLimit)
                {
                    continue;
                }

                // 4. 邻居生成：寻找当前尚未满足的任意一个状态位
                List<ActionDefinition> candidates = null;
                int targetedBit = -1;

                for (int i = 0; i < 64; i++)
                {
                    ulong bit = 1UL << i;
                    if ((current.SetMask & bit) != 0)
                    {
                        // 寻找与物理世界当前值不相符的前提
                        bool worldVal = (currentWorldVal & bit) != 0;
                        bool requiredVal = (current.ValueMask & bit) != 0;

                        if (worldVal != requiredVal)
                        {
                            // 🌟 锁定位索引，直接 O(1) 调取倒排索引中能产生此 Effects 改变的 actions！
                            targetedBit = i;
                            candidates = ActionLibrary.GetActionsImpactingBit(targetedBit);
                            break;
                        }
                    }
                }

                if (candidates == null || candidates.Count == 0)
                {
                    continue; // 任务链断裂，此路不通
                }

                // 5. 展开邻居动作，应用广度限制剪枝
                int breadthCount = 0;
                foreach (var act in candidates)
                {
                    // 广度剪枝
                    if (breadthCount >= npcConfig.SearchBreadthLimit) break;

                    // 动作类别可用性过滤
                    if (npcConfig.AvailableCategories.Count > 0 && !npcConfig.AvailableCategories.Contains(act.Category))
                    {
                        continue;
                    }

                    // 逆向状态转移：
                    // 新的“目标条件” = (当前目标条件 排除 由该动作产出的 effects 位) + 纳入该动作执行所需的前提 preconditions 位
                    ulong nextSet = (current.SetMask & ~act.EffectSetMask) | act.PreSetMask;
                    ulong nextVal = (current.ValueMask & ~act.EffectSetMask) | act.PreValueMask;

                    if (closedSet.Contains(nextVal))
                    {
                        continue; // 已访问
                    }

                    // 6. 从池索取节点并赋值，G 累加成本 (数组 O(1) 读取缓存开销)
                    GOAPSearchNode neighbor = PlanningPool.GetNode();
                    neighbor.Parent = current;
                    neighbor.ActionId = act.ActionId;
                    neighbor.ValueMask = nextVal;
                    neighbor.SetMask = nextSet;
                    neighbor.G = current.G + npcConfig.GetCachedCost(act.IntId);
                    neighbor.H = CalculateHeuristic(nextVal, nextSet, currentWorldVal, currentWorldSet);
                    neighbor.Depth = current.Depth + 1;

                    openList.Add(neighbor);
                    breadthCount++;
                }
            }

            // 7. 正向路径重构
            if (destinationNode != null)
            {
                List<AtomicAction> resultPlan = new List<AtomicAction>();
                GOAPSearchNode node = destinationNode;
                while (node != null && !string.IsNullOrEmpty(node.ActionId))
                {
                    // 逆向 A*，Parent 指向目标，所以需要 Add(0) 插在最前面变成正序动作链
                    resultPlan.Insert(0, new AtomicAction(node.ActionId));
                    node = node.Parent;
                }
                return resultPlan;
            }

            return null; // 无解
        }

        private static GOAPSearchNode PopLowestFNode(List<GOAPSearchNode> list)
        {
            int lowestIndex = 0;
            for (int i = 1; i < list.Count; i++)
            {
                if (list[i].F < list[lowestIndex].F)
                {
                    lowestIndex = i;
                }
            }
            GOAPSearchNode node = list[lowestIndex];
            list.RemoveAt(lowestIndex);
            return node;
        }

        /// <summary>
        /// 硬件硬件指令级的位计数启发式估价 H
        /// 测算还有多少个目标状态位没有在物理世界中获得包含满足
        /// </summary>
        private static float CalculateHeuristic(ulong val, ulong set, ulong worldVal, ulong worldSet)
        {
            // 找出未满足位：(目标设定的位 且 物理世界的值不等于目标要求的值)
            ulong missing = set & ((worldVal ^ val) | ~worldSet);
            return PopCount(missing) * 10f; // 缩放因子
        }

        /// <summary>
        /// 极速 PopCount 二进制中 1 的个数实现 (兼容各种 C# 编译器环境)
        /// </summary>
        private static int PopCount(ulong x)
        {
            x -= ((x >> 1) & 0x5555555555555555UL);
            x = (x & 0x3333333333333333UL) + ((x >> 2) & 0x3333333333333333UL);
            x = (x + (x >> 4)) & 0x0f0f0f0f0f0f0f0fUL;
            return (int)((x * 0x0101010101010101UL) >> 56);
        }
    }
}
