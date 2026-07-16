using System.Collections.Generic;
using Guishan.Box;
using Guishan.Brain.Perception;

namespace Guishan.Brain.Decision.Core
{
    /// <summary>
    /// 只读决策合并输入上下文 (用于在无状态决策模块间传递环境、生理和关联记忆，零 GC 池化)
    /// </summary>
    public class DecisionContext
    {
        public string NpcId;

        // 感知与生理输入
        public PerceptionSnapshot PerceptionSnap;
        public float Stamina;
        public float HP;
        public float Wetness;
        public float Hunger;
        public string LocationId;

        // 关联记忆输入
        public readonly List<GraphNode> RetrievedMemories = new List<GraphNode>();

        public void Clear()
        {
            NpcId = null;
            PerceptionSnap = null;
            Stamina = 0f;
            HP = 0f;
            Wetness = 0f;
            Hunger = 0f;
            LocationId = null;
            RetrievedMemories.Clear();
        }
    }
}
