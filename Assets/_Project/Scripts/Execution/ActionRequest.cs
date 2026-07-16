using System;
using System.Collections.Generic;

namespace Guishan.Execution
{
    public class ActionRequest
    {
        public string action_id { get; set; }
        public string actor_id { get; set; }
        public string target_id { get; set; }
        public string source { get; set; }
        public float enqueue_time { get; set; }
        public int priority { get; set; }
        public string trace_id { get; set; }
        public Dictionary<string, string> string_args { get; set; } = new Dictionary<string, string>();
        public Dictionary<string, float> numeric_args { get; set; } = new Dictionary<string, float>();

        public ActionRequest(string actionId, string actorId, string targetId, string source, float enqueueTime, int priority = 0)
        {
            this.action_id = actionId;
            this.actor_id = actorId;
            this.target_id = targetId;
            this.source = source;
            this.enqueue_time = enqueueTime;
            this.priority = priority;
            this.trace_id = ExecutionTrace.GenerateTraceId(actorId); // C-20: 每个动作入队必须生成 trace_id
        }
    }
}
