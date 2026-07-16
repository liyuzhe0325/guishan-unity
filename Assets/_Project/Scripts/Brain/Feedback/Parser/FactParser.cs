using System.Collections.Generic;
using Guishan.Brain.Feedback.Core;

namespace Guishan.Brain.Feedback.Parser
{
    /// <summary>
    /// 第1层：客观事实解析器 (无状态逻辑服务)
    /// 提取物理事实，解析为成功/失败/部分成功三态，并组装为共享只读引用 facts
    /// </summary>
    public static class FactParser
    {
        public static FeedbackFact ParseFact(
            string actionId,
            string actionType,
            bool rawSuccess,
            string targetId,
            string locationId,
            float spentStamina,
            bool interrupted,
            List<string> extraEvents,
            float timestamp)
        {
            // 从对象池申领，消除 GC
            FeedbackFact fact = FeedbackPool.GetFact();

            fact.ActionId = actionId;
            fact.ActionType = actionType;
            fact.TargetId = targetId;
            fact.LocationId = locationId;
            fact.SpentStamina = spentStamina;
            fact.Interrupted = interrupted;
            fact.Timestamp = timestamp;

            if (extraEvents != null)
            {
                fact.ExtraEvents.AddRange(extraEvents);
            }

            // 结果三态映射逻辑
            if (rawSuccess)
            {
                // 如果成功但中途受到 L1/L2 等级别打断 (Interrupted) 或消耗了巨额体力 (spentStamina > 60)
                // 则客观判定为“部分成功 (PartialSuccess)”
                if (interrupted || spentStamina > 60f)
                {
                    fact.Result = FeedbackResultState.PartialSuccess;
                }
                else
                {
                    fact.Result = FeedbackResultState.Success;
                }
            }
            else
            {
                fact.Result = FeedbackResultState.Failure;
            }

            return fact;
        }
    }
}
