using System.Collections.Generic;
using UnityEngine;

namespace Guishan.Brain.Feedback.Filter
{
    public enum EventUrgencyLevel
    {
        L0_Fatal,
        L1_High,
        L2_Medium,
        L3_Low,
        L4_Ignore
    }

    /// <summary>
    /// 第0层：事件筛选与关注度评级器 (无状态逻辑服务)
    /// 标准化事件输入并判定关注度级别。支持高频事件密度下的风暴保护，主动丢弃低关注事件
    /// </summary>
    public static class EventFilter
    {
        // 简单静态计数，记录 10 秒窗口内的事件戳，以判定风暴积压度
        private static readonly List<float> recentEventTimestamps = new List<float>();

        public static bool ShouldProcessEvent(
            string actionType,
            bool isFatalOrDamaged,
            float spentStamina,
            float currentTime,
            out EventUrgencyLevel level)
        {
            // 1. 清理过期时间戳
            recentEventTimestamps.RemoveAll(t => (currentTime - t) > 10.0f);

            // 2. 判定关注度级别
            if (isFatalOrDamaged || actionType == "combat")
            {
                level = EventUrgencyLevel.L0_Fatal;
            }
            else if (actionType == "gather")
            {
                level = EventUrgencyLevel.L1_High;
            }
            else if (actionType == "social" || actionType == "craft")
            {
                level = EventUrgencyLevel.L2_Medium;
            }
            else if (actionType == "move")
            {
                level = EventUrgencyLevel.L3_Low;
            }
            else
            {
                level = EventUrgencyLevel.L4_Ignore;
            }

            // 3. 风暴保护策略：近期事件密度评定
            recentEventTimestamps.Add(currentTime);
            int eventDensity = recentEventTimestamps.Count;

            if (eventDensity > 10) // 10秒内超过10个事件涌入反馈管道
            {
                if (level == EventUrgencyLevel.L3_Low || level == EventUrgencyLevel.L4_Ignore)
                {
                    // L3/L4 散步/闲逛低关注事件直接丢弃
                    return false;
                }

                if (level == EventUrgencyLevel.L2_Medium)
                {
                    // L2 减载 50% 丢弃，防止开销雪崩
                    return (Random.value > 0.5f);
                }
            }

            return level != EventUrgencyLevel.L4_Ignore; // L4 可忽略事件默认不处理
        }
    }
}
