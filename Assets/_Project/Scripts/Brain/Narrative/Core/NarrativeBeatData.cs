using System;
using System.Collections.Generic;

namespace Guishan.Brain.Narrative.Core
{
    public enum BeatExecutionMode
    {
        Guided,
        Forced
    }

    public enum ForcedOverrideMode
    {
        Immediate,
        Graceful,
        Conditional
    }

    [Serializable]
    public class GuidedPackage
    {
        public string TiltKey;             // 氛围倾向键 (如 "fear")
        public float TiltIntensity;        // 倾向值强度 (0.0~1.0)

        // 环境感知边注入
        public string LocationId;
        public string EnvTag;
        public string EnvDescription;

        // 记忆包注入
        public string MemoryId;
        public string MemoryContent;
    }

    [Serializable]
    public class ForcedPackage
    {
        public string TargetNpcId;
        public string GoalId;             // 强制动机槽的目标ID (如 "flee_to_safety")
        public int Priority = 999;

        public string ExplanatoryMemoryId;
        public string ExplanatoryMemoryContent; // “一种诡异的本能驱使我逃跑…”

        public ForcedOverrideMode OverrideMode = ForcedOverrideMode.Immediate;
        public bool PauseSelfMotivation = true;
    }

    [Serializable]
    public class BeatPhase
    {
        public string PhaseName;           // "warmup", "peak", "fade"
        public float Duration;             // 阶段时长 (秒)
        public string OperationType;       // "apply_tilt", "apply_tags", "inject_memory", "inject_goal"
        public string OperationParam;
    }

    [Serializable]
    public class BeatDefinition
    {
        public string BeatId;
        public string Name;
        public string Category;
        public BeatExecutionMode ExecutionMode;

        // 触发条件
        public List<string> TriggerConditionSignatures = new List<string>(); // "time:*", "player_pos:*"
        public float Cooldown = 5f;
        public bool OncePerEpoch = false;
        public bool OncePerGame = false;
        public bool PersistAcrossEpoch = false;

        public int Priority = 50;

        // 分包数据
        public GuidedPackage GuidedPack;
        public ForcedPackage ForcedPack;

        // 多阶段定义
        public List<BeatPhase> Phases = new List<BeatPhase>();
    }
}
