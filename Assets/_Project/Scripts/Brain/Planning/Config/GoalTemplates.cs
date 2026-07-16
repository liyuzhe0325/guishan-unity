using System;
using System.Collections.Generic;
using Guishan.Brain.Planning.Core;

namespace Guishan.Brain.Planning.Config
{
    [Serializable]
    public class RawSubGoalDefinition
    {
        public string sub_goal_id;
        public List<string> target_state_keys = new List<string>();
        public List<bool> target_state_values = new List<bool>();
        public string fallback_action;
    }

    [Serializable]
    public class RawGoalTemplate
    {
        public string goal_id;
        public string display_name;
        public int default_priority = 5;
        public List<RawSubGoalDefinition> sub_goals = new List<RawSubGoalDefinition>();
    }

    public class GoalTemplate
    {
        public string GoalId;
        public string DisplayName;
        public int DefaultPriority;
        public List<SubGoal> SubGoals = new List<SubGoal>();
    }

    /// <summary>
    /// 全局目标分解模板库
    /// </summary>
    public static class GoalTemplates
    {
        private static readonly Dictionary<string, GoalTemplate> templates = new Dictionary<string, GoalTemplate>();

        public static void Initialize(List<RawGoalTemplate> rawList)
        {
            templates.Clear();
            foreach (var raw in rawList)
            {
                var temp = new GoalTemplate
                {
                    GoalId = raw.goal_id,
                    DisplayName = raw.display_name,
                    DefaultPriority = raw.default_priority
                };

                foreach (var rawSub in raw.sub_goals)
                {
                    var sub = new SubGoal
                    {
                        SubGoalId = rawSub.sub_goal_id,
                        FallbackAction = rawSub.fallback_action,
                        Status = "pending"
                    };

                    // 将 target_state 翻译为二进制掩码
                    Dictionary<string, bool> targetDict = new Dictionary<string, bool>();
                    for (int i = 0; i < rawSub.target_state_keys.Count; i++)
                    {
                        targetDict[rawSub.target_state_keys[i]] = rawSub.target_state_values[i];
                    }
                    StateRegistry.GetMasks(targetDict, out sub.ValueMask, out sub.SetMask);

                    temp.SubGoals.Add(sub);
                }

                templates[temp.GoalId] = temp;
            }
        }

        public static GoalTemplate GetTemplate(string goalId)
        {
            return templates.TryGetValue(goalId, out var temp) ? temp : null;
        }
    }
}
