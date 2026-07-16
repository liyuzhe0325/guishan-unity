using Guishan.Brain.Config;
using Guishan.Brain.Planning.Core;
using Guishan.Brain.Planning.Config;

namespace Guishan.Brain.Planning.Planner
{
    /// <summary>
    /// ⑤ 计划重评估器 (无状态逻辑服务)
    /// 监听动作失败、新目标打断及世界状态重大改变。在 replan_cooldown 冷却限制下做出重规划决策
    /// P3：冷却读 AdaptiveTunableGate 会话覆盖（若有），否则 NPCTypeConfig.ReplanCooldown
    /// </summary>
    public static class PlanReplanner
    {
        public static bool CheckNeedReplan(
            PlanMemory memory,
            ulong worldVal,
            ulong worldSet,
            NPCTypeConfig npcConfig,
            float currentTime,
            bool forceReplanNoCooldown)
        {
            if (memory == null) return false;

            // 1. 若当前完全无计划，或是已处于 Blocked/Abandoned 状态，强行触发规划 (无视冷却)
            if (memory.CurrentPlan == null ||
                memory.CurrentPlan.Status == PlanStatus.Blocked ||
                memory.CurrentPlan.Status == PlanStatus.Abandoned)
            {
                return true;
            }

            // 2. 强制性事件触发 (如执行层动作直接上报失败、决策层强塞目标)
            if (forceReplanNoCooldown)
            {
                return true;
            }

            // 3. 重规划冷却时间校验 (冷却期内拒绝世界状态变化触发的重规划，抑制震荡开销)
            //    P3：Effective = 会话覆盖 ?? 配置基线（默认不落盘）
            float baselineCooldown = npcConfig != null ? npcConfig.ReplanCooldown : 3.0f;
            float cooldown = AdaptiveTunableGate.GetEffective(
                AdaptiveTunableGate.KeyReplanCooldown,
                baselineCooldown);
            if (currentTime - memory.LastReplanTime < cooldown)
            {
                return false;
            }

            // 4. 世界物理状态重大变更检测：
            // 逆向遍历检查当前未执行的动作链，如果某个动作的前置条件，已被物理世界现状永久性打破 (如矿洞崩塌、工具被毁)
            // 则判定当前计划作废，必须触发重规划！
            Plan plan = memory.CurrentPlan;
            if (plan.Status == PlanStatus.Active && plan.CurrentIndex < plan.Actions.Count)
            {
                for (int i = plan.CurrentIndex; i < plan.Actions.Count; i++)
                {
                    string actionId = plan.Actions[i].ActionId;
                    ActionDefinition def = ActionLibrary.GetAction(actionId);
                    if (def != null)
                    {
                        // 二进制校验：如果该动作有必须要满足的前提，但在物理世界当前掩码中与所需相反且已被固定 (此处作简易状态非空判定)
                        // 举例：动作要求 has_tool_pickaxe 且物理世界 currentWorld 已经被设定为了 false
                        // (这里如果 setMask 设定了该位，但 valueMask 不符)
                        ulong requiredNotWorld = def.PreSetMask & (worldVal ^ def.PreValueMask) & worldSet;
                        if (requiredNotWorld != 0)
                        {
                            // 发现了前置条件无法在世界中达成，触发重规划
                            UnityEngine.Debug.LogWarning($"[PlanReplanner] NPC {memory.NpcId} 动作 {actionId} 的前置条件在物理世界中已失效，计划作废，触发冷却期重规划！");
                            return true;
                        }
                    }
                }
            }

            return false;
        }
    }
}
