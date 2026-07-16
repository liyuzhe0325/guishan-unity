using System;
using System.Collections.Generic;
using Guishan.Brain.Decision.Core;
using Guishan.Brain.Planning.Core;
using Guishan.Brain.Feedback.Core;

namespace Guishan.Brain.Trace.Core
{
    /// <summary>
    /// NPC 脑层全息时序快照 (全数据拷贝包)
    /// </summary>
    [Serializable]
    public class MindSnapshot
    {
        public string NpcId;
        public float Timestamp;

        // 🌟 决策层状态浅拷贝
        public DecisionState DecisionStateCopy;

        // 🌟 规划层计划数据深/浅拷贝
        public PlanMemory PlanMemoryCopy;

        // 🌟 反馈层信心数据浅拷贝
        public NPCMindData MindDataCopy;

        // 🌟 该时刻处于活跃的同位素标记
        public List<IsotopeMarker> ActiveMarkers = new List<IsotopeMarker>();

        public void Clear()
        {
            NpcId = null;
            Timestamp = 0f;
            DecisionStateCopy = null;
            PlanMemoryCopy = null;
            MindDataCopy = null;
            ActiveMarkers.Clear();
        }
    }
}
