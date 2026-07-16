using System;
using System.Collections.Generic;

namespace Guishan.Brain.Feedback.Core
{
    /// <summary>
    /// 反馈层处理的输出结果包装类，供第4层和第5层进行多格式分发
    /// </summary>
    public class FeedbackResult
    {
        public string NpcId { get; set; }
        public string ActionType { get; set; }

        // 信心与信任变更
        public float ConfidenceDelta { get; set; }
        public float WorldTrustDelta { get; set; }

        // 扭曲属性
        public bool Distorted { get; set; }
        public string AlternativeNarrative { get; set; } // 替代叙事文本

        // 幻觉标记 (真实ID -> 错认描述)
        public string HallucinationTargetId { get; set; }
        public string HallucinationDescription { get; set; }
        public float HallucinationDuration { get; set; }

        // 状态改变
        public bool TriggeredCowering { get; set; }
        public bool TriggeredEnemyToAll { get; set; }

        public void Clear()
        {
            NpcId = null;
            ActionType = null;
            ConfidenceDelta = 0f;
            WorldTrustDelta = 0f;
            Distorted = false;
            AlternativeNarrative = null;
            HallucinationTargetId = null;
            HallucinationDescription = null;
            HallucinationDuration = 0f;
            TriggeredCowering = false;
            TriggeredEnemyToAll = false;
        }
    }
}
