using System.Collections.Generic;
using Guishan.Box;

namespace Guishan.Brain.Perception
{
    /// <summary>
    /// NPC 一次感知求值后输出的完整感知数据集
    /// </summary>
    public class PerceptionResult
    {
        /// <summary>
        /// 能感知到的所有游戏实体（包括物品、其他NPC、地脉节点等）
        /// Key 为实体 ID，Value 为实体对应的 GraphNode
        /// </summary>
        public Dictionary<string, GraphNode> PerceivedEntities { get; } = new Dictionary<string, GraphNode>();

        /// <summary>
        /// 能感知到的所有物理/精神信号
        /// </summary>
        public List<GameSignal> PerceivedSignals { get; } = new List<GameSignal>();

        /// <summary>
        /// 威胁度实体评估列表。按威胁值从高到低排序。
        /// </summary>
        public List<GraphNode> Threats { get; } = new List<GraphNode>();

        /// <summary>
        /// 辅助线索/剧情情报列表。
        /// </summary>
        public List<GraphNode> Clues { get; } = new List<GraphNode>();

        public void AddEntity(GraphNode entity, float threatValue = 0f, bool isClue = false)
        {
            if (entity == null) return;
            if (!PerceivedEntities.ContainsKey(entity.Id))
            {
                PerceivedEntities[entity.Id] = entity;
            }

            if (threatValue > 0f && !Threats.Contains(entity))
            {
                Threats.Add(entity);
                // 威胁度降序排列
                Threats.Sort((a, b) => b.GetNumericProp("threat_level", 0f).CompareTo(a.GetNumericProp("threat_level", 0f)));
            }

            if (isClue && !Clues.Contains(entity))
            {
                Clues.Add(entity);
            }
        }

        public void AddSignal(GameSignal signal)
        {
            if (signal == null) return;
            PerceivedSignals.Add(signal);
        }

        public void Clear()
        {
            // 链式回收包含的所有池化信号对象
            for (int i = 0; i < PerceivedSignals.Count; i++)
            {
                PerceptionPool.Release(PerceivedSignals[i]);
            }
            PerceivedSignals.Clear();
            PerceivedEntities.Clear();
            Threats.Clear();
            Clues.Clear();
        }
    }
}
