using System;
using Guishan.Brain.Feedback.Config;

namespace Guishan.Brain.Feedback.Core
{
    // 见 FeedbackManager 模块头（③ 心智工作记忆 DTO）
    [Serializable]
    public class NPCMindData
    {
        public string NpcId;
        public bool HasDemonQualification;
        public float CurrentCorruption = 0f;

        public float CorruptionValue
        {
            get => CurrentCorruption;
            set => CurrentCorruption = value;
        }

        [NonSerialized]
        public NPCMindConfig Config = new NPCMindConfig();

        public float LastEmotionalValence = 0f;
        public float LastEventTimestamp = 0f;
        public int ConsecutivePositiveEvents = 0;
        public int ConsecutiveNegativeEvents = 0;
        public float TensionPool = 0f;
        public float LastTensionDecayTime = 0f;
        public float CombatConfidence = 0.5f;
        public float GatherConfidence = 0.5f;
        public float SocialConfidence = 0.5f;
        public float MoveConfidence = 0.5f;
        public float CraftConfidence = 0.5f;
        public float WorldTrust = 0.8f;
        public bool IsCowering = false;
        public string CoweringDimension = "";
        public int DimensionFailStreak = 0;
        public bool IsEnemyToAll = false;
        public bool HasPendingRegret = false;
        public float RegretTriggerTime = 0f;
        public string RegretDimension = "";
        public float RegretOriginalDelta = 0f;
        public float RegretIntensity = 0f;
        public float RegretWeight = 0f;

        public NPCMindData(string npcId, NPCMindConfig config = null)
        {
            NpcId = npcId;
            Config = config ?? new NPCMindConfig { NpcId = npcId };
        }

        public NPCMindData Clone()
        {
            return new NPCMindData(NpcId, Config)
            {
                HasDemonQualification = HasDemonQualification,
                CurrentCorruption = CurrentCorruption,
                LastEmotionalValence = LastEmotionalValence,
                LastEventTimestamp = LastEventTimestamp,
                ConsecutivePositiveEvents = ConsecutivePositiveEvents,
                ConsecutiveNegativeEvents = ConsecutiveNegativeEvents,
                TensionPool = TensionPool,
                LastTensionDecayTime = LastTensionDecayTime,
                CombatConfidence = CombatConfidence,
                GatherConfidence = GatherConfidence,
                SocialConfidence = SocialConfidence,
                MoveConfidence = MoveConfidence,
                CraftConfidence = CraftConfidence,
                WorldTrust = WorldTrust,
                IsCowering = IsCowering,
                CoweringDimension = CoweringDimension,
                DimensionFailStreak = DimensionFailStreak,
                IsEnemyToAll = IsEnemyToAll,
                HasPendingRegret = HasPendingRegret,
                RegretTriggerTime = RegretTriggerTime,
                RegretDimension = RegretDimension,
                RegretOriginalDelta = RegretOriginalDelta,
                RegretIntensity = RegretIntensity,
                RegretWeight = RegretWeight
            };
        }
    }
}
