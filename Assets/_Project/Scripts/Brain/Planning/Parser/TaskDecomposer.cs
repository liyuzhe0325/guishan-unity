using System.Collections.Generic;
using Guishan.Brain.Planning.Core;
using Guishan.Brain.Planning.Config;
using Guishan.Brain.Planning.Planner;

namespace Guishan.Brain.Planning.Parser
{
    /// <summary>
    /// ② 任务分解器 (无状态逻辑服务)
    /// 分层处理子目标的前置条件，当未达成时引导调用 GOAP 规划动作序列，无路时引导 Fallback
    /// </summary>
    public static class TaskDecomposer
    {
        public static void DecomposeAndPlan(
            PlanMemory memory,
            ulong worldVal,
            ulong worldSet,
            NPCTypeConfig npcConfig)
        {
            if (memory == null || memory.SubGoals.Count == 0) return;

            // 1. 寻找当前进行中的子目标索引
            int currentIndex = memory.CurrentSubGoalIndex;
            if (currentIndex >= memory.SubGoals.Count)
            {
                // 计划全部子目标已完成
                if (memory.CurrentPlan != null)
                {
                    memory.CurrentPlan.Status = PlanStatus.Completed;
                }
                return;
            }

            SubGoal currentSub = memory.SubGoals[currentIndex];

            // 2. 二进制位掩码判定：当前世界状态是否已达成该子目标的靶向要求
            bool alreadySatisfied = (worldVal & currentSub.SetMask) == currentSub.ValueMask;

            if (alreadySatisfied)
            {
                currentSub.Status = "completed";
                memory.CurrentSubGoalIndex++;
                UnityEngine.Debug.Log($"[TaskDecomposer] 子目标 {currentSub.SubGoalId} 已满足！移动到下一子目标。");

                // 递归推进到下一子目标
                DecomposeAndPlan(memory, worldVal, worldSet, npcConfig);
                return;
            }

            // 3. 若未达成，且目前动作计划为空 (或者计划已完成)，调用 GOAP 生成新步骤
            if (memory.CurrentPlan == null || memory.CurrentPlan.Status == PlanStatus.Completed)
            {
                currentSub.Status = "in_progress";

                // 调用 GOAP 逆向 A* 规划器
                List<AtomicAction> actions = GOAPPlanner.Plan(
                    memory,
                    worldVal,
                    worldSet,
                    currentSub.ValueMask,
                    currentSub.SetMask,
                    npcConfig
                );

                if (actions != null && actions.Count > 0)
                {
                    memory.CurrentPlan = new Plan
                    {
                        PlanId = $"plan_{memory.NpcId}_{UnityEngine.Random.Range(1000, 9999)}",
                        Actions = actions,
                        CurrentIndex = 0,
                        Status = PlanStatus.Active
                    };
                    UnityEngine.Debug.Log($"[TaskDecomposer] NPC {memory.NpcId} 的 GOAP 规划成功！生成了 {actions.Count} 步动作。");

                    // 🌟 拦截分裂：为生成的动作序列注册同位素级联分支标记
                    var activeMarkers = Guishan.Brain.Trace.Manager.TraceManager.Instance.GetActiveMarkers(memory.NpcId);
                    ulong parentId = activeMarkers.Count > 0 ? activeMarkers[activeMarkers.Count - 1].MarkerId : 0UL;

                    for (int i = 0; i < actions.Count; i++)
                    {
                        Guishan.Brain.Trace.Manager.TraceManager.Instance.RegisterBranch(
                            memory.NpcId,
                            parentId,
                            i,
                            actions[i].ActionId,
                            memory.LastReplanTime
                        );
                    }
                }
                else
                {
                    // 🌟 规划失败：检查 FallbackAction 替代方案
                    if (!string.IsNullOrEmpty(currentSub.FallbackAction))
                    {
                        var fallbackActions = new List<AtomicAction> { new AtomicAction(currentSub.FallbackAction) };
                        memory.CurrentPlan = new Plan
                        {
                            PlanId = $"plan_fallback_{memory.NpcId}",
                            Actions = fallbackActions,
                            CurrentIndex = 0,
                            Status = PlanStatus.Active
                        };
                        UnityEngine.Debug.LogWarning($"[TaskDecomposer] NPC {memory.NpcId} GOAP 寻路无解，降级执行 Fallback: {currentSub.FallbackAction}");
                    }
                    else
                    {
                        // 彻底阻塞
                        currentSub.Status = "failed";
                        memory.CurrentPlan = new Plan { Status = PlanStatus.Blocked };
                        UnityEngine.Debug.LogError($"[TaskDecomposer] NPC {memory.NpcId} 任务链断裂且无备选，规划彻底阻塞！");
                    }
                }
            }
        }
    }
}
