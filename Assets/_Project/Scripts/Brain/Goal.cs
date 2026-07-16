using System;
using System.Collections.Generic;

namespace Guishan.Brain
{
    [Serializable]
    public class Goal
    {
        public string Id;                  // 动机唯一 ID（如 "daily_forge", "flee_to_safety", "avenge_cat"）
        public int Priority;               // 优先级（数值越大越优先被大脑执行）
        public string TargetNodeId;        // 动机的目标节点ID（可选，如指向 "npc_widow"）

        // 动态配置的参数包
        public Dictionary<string, string> Params;

        public string GoalId
        {
            get => Id;
            set => Id = value;
        }

        public Goal(string id) : this(id, 5)
        {
        }

        public Goal(string id, int priority, string targetNodeId = null)
        {
            Id = id;
            Priority = priority;
            TargetNodeId = targetNodeId;
            Params = new Dictionary<string, string>();
        }

        public string GetParam(string key, string defaultValue = "")
        {
            return Params.TryGetValue(key, out string val) ? val : defaultValue;
        }

        public void SetParam(string key, string value)
        {
            Params[key] = value;
        }
    }
}
