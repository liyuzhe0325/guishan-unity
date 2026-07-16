using System;
using Guishan.Shared;

namespace Guishan.Brain.Memory
{
    public enum ShareMotivation
    {
        Warning,        // 警告他人（防范某人）
        Help,           // 帮助他人（共享好资源）
        Gossip,         // 闲聊八卦（拉近关系）
        Intimidation,   // 恐吓（施加威慑）
        Bonding,        // 拉近关系（示好）
        Manipulation    // 操纵（植入虚假认知）
    }

    public enum MemoryShareResult
    {
        Accepted,       // 完全接受
        Partial,        // 半信半疑 (强度减半)
        Rejected,       // 拒绝接受
        Distorted       // 扭曲 (情绪偏向或虚假细节)
    }

    /// <summary>
    /// 记忆共享传播事件的叙事承载记录
    /// </summary>
    public class MemoryShareEvent
    {
        public string EventId { get; set; }
        public GameTime Timestamp { get; set; }
        public string LocationId { get; set; }

        public string SourceId { get; set; }               // 分享者 NPC
        public string SourceMemoryId { get; set; }         // 源记忆 ID
        public ShareMotivation Motivation { get; set; }    // 分享动机

        public string TargetId { get; set; }               // 接收者 NPC
        public float AcceptanceRate { get; set; }          // 实际接受概率系数 (0-1)
        public MemoryShareResult Result { get; set; }      // 结算结果
        public string ResultingMemoryId { get; set; }      // 接收者在图中新生成的记忆ID
    }
}
