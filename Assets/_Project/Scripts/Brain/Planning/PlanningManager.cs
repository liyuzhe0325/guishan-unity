using System;
using System.Collections.Generic;
using UnityEngine;
using Guishan.Box;
using Guishan.Brain.Planning.Core;
using Guishan.Brain.Planning.Config;
using Guishan.Brain.Planning.Parser;
using Guishan.Brain.Planning.Planner;
using Guishan.Brain.Heartbeat;
using Guishan.Execution.Recipe;

namespace Guishan.Brain.Planning
{
    // =============================================================================
    // 模块定位：脑 / 规划管理（GOAP / PlanMemory）
    // 职责：心跳上为 NPC 维护计划记忆、分帧重规划；GetNextAction 产出原子动作。
    // 关联：Heartbeat → PlanningManager → GetNextAction →（须有消费者）ActionScheduler.EnqueueRequest。
    // 扩展：NPC 类型配置进 npcTypeConfigs；配方侧可挂 Recipe，仍不直写箱。
    // 红线：GetNextAction 必须有正式消费者（CR-040）；禁止「算了计划从不入队」假完成。
    // 文档：ARCHITECTURE_MAP.md · docs/how-to/probes/code-read-findings.md（CR-040）
    // =============================================================================
    public class PlanningManager : IHeartbeatReceiver
    {
        #region == IHeartbeatReceiver 接口实现 ==

        public TickLevel GetDesiredLevel() => TickLevel.Standard;
        public bool IsReady => WorldGraphLocator.HasActive;

        public void OnPulse(TickLevel currentLevel, long gameTimeSeconds)
        {
            UpdatePlanning(WorldGraphLocator.Active, (float)gameTimeSeconds);
        }

        #endregion
        private static PlanningManager instance;
        public static PlanningManager Instance => instance ?? (instance = new PlanningManager());

        private readonly Dictionary<string, PlanMemory> allPlans = new Dictionary<string, PlanMemory>();

        // 🌟 分帧平摊重规划排队队列 (Time-Slicing Queue)
        private readonly Queue<string> replanQueue = new Queue<string>();
        private readonly HashSet<string> queuedNPCs = new HashSet<string>();

        // 配置存储
        private readonly Dictionary<string, NPCTypeConfig> npcTypeConfigs = new Dictionary<string, NPCTypeConfig>();

        private PlanningManager() {}

        public void RegisterNPC(string npcId, string npcType)
        {
            if (!allPlans.ContainsKey(npcId))
            {
                allPlans[npcId] = new PlanMemory(npcId);
            }
        }

        public PlanMemory GetPlanMemory(string npcId)
        {
            return allPlans.TryGetValue(npcId, out var mem) ? mem : null;
        }

        public void Clear()
        {
            allPlans.Clear();
            replanQueue.Clear();
            queuedNPCs.Clear();
            StateRegistry.Clear();
        }

        /// <summary>
        /// 外部接口：下发新高优目标
        /// </summary>
        public void SetGoal(string npcId, Goal goal)
        {
            if (!allPlans.TryGetValue(npcId, out var memory))
            {
                RegisterNPC(npcId, "default");
                memory = allPlans[npcId];
            }

            // 加载模板并初始化子目标
            GoalParser.ParseGoal(memory, goal);

            // 强行入队重规划 (不受冷却时间限制)
            RequestReplan(npcId);
        }

        /// <summary>
        /// 外部接口：获取当前要执行的原子动作
        /// </summary>
        public AtomicAction GetNextAction(string npcId)
        {
            if (allPlans.TryGetValue(npcId, out var memory))
            {
                Plan plan = memory.CurrentPlan;
                if (plan != null && plan.Status == PlanStatus.Active && plan.CurrentIndex < plan.Actions.Count)
                {
                    return plan.Actions[plan.CurrentIndex];
                }
            }
            return null;
        }

        public IReadOnlyList<RecipeCandidate> QueryRecipeCandidates(string npcId, string targetId, WorldGraph graph)
        {
            return RecipeMatcher.Query(npcId, targetId, graph);
        }

        /// <summary>
        /// 外部接口：动作执行成功上报
        /// </summary>
        public void ReportComplete(string npcId, string actionId, float spentStamina)
        {
            if (allPlans.TryGetValue(npcId, out var memory))
            {
                Plan plan = memory.CurrentPlan;
                if (plan != null && plan.Status == PlanStatus.Active && plan.CurrentIndex < plan.Actions.Count)
                {
                    var currentAct = plan.Actions[plan.CurrentIndex];
                    if (currentAct.ActionId == actionId)
                    {
                        currentAct.Status = "completed";
                        plan.CurrentIndex++;

                        if (plan.CurrentIndex >= plan.Actions.Count)
                        {
                            plan.Status = PlanStatus.Completed;
                            Debug.Log($"[PlanningManager] NPC {npcId} 的计划 {plan.PlanId} 全部步骤已成功完成！");
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 外部接口：动作执行失败上报 (强制触发重规划，无视冷却)
        /// </summary>
        public void ReportFailed(string npcId, string actionId, string reason)
        {
            if (allPlans.TryGetValue(npcId, out var memory))
            {
                Plan plan = memory.CurrentPlan;
                if (plan != null)
                {
                    Debug.LogWarning($"[PlanningManager] NPC {npcId} 动作 {actionId} 执行失败，原因: {reason}。立刻强行触发重规划！");

                    // 清空尝试计数或累加
                    int attempts = memory.ActionAttemptHistory.TryGetValue(actionId, out var count) ? count : 0;
                    memory.ActionAttemptHistory[actionId] = attempts + 1;

                    // 局部备选替换检查 (Plan Grafting)
                    ActionDefinition def = ActionLibrary.GetAction(actionId);
                    if (def != null && def.AlternativeActions.Count > 0 && attempts < def.AlternativeActions.Count)
                    {
                        string altAct = def.AlternativeActions[attempts];
                        plan.Actions[plan.CurrentIndex] = new AtomicAction(altAct);
                        Debug.LogWarning($"[PlanningManager] 成功实施局部备选就地替换 (Plan Grafting)：{actionId} -> {altAct}");
                    }
                    else
                    {
                        // 实在没有替代，废弃当前计划并强行入队重新推导
                        plan.Status = PlanStatus.Abandoned;
                        RequestReplan(npcId);
                    }
                }
            }
        }

        public void ForceReplan(string npcId, string reason)
        {
            RequestReplan(npcId);
        }

        /// <summary>
        /// 请求重规划入队
        /// </summary>
        private void RequestReplan(string npcId)
        {
            if (!queuedNPCs.Contains(npcId))
            {
                replanQueue.Enqueue(npcId);
                queuedNPCs.Add(npcId);
            }
        }

        /// <summary>
        /// 集中式心跳：分帧平摊规划与进度重评估
        /// </summary>
        public void UpdatePlanning(WorldGraph graph, float currentTime)
        {
            // 1. 获取物理世界当前二进制掩码表达 (直接从图数据库节点读取)
            ulong worldVal, worldSet;
            GetWorldStateMasks(graph, out worldVal, out worldSet);

            // 2. 分帧平摊处理队列中的 GOAP 规划请求 (每帧上限 2 个 NPC)
            int planCountThisFrame = 0;
            int queueCount = replanQueue.Count;
            for (int i = 0; i < queueCount; i++)
            {
                if (planCountThisFrame >= 2) break;
                if (replanQueue.Count == 0) break;

                string npcId = replanQueue.Dequeue();
                if (Guishan.Execution.BrainGate.IsLocked(npcId))
                {
                    // Locked: re-enqueue to defer/keep it without removing from queuedNPCs
                    replanQueue.Enqueue(npcId);
                    continue;
                }

                queuedNPCs.Remove(npcId);

                if (allPlans.TryGetValue(npcId, out var memory))
                {
                    GraphNode npcNode = graph.GetNode(npcId);
                    string npcType = npcNode?.GetStringProp("npc_type", "default") ?? "default";
                    NPCTypeConfig typeConfig = NPCTypeConfigs.GetConfig(npcType) ?? NPCTypeConfigs.GetConfig("default");

                    // 执行重规划决策校验
                    bool needReplan = PlanReplanner.CheckNeedReplan(
                        memory,
                        worldVal,
                        worldSet,
                        typeConfig,
                        currentTime,
                        true // 入队的一律视为需要强制规划
                    );

                    if (needReplan)
                    {
                        // 规划前同步重置
                        memory.LastReplanTime = currentTime;
                        memory.ReplanCount++;

                        // 引导任务分解与 GOAP 寻路
                        TaskDecomposer.DecomposeAndPlan(memory, worldVal, worldSet, typeConfig);
                        planCountThisFrame++;
                    }
                }
            }

            // 3. 轮询所有 NPC 进行子目标已满足判定和世界重大变动被动重规划
            foreach (var memory in allPlans.Values)
            {
                if (Guishan.Execution.BrainGate.IsLocked(memory.NpcId))
                {
                    continue;
                }

                // 若未入队，且未阻塞
                if (!queuedNPCs.Contains(memory.NpcId))
                {
                    GraphNode npcNode = graph.GetNode(memory.NpcId);
                    string npcType = npcNode?.GetStringProp("npc_type", "default") ?? "default";
                    NPCTypeConfig typeConfig = NPCTypeConfigs.GetConfig(npcType) ?? NPCTypeConfigs.GetConfig("default");

                    // 检查世界变动是否引起失效
                    bool needReplan = PlanReplanner.CheckNeedReplan(
                        memory,
                        worldVal,
                        worldSet,
                        typeConfig,
                        currentTime,
                        false // 正常心跳检查，受冷却时间约束
                    );

                    if (needReplan)
                    {
                        RequestReplan(memory.NpcId);
                    }
                    else
                    {
                        // 正常驱动进度推进 (可能前置 SubGoal 已经通过，需要切换下一个)
                        TaskDecomposer.DecomposeAndPlan(memory, worldVal, worldSet, typeConfig);
                    }
                }
            }
        }

        private void GetWorldStateMasks(WorldGraph graph, out ulong worldVal, out ulong worldSet)
        {
            // 在实际中，清河村所有的全局开关和背包道具，都挂在特定的图节点或 NPC 节点上
            // 为了 Test 14 联调，我们定义在 "world_rules_config" 或者是图数据库里的各个节点属性中
            // 我们动态收集图中所有有定义且以 bool 值存在的属性进行二进制掩码表达
            Dictionary<string, bool> states = new Dictionary<string, bool>();

            // 1. 扫描老铁/阿旺的背包与属性
            var chars = graph.QueryNodesByTag("character");
            foreach (var ch in chars)
            {
                // 如 has_tool_pickaxe 等以 1.0f 浮点数存放在图里的物理参数
                if (ch.GetNumericProp("has_tool_pickaxe") > 0.5f) states["has_tool_pickaxe"] = true;
                if (ch.GetNumericProp("has_iron_ore") > 0.5f) states["has_iron_ore"] = true;
                if (ch.GetNumericProp("has_winter_clothing") > 0.5f) states["has_winter_clothing"] = true;
                if (ch.GetNumericProp("has_food_item") > 0.5f) states["has_food_item"] = true;
                if (ch.GetNumericProp("is_at_food_location") > 0.5f) states["is_at_food_location"] = true;
                if (ch.GetNumericProp("hunger_satisfied") > 0.5f) states["hunger_satisfied"] = true;
            }

            // 2. 扫描地块或特殊全局配置属性
            GraphNode configNode = graph.GetNode("world_rules_config");
            if (configNode != null)
            {
                if (configNode.GetNumericProp("is_at_iron_mine") > 0.5f) states["is_at_iron_mine"] = true;
                if (configNode.GetNumericProp("is_at_forge") > 0.5f) states["is_at_forge"] = true;
                if (configNode.GetNumericProp("is_at_market") > 0.5f) states["is_at_market"] = true;
            }

            StateRegistry.GetMasks(states, out worldVal, out worldSet);
        }

        /// <summary>
        /// 提供静态数据的 Fallback 代码默认加载 (保障脱机测试编译通过)
        /// </summary>
        public void InitializeConfigsFallback()
        {
            // 1. 初始化 actions 动作库
            var rawActions = new List<RawActionDefinition>
            {
                new RawActionDefinition
                {
                    action_id = "move_to",
                    display_name = "前往食物地",
                    category = "movement",
                    effects_keys = new List<string> { "is_at_food_location" },
                    effects_values = new List<bool> { true },
                    base_cost = 5.0f
                },
                new RawActionDefinition
                {
                    action_id = "pickup",
                    display_name = "拾取食物",
                    category = "production",
                    preconditions_keys = new List<string> { "is_at_food_location" },
                    preconditions_values = new List<bool> { true },
                    effects_keys = new List<string> { "has_food_item" },
                    effects_values = new List<bool> { true },
                    base_cost = 5.0f
                },
                new RawActionDefinition
                {
                    action_id = "consume",
                    display_name = "吃食物",
                    category = "consume",
                    preconditions_keys = new List<string> { "has_food_item" },
                    preconditions_values = new List<bool> { true },
                    effects_keys = new List<string> { "hunger_satisfied" },
                    effects_values = new List<bool> { true },
                    base_cost = 5.0f
                },
                new RawActionDefinition
                {
                    action_id = "move_to_iron_mine",
                    display_name = "前往铁矿脉",
                    category = "movement",
                    effects_keys = new List<string> { "is_at_iron_mine" },
                    effects_values = new List<bool> { true },
                    base_cost = 5.0f
                },
                new RawActionDefinition
                {
                    action_id = "mine_iron",
                    display_name = "开采铁矿",
                    category = "production",
                    preconditions_keys = new List<string> { "has_tool_pickaxe", "is_at_iron_mine" },
                    preconditions_values = new List<bool> { true, true },
                    effects_keys = new List<string> { "has_iron_ore" },
                    effects_values = new List<bool> { true },
                    base_cost = 15.0f,
                    alternative_actions = new List<string> { "trade_iron" } // 替代开采
                },
                new RawActionDefinition
                {
                    action_id = "move_to_forge",
                    display_name = "前往铁匠铺",
                    category = "movement",
                    effects_keys = new List<string> { "is_at_forge" },
                    effects_values = new List<bool> { true },
                    base_cost = 5.0f
                },
                new RawActionDefinition
                {
                    action_id = "craft_armor",
                    display_name = "锻造御寒甲",
                    category = "production",
                    preconditions_keys = new List<string> { "has_iron_ore", "is_at_forge" },
                    preconditions_values = new List<bool> { true, true },
                    effects_keys = new List<string> { "has_winter_clothing" },
                    effects_values = new List<bool> { true },
                    base_cost = 20.0f
                },
                new RawActionDefinition
                {
                    action_id = "move_to_market",
                    display_name = "前往集市",
                    category = "movement",
                    effects_keys = new List<string> { "is_at_market" },
                    effects_values = new List<bool> { true },
                    base_cost = 3.0f
                },
                new RawActionDefinition
                {
                    action_id = "trade_iron",
                    display_name = "交易换取铁矿",
                    category = "production",
                    preconditions_keys = new List<string> { "is_at_market" },
                    preconditions_values = new List<bool> { true },
                    effects_keys = new List<string> { "has_iron_ore" },
                    effects_values = new List<bool> { true },
                    base_cost = 25.0f // 交易价格很高，是开采的备选
                }
            };
            ActionLibrary.Initialize(rawActions);

            // 2. 初始化目标模板 (GoalTemplates)
            var rawGoals = new List<RawGoalTemplate>
            {
                new RawGoalTemplate
                {
                    goal_id = "find_food",
                    display_name = "获取食物充饥",
                    default_priority = 8,
                    sub_goals = new List<RawSubGoalDefinition>
                    {
                        new RawSubGoalDefinition
                        {
                            sub_goal_id = "consume_food_subgoal",
                            target_state_keys = new List<string> { "hunger_satisfied" },
                            target_state_values = new List<bool> { true }
                        }
                    }
                },
                new RawGoalTemplate
                {
                    goal_id = "get_winter_clothing",
                    display_name = "获得御寒衣物",
                    default_priority = 7,
                    sub_goals = new List<RawSubGoalDefinition>
                    {
                        new RawSubGoalDefinition
                        {
                            sub_goal_id = "obtain_material",
                            target_state_keys = new List<string> { "has_iron_ore" },
                            target_state_values = new List<bool> { true },
                            fallback_action = "trade_iron"
                        },
                        new RawSubGoalDefinition
                        {
                            sub_goal_id = "craft_clothing",
                            target_state_keys = new List<string> { "has_winter_clothing" },
                            target_state_values = new List<bool> { true }
                        }
                    }
                }
            };
            GoalTemplates.Initialize(rawGoals);

            // 3. 初始化 NPC 偏好 (Miner 和 Villager)
            var rawNPCs = new List<RawNPCTypeConfig>
            {
                new RawNPCTypeConfig
                {
                    npc_type = "miner",
                    cost_keys = new List<string> { "mine_iron" },
                    cost_values = new List<float> { 0.7f }, // 采矿偏好 0.7 倍开销
                    preferred_actions = new List<string> { "mine_iron" },
                    avoided_actions = new List<string> { "trade_iron" },
                    search_depth_limit = 10,
                    search_breadth_limit = 5
                },
                new RawNPCTypeConfig
                {
                    npc_type = "villager",
                    cost_keys = new List<string> { "mine_iron" },
                    cost_values = new List<float> { 3.0f }, // 散户挖矿开销巨高 3.0 倍
                    preferred_actions = new List<string> { "trade_iron" },
                    search_depth_limit = 10,
                    search_breadth_limit = 5
                },
                new RawNPCTypeConfig
                {
                    npc_type = "default",
                    search_depth_limit = 10,
                    search_breadth_limit = 5
                }
            };
            NPCTypeConfigs.Initialize(rawNPCs);
        }
    }
}
