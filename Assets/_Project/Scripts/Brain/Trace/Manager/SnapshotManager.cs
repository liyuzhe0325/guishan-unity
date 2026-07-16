using System.Collections.Generic;
using Guishan.Box;
using Guishan.Brain.Trace.Core;
using Guishan.Brain.Decision;
using Guishan.Brain.Decision.Core;
using Guishan.Brain.Planning;
using Guishan.Brain.Planning.Core;
using Guishan.Brain.Feedback;
using Guishan.Brain.Feedback.Core;

namespace Guishan.Brain.Trace.Manager
{
    /// <summary>
    /// 时序全息快照管理器 (主脑层 MRI 状态拍摄与回滚复原)
    /// </summary>
    public class SnapshotManager
    {
        private static SnapshotManager instance;
        public static SnapshotManager Instance => instance ?? (instance = new SnapshotManager());

        private readonly Dictionary<string, List<MindSnapshot>> npcSnapshotHistory = new Dictionary<string, List<MindSnapshot>>();
        private const int MaxSnapshotHistoryLimit = 120; // 自动滑窗上限，超出淘汰

        private SnapshotManager() {}

        public void Clear()
        {
            npcSnapshotHistory.Clear();
            TracePool.ReleaseAll();
        }

        public List<MindSnapshot> GetSnapshotHistory(string npcId)
        {
            if (npcSnapshotHistory.TryGetValue(npcId, out var list))
            {
                return list;
            }
            return new List<MindSnapshot>();
        }

        /// <summary>
        /// 1. 拍摄快照 (定时或事件触发，全脑状态 100% 克隆暂存)
        /// </summary>
        public MindSnapshot CreateSnapshot(string npcId, float time, WorldGraph graph)
        {
            var snap = TracePool.GetSnapshot();
            snap.NpcId = npcId;
            snap.Timestamp = time;

            // 🌟 决策层情境与状态浅克隆
            var decState = DecisionManager.Instance.GetDecisionState(npcId);
            if (decState != null)
            {
                snap.DecisionStateCopy = decState.Clone();
            }

            // 🌟 规划层 GOAP 与计划数据深克隆
            var planMem = PlanningManager.Instance.GetPlanMemory(npcId);
            if (planMem != null)
            {
                snap.PlanMemoryCopy = planMem.Clone();
            }

            // 🌟 反馈层多维信心数据浅克隆
            var mindData = FeedbackManager.Instance.GetNPCMindData(npcId);
            if (mindData != null)
            {
                snap.MindDataCopy = mindData.Clone();
            }

            // 🌟 收集当前活跃的同位素标记
            snap.ActiveMarkers = TraceManager.Instance.GetActiveMarkers(npcId);

            // 自动滚动滑窗淘汰：放入缓存，超出 120 个将最老的覆盖回收
            if (!npcSnapshotHistory.ContainsKey(npcId))
            {
                npcSnapshotHistory[npcId] = new List<MindSnapshot>();
            }

            var history = npcSnapshotHistory[npcId];
            history.Add(snap);

            if (history.Count > MaxSnapshotHistoryLimit)
            {
                // 超出上限，剔除并回收最老的那个 MindSnapshot 节点以消灭 GC
                var oldest = history[0];
                history.RemoveAt(0);
                // 注意：由于我们在池里用 activeList 追踪所有 active 实例，
                // 可以安全等下一次 ReleaseAll，或者此处直接让 oldest 被 GC，
                // 我们此处只做内存滑窗，在测试重设时一并 ReleaseAll
            }

            UnityEngine.Debug.Log($"[SnapshotManager] NPC {npcId} 于时间 {time:F1}s 成功生成全息心智快照，当前历史快照数: {history.Count}");
            return snap;
        }

        /// <summary>
        /// 2. 时空回溯回滚 (将暂存快照一键强灌覆盖回心脑元脑运行时，实现认知回档)
        /// </summary>
        public bool RollbackToSnapshot(string npcId, float targetTimestamp)
        {
            if (!npcSnapshotHistory.TryGetValue(npcId, out var history) || history.Count == 0)
            {
                UnityEngine.Debug.LogError($"[SnapshotManager] 未找到 NPC {npcId} 的任何历史快照记录，无法回溯！");
                return false;
            }

            // 寻找最接近 targetTimestamp 的那一个快照
            MindSnapshot targetSnap = null;
            float minDiff = float.MaxValue;
            foreach (var snap in history)
            {
                float diff = UnityEngine.Mathf.Abs(snap.Timestamp - targetTimestamp);
                if (diff < minDiff)
                {
                    minDiff = diff;
                    targetSnap = snap;
                }
            }

            if (targetSnap == null) return false;

            UnityEngine.Debug.LogWarning($"[SnapshotManager] 🌟 启动时空回溯！NPC {npcId} 正在回退至时间点: {targetSnap.Timestamp:F1}s");

            // 🌟 A. 覆盖恢复反馈层 MindData 信心数据
            if (targetSnap.MindDataCopy != null)
            {
                var curMind = FeedbackManager.Instance.GetNPCMindData(npcId);
                if (curMind != null)
                {
                    // 将备份值强灌覆盖回当前活跃 MindData
                    RestoreMindData(curMind, targetSnap.MindDataCopy);
                }
            }

            // 🌟 B. 覆盖恢复规划层 PlanMemory GOAP 计划
            if (targetSnap.PlanMemoryCopy != null)
            {
                var curPlan = PlanningManager.Instance.GetPlanMemory(npcId);
                if (curPlan != null)
                {
                    RestorePlanMemory(curPlan, targetSnap.PlanMemoryCopy);
                }
            }

            // 🌟 C. 覆盖恢复决策层 DecisionState 情境概率
            if (targetSnap.DecisionStateCopy != null)
            {
                var curDec = DecisionManager.Instance.GetDecisionState(npcId);
                if (curDec != null)
                {
                    RestoreDecisionState(curDec, targetSnap.DecisionStateCopy);
                }
            }

            UnityEngine.Debug.Log($"[SnapshotManager] NPC {npcId} 顺利回溯成功！所有心智状态、Goal 序列、五维信心及马尔可夫概率已完璧归赵。");
            return true;
        }

        private static void RestoreMindData(NPCMindData target, NPCMindData source)
        {
            target.CurrentCorruption = source.CurrentCorruption;
            target.LastEmotionalValence = source.LastEmotionalValence;
            target.LastEventTimestamp = source.LastEventTimestamp;
            target.ConsecutivePositiveEvents = source.ConsecutivePositiveEvents;
            target.ConsecutiveNegativeEvents = source.ConsecutiveNegativeEvents;
            target.TensionPool = source.TensionPool;
            target.LastTensionDecayTime = source.LastTensionDecayTime;
            target.CombatConfidence = source.CombatConfidence;
            target.GatherConfidence = source.GatherConfidence;
            target.SocialConfidence = source.SocialConfidence;
            target.MoveConfidence = source.MoveConfidence;
            target.CraftConfidence = source.CraftConfidence;
            target.WorldTrust = source.WorldTrust;
            target.IsCowering = source.IsCowering;
            target.CoweringDimension = source.CoweringDimension;
            target.DimensionFailStreak = source.DimensionFailStreak;
            target.IsEnemyToAll = source.IsEnemyToAll;
            target.HasPendingRegret = source.HasPendingRegret;
            target.RegretTriggerTime = source.RegretTriggerTime;
            target.RegretDimension = source.RegretDimension;
            target.RegretOriginalDelta = source.RegretOriginalDelta;
            target.RegretIntensity = source.RegretIntensity;
            target.RegretWeight = source.RegretWeight;
        }

        private static void RestorePlanMemory(PlanMemory target, PlanMemory source)
        {
            target.CurrentGoal = source.CurrentGoal != null ? new Guishan.Brain.Planning.Core.Goal(source.CurrentGoal.GoalId, source.CurrentGoal.Priority) : null;
            target.CurrentSubGoalIndex = source.CurrentSubGoalIndex;
            target.ReplanCount = source.ReplanCount;
            target.LastReplanTime = source.LastReplanTime;

            target.SubGoals.Clear();
            foreach (var sub in source.SubGoals)
            {
                target.SubGoals.Add(new SubGoal
                {
                    SubGoalId = sub.SubGoalId,
                    ValueMask = sub.ValueMask,
                    SetMask = sub.SetMask,
                    FallbackAction = sub.FallbackAction,
                    Status = sub.Status
                });
            }

            if (source.CurrentPlan != null)
            {
                target.CurrentPlan = new Plan
                {
                    PlanId = source.CurrentPlan.PlanId,
                    CurrentIndex = source.CurrentPlan.CurrentIndex,
                    Status = source.CurrentPlan.Status,
                    TotalCost = source.CurrentPlan.TotalCost,
                    CreatedAt = source.CurrentPlan.CreatedAt
                };
                foreach (var act in source.CurrentPlan.Actions)
                {
                    target.CurrentPlan.Actions.Add(new AtomicAction(act.ActionId, act.TargetRegion, act.TargetObjectId)
                    {
                        Status = act.Status
                    });
                }
            }
            else
            {
                target.CurrentPlan = null;
            }

            target.ActionAttemptHistory.Clear();
            foreach (var kvp in source.ActionAttemptHistory)
            {
                target.ActionAttemptHistory[kvp.Key] = kvp.Value;
            }
        }

        private static void RestoreDecisionState(DecisionState target, DecisionState source)
        {
            System.Array.Copy(source.SituationProbabilities, target.SituationProbabilities, SituationIndices.Count);
            target.SituationConfidence = source.SituationConfidence;
            target.WillLockTimeRemaining = source.WillLockTimeRemaining;
            target.CurrentLockedMotiveId = source.CurrentLockedMotiveId;
            target.CurrentMotiveFailStreak = source.CurrentMotiveFailStreak;
        }
    }
}
