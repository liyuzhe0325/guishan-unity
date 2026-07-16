using System;
using System.Collections.Generic;

namespace Guishan.Brain.Planning.Core
{
    public enum PlanStatus
    {
        Active,
        Waiting,
        Blocked,
        Completed,
        Abandoned,
        Suspended
    }

    [Serializable]
    public class Goal
    {
        public string GoalId;
        public int Priority; // 1-10

        public Goal(string goalId, int priority = 5)
        {
            this.GoalId = goalId;
            this.Priority = priority;
        }
    }

    [Serializable]
    public class SubGoal
    {
        public string SubGoalId;
        public ulong ValueMask;
        public ulong SetMask;
        public string FallbackAction;
        public string Status; // "pending", "in_progress", "completed", "failed"
    }

    [Serializable]
    public class AtomicAction
    {
        public string ActionId;
        public string Status; // "pending", "in_progress", "completed", "failed"

        // 运动寻路等参数
        public string TargetRegion;
        public string TargetObjectId;

        public AtomicAction(string actionId, string region = null, string targetObj = null)
        {
            this.ActionId = actionId;
            this.Status = "pending";
            this.TargetRegion = region;
            this.TargetObjectId = targetObj;
        }
    }

    [Serializable]
    public class Plan
    {
        public string PlanId;
        public List<AtomicAction> Actions = new List<AtomicAction>();
        public int CurrentIndex = 0;
        public PlanStatus Status = PlanStatus.Active;
        public float TotalCost = 0f;
        public float CreatedAt = 0f;
    }
}
