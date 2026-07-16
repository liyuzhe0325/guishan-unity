using Guishan.Box;
using Guishan.Shared;

namespace Guishan.Brain.Perception
{
    /// <summary>
    /// 状态与能力条件评估器：判断目标的隐身、潜行以及感知者的破隐、阴阳眼等感官状态
    /// </summary>
    public class StateEvaluator : IConditionEvaluator
    {
        public string ConditionType => "state";

        public bool Evaluate(IReadOnlyWorldGraph graph, GraphNode conditionNode, PerceptionSnapshot perceiverSnapshot, GraphNode targetNode)
        {
            if (targetNode == null) return false;

            // 1. 隐身 (invisible) 与 破隐 (see_invisible) 校验
            if (targetNode.HasTag("invisible"))
            {
                if (!perceiverSnapshot.AbilityTags.Contains("see_invisible"))
                {
                    // 目标隐身，感知者无破隐能力，不可感知
                    return false;
                }
            }

            // 2. 鬼魂/亡灵 (ghost) 与 灵视/阴阳眼 (ghost_sight) 校验
            if (targetNode.HasTag("ghost"))
            {
                if (!perceiverSnapshot.AbilityTags.Contains("ghost_sight"))
                {
                    // 目标是虚体，感知者无阴阳眼，不可感知
                    return false;
                }
            }

            // 3. 潜行 (stealth) 属性对比
            float targetStealth = targetNode.GetNumericProp("stealth", 0f);
            if (targetStealth > 0f)
            {
                // 读取感知者的侦测加成 (默认为 0)
                perceiverSnapshot.AbilityProps.TryGetValue("perception_bonus", out float perceptionBonus);

                // 如果目标潜行值大于感知者感知奖励（警觉状态 alert_level > 50 会临时加 20 点侦测）
                float effectivePerception = perceptionBonus + (perceiverSnapshot.AlertLevel > 50f ? 20f : 0f);
                if (targetStealth > effectivePerception)
                {
                    return false;
                }
            }

            // 4. 自定义的目标标签限制：例如该条件要求目标必须处于某个状态 (如 "dead" 或 "burning")
            string targetRequiredTag = conditionNode.GetStringProp("target_required_tag", null);
            if (!string.IsNullOrEmpty(targetRequiredTag))
            {
                if (!targetNode.HasTag(targetRequiredTag))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
