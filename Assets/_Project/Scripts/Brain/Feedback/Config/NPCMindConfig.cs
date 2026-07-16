using System;

namespace Guishan.Brain.Feedback.Config
{
    [Serializable]
    public class NPCMindConfig
    {
        public string NpcId;

        // ===== 信心变化增益/减损系数 (实现性格特化) =====
        public float ConfidenceGainMultiplier = 0.3f;  // 成功信心上升乘数
        public float ConfidenceLossMultiplier = 0.4f;  // 失败信心下降乘数

        // ===== 后悔修正系数 =====
        public float RegretMinSeconds = 5.0f;           // 后悔延迟下限
        public float RegretMaxSeconds = 15.0f;          // 后悔延迟上限
        public float RegretRecoveryRatio = 0.2f;        // 后悔时信心回调比例 (10% - 30%)

        // ===== 蓄力池与污染判定 =====
        public float BaseTensionThreshold = 5.0f;       // 基础蓄力池扭曲阈值
        public float TensionDecayInterval = 10.0f;      // 蓄力池自然衰减频率 (秒)
        public float TensionDecayStep = 0.1f;           // 每次衰减的值

        // ===== 崩溃连锁阀值 =====
        public float CoweringThreshold = 0.2f;          // 触发畏缩的信心低线
        public float WorldTrustCollapseThreshold = 0.15f; // 触发万物皆敌的信任度低线
        public float WorldTrustRecoverThreshold = 0.3f;   // 解除万物皆敌的信任度线
    }
}
