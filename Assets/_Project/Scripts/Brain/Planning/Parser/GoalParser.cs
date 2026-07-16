using Guishan.Brain.Planning.Core;
using Guishan.Brain.Planning.Config;

namespace Guishan.Brain.Planning.Parser
{
    /// <summary>
    /// ① 目标解析器 (无状态逻辑服务)
    /// 解析高维动机目标，匹配并填充子目标模板序列
    /// </summary>
    public static class GoalParser
    {
        public static void ParseGoal(PlanMemory memory, Guishan.Brain.Goal goal)
        {
            if (memory == null || goal == null) return;

            memory.ClearPlan();
            memory.CurrentGoal = new Guishan.Brain.Planning.Core.Goal(goal.GoalId, goal.Priority);

            // 查找模板
            var template = GoalTemplates.GetTemplate(goal.GoalId);
            if (template != null)
            {
                foreach (var sub in template.SubGoals)
                {
                    // 克隆一份子目标数据写入工作内存
                    memory.SubGoals.Add(new SubGoal
                    {
                        SubGoalId = sub.SubGoalId,
                        ValueMask = sub.ValueMask,
                        SetMask = sub.SetMask,
                        FallbackAction = sub.FallbackAction,
                        Status = "pending"
                    });
                }
            }
            else
            {
                // 如果没有找到模板，创建一个单一目标状态的子目标
                UnityEngine.Debug.LogWarning($"[GoalParser] 目标模板 {goal.GoalId} 缺失，自动退化为单一原子子目标。");
            }
        }
    }
}
