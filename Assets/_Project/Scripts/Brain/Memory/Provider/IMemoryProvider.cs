using System.Collections.Generic;

namespace Guishan.Brain.Memory
{
    /// <summary>
    /// NPC 记忆系统统一外部查询与操作 API 契约
    /// </summary>
    public interface IMemoryProvider
    {
        /// <summary>
        /// 获取 NPC 的所有记忆，或指定目标（SubjectId/ObjectId）的记忆列表
        /// </summary>
        List<MemoryNode> GetMemories(string npcId, string targetId = null);

        /// <summary>
        /// 按动作/行为类型检索记忆
        /// </summary>
        List<MemoryNode> GetMemoriesByType(string npcId, string verbType);

        /// <summary>
        /// 按分类标签检索记忆
        /// </summary>
        List<MemoryNode> GetMemoriesByTag(string npcId, string tag);

        /// <summary>
        /// 检索最近若干 Ke (游戏刻) 内产生的新记忆
        /// </summary>
        List<MemoryNode> GetRecentMemories(string npcId, float durationKe);

        /// <summary>
        /// 按记忆节点 ID 精确获取记忆信息
        /// </summary>
        MemoryNode GetMemoryById(string npcId, string memoryId);

        /// <summary>
        /// 检索与某条记忆存在 associated_with 连边的关联联想记忆列表
        /// </summary>
        List<MemoryNode> GetAssociatedMemories(string npcId, string memoryId);

        /// <summary>
        /// 获取附着在指定地块载体上的所有记忆
        /// </summary>
        List<MemoryNode> GetMemoriesAtLocation(string locationId);

        /// <summary>
        /// 获取附着在指定物品道具载体上的所有记忆
        /// </summary>
        List<MemoryNode> GetMemoriesOnItem(string itemId);

        /// <summary>
        /// 主动抑制某条记忆（临时将其检索权重折算为 30%）
        /// </summary>
        void SuppressMemory(string npcId, string memoryId);

        /// <summary>
        /// 释放对某条记忆的抑制
        /// </summary>
        void ReleaseSuppression(string npcId, string memoryId);

        /// <summary>
        /// 向记忆提供使用反馈，成功则强化，失败则折损并倍化未来衰减速率
        /// outcome: "success" 或 "failure"
        /// </summary>
        void ProvideFeedback(string npcId, string memoryId, string outcome);

        /// <summary>
        /// 打印该 NPC 的记忆诊断明细报告
        /// </summary>
        string GetMemoryReport(string npcId);
    }
}
