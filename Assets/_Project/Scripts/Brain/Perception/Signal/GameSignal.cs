using System.Collections.Generic;

namespace Guishan.Brain.Perception
{
    /// <summary>
    /// 感知信号数据结构
    /// </summary>
    public class GameSignal
    {
        public string SignalId { get; set; }
        public string EmitterId { get; set; }

        /// <summary>
        /// 当前信号所在的地块ID
        /// </summary>
        public string LocationId { get; set; }

        /// <summary>
        /// 信号类型：sound, light, smell, miasma 等
        /// </summary>
        public string SignalType { get; set; }
        public string Key
        {
            get => SignalType;
            set => SignalType = value;
        }

        /// <summary>
        /// 信号强度（扩散和衰减基准）
        /// </summary>
        public float Intensity { get; set; }
        public float Value
        {
            get => Intensity;
            set => Intensity = value;
        }

        /// <summary>
        /// 该信号绑定的感知条件节点ID。接收者必须满足该条件才能感知到此信号。
        /// </summary>
        public string ConditionNodeId { get; set; }

        /// <summary>
        /// 信号的寿命（刻 Ke 为单位），每个 time_tick_ke 扣减 1。
        /// </summary>
        public float LifeTimeKe { get; set; }

        /// <summary>
        /// 信号携带的自定义 Payload 载荷
        /// </summary>
        public Dictionary<string, string> Payload { get; } = new Dictionary<string, string>();

        public GameSignal CloneWithIntensity(string targetLocId, float newIntensity)
        {
            var clone = new GameSignal
            {
                SignalId = this.SignalId + "_" + targetLocId,
                EmitterId = this.EmitterId,
                LocationId = targetLocId,
                SignalType = this.SignalType,
                Intensity = newIntensity,
                ConditionNodeId = this.ConditionNodeId,
                LifeTimeKe = this.LifeTimeKe
            };

            foreach (var kvp in this.Payload)
            {
                clone.Payload[kvp.Key] = kvp.Value;
            }

            return clone;
        }

        public void Clear()
        {
            SignalId = null;
            EmitterId = null;
            LocationId = null;
            SignalType = null;
            Intensity = 0f;
            ConditionNodeId = null;
            LifeTimeKe = 0f;
            Payload.Clear();
        }
    }
}
