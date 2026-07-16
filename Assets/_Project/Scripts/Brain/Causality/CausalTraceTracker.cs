using System;
using System.Collections.Generic;
using UnityEngine;

namespace Guishan.Brain.Causality
{
    public class CausalTraceTracker
    {
        private static CausalTraceTracker _instance;
        public static CausalTraceTracker Instance => _instance ?? (_instance = new CausalTraceTracker());

        [Serializable]
        public class TraceRecord
        {
            public string timestamp;
            public string chain_id;
            public string marker_id;
            public int response_order;
            public string status; // "Success", "Failed", "Skipped", "Aborted"
            public string message;
        }

        // 时序滑窗：保留最近 100 条因果记录，防内存溢出
        private Queue<TraceRecord> _traceHistory = new Queue<TraceRecord>();
        private const int MaxHistoryCount = 100;

        public void RecordTrace(string chainId, string markerId, int order, string status, string log)
        {
            var record = new TraceRecord
            {
                timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"),
                chain_id = chainId,
                marker_id = markerId,
                response_order = order,
                status = status,
                message = log
            };

            _traceHistory.Enqueue(record);
            if (_traceHistory.Count > MaxHistoryCount)
            {
                _traceHistory.Dequeue(); // 淘汰老旧数据
            }

            // 输出 Debug 控制台日志
            if (status == "Failed")
            {
                Debug.LogError($"[因果断裂 ❌ {markerId}] 链 {chainId} 第 {order} 步执行失败! 详情: {log}");
            }
            else
            {
                Debug.Log($"[因果脉络 ➔ {markerId}] 链 {chainId} 第 {order} 步执行状态: {status}. {log}");
            }
        }

        public List<TraceRecord> GetHistory()
        {
            return new List<TraceRecord>(_traceHistory);
        }

        public void ClearHistory()
        {
            _traceHistory.Clear();
        }
    }
}
