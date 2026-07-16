using System;

namespace Guishan.Brain.Decision.Core
{
    // 见 DecisionManager 模块头（③ 决策状态）
    public static class SituationIndices
    {
        public const int Threat = 0;
        public const int Social = 1;
        public const int Environment = 2;
        public const int Anomaly = 3;
        public const int Neutral = 4;
        public const int Count = 5;
    }

    /// <summary>
    /// 唯一运行时决策状态数据容器 (实现纯数据与逻辑解耦，支持存档/轮回重设)
    /// </summary>
    [Serializable]
    public class DecisionState
    {
        public string NpcId;

        // 五维情境概率分布向量 (Threat, Social, Environment, Anomaly, Neutral)
        public float[] SituationProbabilities = new float[SituationIndices.Count] { 0f, 0f, 0f, 0f, 1f };
        public float SituationConfidence = 0.5f;

        // 意志锁定机制 (Will Lock)
        public float WillLockTimeRemaining = 0f;
        public string CurrentLockedMotiveId = null;

        // 决策失败与退让计数 (用于回退层级)
        public int CurrentMotiveFailStreak = 0;

        public DecisionState(string npcId)
        {
            this.NpcId = npcId;
            ResetProbabilities();
        }

        public void ResetProbabilities()
        {
            for (int i = 0; i < SituationIndices.Count; i++)
            {
                SituationProbabilities[i] = (i == SituationIndices.Neutral) ? 1.0f : 0f;
            }
            SituationConfidence = 1.0f;
        }

        public DecisionState Clone()
        {
            var cloned = new DecisionState(NpcId);
            Array.Copy(this.SituationProbabilities, cloned.SituationProbabilities, SituationIndices.Count);
            cloned.SituationConfidence = SituationConfidence;
            cloned.WillLockTimeRemaining = WillLockTimeRemaining;
            cloned.CurrentLockedMotiveId = CurrentLockedMotiveId;
            cloned.CurrentMotiveFailStreak = CurrentMotiveFailStreak;
            return cloned;
        }
    }
}
