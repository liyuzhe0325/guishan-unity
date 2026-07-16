using System.Collections.Generic;
using Guishan.Box;
using Guishan.Brain.Planning;
using Guishan.Brain.Planning.Core;
using Guishan.Brain.Narrative.Core;

namespace Guishan.Brain.Narrative.Executor
{
    // 见 BeatManager 模块头（③ 叙事 · 节拍执行/计划挂起还原）
    public static class BeatExecutor
    {
        // 🌟 静态快照备份表，保存被打断 NPC 的普通自主计划快照
        private static readonly Dictionary<string, Plan> suspendedPlans = new Dictionary<string, Plan>();
        private static readonly Dictionary<string, string> originalNpcGoals = new Dictionary<string, string>();

        public static void ExecuteStart(BeatDefinition def)
        {
            UnityEngine.Debug.Log($"[BeatExecutor] 开始执行剧情节拍: {def.BeatId} ({def.Name})");

            // 1. 引导包 (Guided) 原子操作注入
            if (def.ExecutionMode == BeatExecutionMode.Guided && def.GuidedPack != null)
            {
                var pack = def.GuidedPack;

                // 注入倾向氛围
                if (!string.IsNullOrEmpty(pack.TiltKey))
                {
                    GlobalTiltTable.SetTilt(pack.TiltKey, pack.TiltIntensity);
                }

                // 写入环境感知与记忆 (通过 CDC 拦截修改图数据库)
                var ruleEngine = RuleEngine.Instance;
                if (ruleEngine != null && ruleEngine.WorldGraph != null)
                {
                    var graph = ruleEngine.WorldGraph;

                    // 注入感知地块标签与描述
                    if (!string.IsNullOrEmpty(pack.LocationId) && !string.IsNullOrEmpty(pack.EnvTag))
                    {
                        graph.ApplyChange(new WorldChange
                        {
                            Type = ChangeType.ModifyStringProp,
                            NodeId = pack.LocationId,
                            Key = "narrative_env_tag",
                            StringValue = pack.EnvTag
                        });
                        graph.ApplyChange(new WorldChange
                        {
                            Type = ChangeType.ModifyStringProp,
                            NodeId = pack.LocationId,
                            Key = "narrative_env_desc",
                            StringValue = pack.EnvDescription
                        });
                    }

                    // 写入恐惧等感知记忆事件节点
                    if (!string.IsNullOrEmpty(pack.MemoryId))
                    {
                        graph.ApplyChange(new WorldChange
                        {
                            Type = ChangeType.AddNode,
                            NodeId = pack.MemoryId,
                            NodeType = "Event",
                            Category = "narrative_memory"
                        });
                        graph.ApplyChange(new WorldChange
                        {
                            Type = ChangeType.ModifyStringProp,
                            NodeId = pack.MemoryId,
                            Key = "description",
                            StringValue = pack.MemoryContent
                        });
                    }
                }
            }

            // 2. 强制包 (Forced) 原子操作注入
            if (def.ExecutionMode == BeatExecutionMode.Forced && def.ForcedPack != null)
            {
                var pack = def.ForcedPack;
                string npcId = pack.TargetNpcId;

                // 🌟 快照计划挂起：克隆并挂起原自主计划，避免结束后再次触发 GOAP 寻路
                var planMem = PlanningManager.Instance.GetPlanMemory(npcId);
                if (planMem != null && planMem.CurrentPlan != null)
                {
                    // 浅拷贝克隆
                    Plan currentPlan = planMem.CurrentPlan;
                    suspendedPlans[npcId] = currentPlan;
                    originalNpcGoals[npcId] = planMem.CurrentGoal?.GoalId;
                    UnityEngine.Debug.LogWarning($"[BeatExecutor] NPC {npcId} 自主计划被挂起暂存。");
                }

                // 注入 999 强制动机槽，并添加解释性记忆 (强制立刻起效)
                PlanningManager.Instance.SetGoal(npcId, new Goal(pack.GoalId, pack.Priority));

                // 写入解释性记忆 (让 NPC 能够回答“你为什么这样做？”)
                var graph = WorldGraphLocator.Active;
                if (graph != null && !string.IsNullOrEmpty(pack.ExplanatoryMemoryId))
                {
                    graph.ApplyChange(new WorldChange
                    {
                        Type = ChangeType.ModifyStringProp,
                        NodeId = npcId,
                        Key = "explanatory_motivation",
                        StringValue = pack.ExplanatoryMemoryContent
                    });
                }
            }
        }

        public static void PauseBeat(string beatId, BeatDefinition def)
        {
            UnityEngine.Debug.LogWarning($"[BeatExecutor] 剧情节拍被挂起暂停: {beatId}");
            // 暂停通常用于强制剧情，我们从心智层剔除它的 Goal
            if (def.ExecutionMode == BeatExecutionMode.Forced && def.ForcedPack != null)
            {
                string npcId = def.ForcedPack.TargetNpcId;
                var planMem = PlanningManager.Instance.GetPlanMemory(npcId);
                if (planMem != null)
                {
                    planMem.ClearPlan();
                }
            }
        }

        public static void ResumeBeat(string beatId, BeatDefinition def)
        {
            UnityEngine.Debug.Log($"[BeatExecutor] 恢复执行剧情节拍: {beatId}");
            if (def.ExecutionMode == BeatExecutionMode.Forced && def.ForcedPack != null)
            {
                // 再次下发强制目标
                string npcId = def.ForcedPack.TargetNpcId;
                PlanningManager.Instance.SetGoal(npcId, new Goal(def.ForcedPack.GoalId, def.ForcedPack.Priority));
            }
        }

        public static void ExecutePhaseOperation(string beatId, BeatPhase phase, WorldGraph graph)
        {
            UnityEngine.Debug.Log($"[BeatExecutor] 节拍 {beatId} 晋级至阶段: {phase.PhaseName}，执行动作: {phase.OperationType}");
            // 阶段性特定微调，例如在高峰期注入更高强度的倾向
            if (phase.OperationType == "apply_tilt" && !string.IsNullOrEmpty(phase.OperationParam))
            {
                string[] parts = phase.OperationParam.Split(':');
                if (parts.Length == 2 && float.TryParse(parts[1], out float intensity))
                {
                    GlobalTiltTable.SetTilt(parts[0], intensity);
                }
            }
        }

        public static void ExecuteEndCleanup(string beatId, BeatDefinition def, WorldGraph graph)
        {
            UnityEngine.Debug.Log($"[BeatExecutor] 开始执行节拍退场清理: {beatId}");

            // 1. 引导层清理
            if (def.ExecutionMode == BeatExecutionMode.Guided && def.GuidedPack != null)
            {
                var pack = def.GuidedPack;
                if (!string.IsNullOrEmpty(pack.TiltKey))
                {
                    GlobalTiltTable.RemoveTilt(pack.TiltKey);
                }

                // 移除感知环境标签与描述
                if (!string.IsNullOrEmpty(pack.LocationId))
                {
                    graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = pack.LocationId, Key = "narrative_env_tag", StringValue = "" });
                    graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = pack.LocationId, Key = "narrative_env_desc", StringValue = "" });
                }
            }

            // 2. 强制层清理：还原快照
            if (def.ExecutionMode == BeatExecutionMode.Forced && def.ForcedPack != null)
            {
                var pack = def.ForcedPack;
                string npcId = pack.TargetNpcId;

                // 🌟 快照计划无缝还原：恢复之前被打断的普通自主计划，避免 GOAP 重建！
                var planMem = PlanningManager.Instance.GetPlanMemory(npcId);
                if (planMem != null)
                {
                    planMem.ClearPlan();

                    if (suspendedPlans.TryGetValue(npcId, out var backupPlan))
                    {
                        planMem.CurrentPlan = backupPlan;
                        suspendedPlans.Remove(npcId);

                        if (originalNpcGoals.TryGetValue(npcId, out var originalGoalId) && !string.IsNullOrEmpty(originalGoalId))
                        {
                            planMem.CurrentGoal = new Guishan.Brain.Planning.Core.Goal(originalGoalId);
                            originalNpcGoals.Remove(npcId);
                        }

                        UnityEngine.Debug.Log($"[BeatExecutor] NPC {npcId} 成功恢复被打断前的普通计划 {backupPlan.PlanId}！无须 GOAP 寻路，直接无缝继续。");
                    }
                }

                // 移除解释性记忆属性
                graph.ApplyChange(new WorldChange
                {
                    Type = ChangeType.ModifyStringProp,
                    NodeId = npcId,
                    Key = "explanatory_motivation",
                    StringValue = ""
                });
            }
        }
    }
}
