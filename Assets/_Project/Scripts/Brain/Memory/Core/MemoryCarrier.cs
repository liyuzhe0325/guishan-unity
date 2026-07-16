namespace Guishan.Brain.Memory
{
    /// <summary>
    /// 记忆物理载体数据结构
    /// 支持将特定记忆附着在场景地点或实体物品上，当 NPC 靠近或感知时触发联想
    /// </summary>
    public class MemoryCarrier
    {
        public string CarrierType { get; set; }        // "location" / "item" / "npc" / "event"
        public string CarrierId { get; set; }          // 载体实体节点 ID
        public string MemoryId { get; set; }           // 关联的记忆节点 ID
        public float TransmissionRange { get; set; }    // 传播辐射范围 (米)
        public float PerceptionThreshold { get; set; }  // NPC 警觉度或感官必须越过的感知阈值
    }
}
