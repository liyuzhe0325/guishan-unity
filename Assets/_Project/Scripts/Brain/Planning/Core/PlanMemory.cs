using System;
using System.Collections.Generic;

namespace Guishan.Brain.Planning.Core
{
    /// <summary>
    /// 运行时规划层数据容器 (纯数据，实现心脑分离，支持一键 JSON 序列化)
    /// </summary>
    [Serializable]
    public class PlanMemory
    {
        public string NpcId;

        public Goal CurrentGoal;
        public int CurrentSubGoalIndex = 0;
        public List<SubGoal> SubGoals = new List<SubGoal>();

        public Plan CurrentPlan;

        public int ReplanCount = 0;
        public float LastReplanTime = 0f;

        // 记录动作尝试次数，防死锁
        public readonly Dictionary<string, int> ActionAttemptHistory = new Dictionary<string, int>();

        public PlanMemory(string npcId)
        {
            this.NpcId = npcId;
        }

        public void ClearPlan()
        {
            CurrentPlan = null;
            CurrentSubGoalIndex = 0;
            SubGoals.Clear();
            ActionAttemptHistory.Clear();
        }

        public PlanMemory Clone()
        {
            var cloned = new PlanMemory(NpcId);
            cloned.CurrentSubGoalIndex = CurrentSubGoalIndex;
            cloned.ReplanCount = ReplanCount;
            cloned.LastReplanTime = LastReplanTime;

            if (CurrentGoal != null)
            {
                cloned.CurrentGoal = new Goal(CurrentGoal.GoalId, CurrentGoal.Priority);
            }

            foreach (var sub in SubGoals)
            {
                cloned.SubGoals.Add(new SubGoal
                {
                    SubGoalId = sub.SubGoalId,
                    ValueMask = sub.ValueMask,
                    SetMask = sub.SetMask,
                    FallbackAction = sub.FallbackAction,
                    Status = sub.Status
                });
            }

            if (CurrentPlan != null)
            {
                cloned.CurrentPlan = new Plan
                {
                    PlanId = CurrentPlan.PlanId,
                    CurrentIndex = CurrentPlan.CurrentIndex,
                    Status = CurrentPlan.Status,
                    TotalCost = CurrentPlan.TotalCost,
                    CreatedAt = CurrentPlan.CreatedAt
                };
                foreach (var act in CurrentPlan.Actions)
                {
                    cloned.CurrentPlan.Actions.Add(new AtomicAction(act.ActionId, act.TargetRegion, act.TargetObjectId)
                    {
                        Status = act.Status
                    });
                }
            }

            foreach (var kvp in ActionAttemptHistory)
            {
                cloned.ActionAttemptHistory[kvp.Key] = kvp.Value;
            }

            return cloned;
        }
    }
}
