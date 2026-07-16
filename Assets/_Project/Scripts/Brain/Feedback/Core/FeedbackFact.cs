using System;
using System.Collections.Generic;

namespace Guishan.Brain.Feedback.Core
{
    public enum FeedbackResultState
    {
        Success,
        Failure,
        PartialSuccess
    }

    /// <summary>
    /// 客观事实包 (由第1层输出的只读共享引用锚点，不执行数据复制与序列化)
    /// </summary>
    public class FeedbackFact
    {
        public string ActionId { get; set; }
        public string ActionType { get; set; } // "combat", "gather", "social", "move", "craft"
        public FeedbackResultState Result { get; set; }
        public string TargetId { get; set; }
        public string LocationId { get; set; }
        public float SpentStamina { get; set; }
        public bool Interrupted { get; set; }

        // 额外事件原样透传
        public readonly List<string> ExtraEvents = new List<string>();

        public float Timestamp { get; set; } // 轮回内秒数

        public void Clear()
        {
            ActionId = null;
            ActionType = null;
            Result = FeedbackResultState.Failure;
            TargetId = null;
            LocationId = null;
            SpentStamina = 0f;
            Interrupted = false;
            ExtraEvents.Clear();
            Timestamp = 0f;
        }
    }
}
