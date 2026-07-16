using System.Collections.Generic;
using Guishan.Box;

namespace Guishan.Brain.Perception
{
    /// <summary>
    /// 面向决策层的统一感知层入口 API 契约
    /// </summary>
    public interface IPerceptionProvider
    {
        /// <summary>
        /// 获取 NPC 当前能感知到的所有实体与信号数据集
        /// </summary>
        PerceptionResult GetPerception(string npcId);

        /// <summary>
        /// 获取当前感知到的所有威胁实体列表
        /// </summary>
        List<GraphNode> GetThreats(string npcId);

        /// <summary>
        /// 获取当前感知到的线索/信号列表
        /// </summary>
        List<GameSignal> GetClues(string npcId);

        /// <summary>
        /// 判断某个特定目标当前是否能被该 NPC 感知到
        /// </summary>
        bool GetTarget(string npcId, string targetId);

        /// <summary>
        /// 检查 NPC 是否处于被惊觉状态（例如感知到了高威胁实体）
        /// </summary>
        bool IsAlerted(string npcId);
    }
}
