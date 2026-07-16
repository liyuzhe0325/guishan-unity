using System;
using UnityEngine;

namespace Guishan.Execution
{
    public class ExecutionTrace
    {
        private static int _sequence = 0;

        public string TraceId { get; private set; }
        public string ActionId { get; private set; }
        public string ActorId { get; private set; }
        public string TargetId { get; private set; }

        public float EnqueueTime { get; private set; }
        public float StartTime { get; private set; }
        public float EndTime { get; private set; }

        public int TickCount { get; private set; }
        public string InterruptReason { get; private set; }
        public bool Success { get; private set; }
        public string FailureReason { get; private set; }
        public int WorldChangesCount { get; private set; }

        public static string GenerateTraceId(string actorId)
        {
            int seq = System.Threading.Interlocked.Increment(ref _sequence);
            long timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            return $"{actorId}_{timestamp}_{seq}";
        }

        public void RecordEnqueued(string traceId, string actionId, string actorId, string targetId, float time)
        {
            TraceId = traceId;
            ActionId = actionId;
            ActorId = actorId;
            TargetId = targetId;
            EnqueueTime = time;
            StartTime = 0f;
            EndTime = 0f;
            TickCount = 0;
            InterruptReason = null;
            Success = false;
            FailureReason = null;
            WorldChangesCount = 0;
        }

        public void RecordStart(float time)
        {
            StartTime = time;
        }

        public void RecordTick()
        {
            TickCount++;
        }

        public void RecordWorldChange()
        {
            WorldChangesCount++;
        }

        public void RecordInterrupt(string reason)
        {
            InterruptReason = reason;
        }

        public void RecordEnd(bool success, string reason, float time)
        {
            Success = success;
            FailureReason = success ? null : reason;
            EndTime = time;
        }

        public override string ToString()
        {
            return $"[ExecutionTrace] ID: {TraceId}, Action: {ActionId}, Actor: {ActorId}, Target: {TargetId}, " +
                   $"Ticks: {TickCount}, Changes: {WorldChangesCount}, Success: {Success}, " +
                   $"Duration: {(EndTime > StartTime ? (EndTime - StartTime).ToString("F2") + "s" : "N/A")}" +
                   (string.IsNullOrEmpty(InterruptReason) ? "" : $", Interrupted: {InterruptReason}") +
                   (string.IsNullOrEmpty(FailureReason) ? "" : $", Failed: {FailureReason}");
        }
    }
}
