using System.Collections.Generic;

namespace Guishan.Execution
{
    public enum ActionType
    {
        Move,       // 移动前往
        Attack,     // 物理/技能攻击
        Gather,     // 采集/开采
        Smelt,      // 冶炼
        Rest,       // 休息恢复
        Interact    // 通用交互
    }

    /// <summary>
    /// 原子动作配置与执行期参数结构
    /// </summary>
    public class ActionData
    {
        public string ActionId { get; set; }
        public ActionType Type { get; set; }
        public string TargetId { get; set; }

        // 策划配置项
        public float BaseScore { get; set; }
        public float StaminaCost { get; set; }
        public float MinDistance { get; set; }
        public float MaxDistance { get; set; }

        // 动作链参数 (若上一动作为此 ID，则可形成动作链衔接)
        public string PredecessorActionId { get; set; }
        public float ComboBonus { get; set; }

        // 所需的特殊标签要求 (如需要具备 "pickaxe" 标签的矿镐边)
        public List<string> RequiredTags { get; } = new List<string>();

        // 执行期控制参数
        public Dictionary<string, float> Params { get; } = new Dictionary<string, float>();

        // 决策分析记录
        public float FinalScore { get; set; }
        public string SelectedReason { get; set; }
    }
}
