using System;
using UnityEngine;

namespace Guishan.Execution
{
    public abstract class ActionProcessBase : IActionProcess
    {
        private bool _completed = false;

        public string ActionId { get; protected set; }
        public string ActorId { get; protected set; }
        public string TargetId { get; protected set; }
        public string TraceId { get; protected set; }

        public bool IsComplete => _completed;
        public bool IsSuccess { get; private set; }

        public virtual bool IsLongRunning => false;
        public virtual bool IsTimeSensitive => true;

        public int TotalTickCount { get; private set; }
        public float AccumulatedTime { get; private set; }
        public ExecutionTrace Trace { get; private set; }

        protected ActionProcessBase(string actionId, string actorId, string targetId, string traceId = null)
        {
            ActionId = actionId;
            ActorId = actorId;
            TargetId = targetId;
            TraceId = string.IsNullOrEmpty(traceId) ? ExecutionTrace.GenerateTraceId(actorId) : traceId;

            Trace = new ExecutionTrace();
            // 假设入队时间为当前的实时时间
            Trace.RecordEnqueued(TraceId, ActionId, ActorId, TargetId, Time.time);
        }

        public void OnStart()
        {
            if (_completed) return;
            Trace.RecordStart(Time.time);
            OnStartCore();
        }

        public void Tick(float deltaTime)
        {
            if (_completed) return;
            TotalTickCount++;
            AccumulatedTime += deltaTime;
            Trace.RecordTick();
            OnTickCore(deltaTime);
        }

        public void Interrupt(InterruptReason reason)
        {
            if (_completed)
            {
                // C-29: Warning 日志必须带可检索前缀，例如 [ActionIdempotent]
                Debug.LogWarning($"[ActionIdempotent] Action already complete, ignoring interrupt from {reason?.Source} ({reason?.Code}).");
                return;
            }

            if (reason != null)
            {
                Trace.RecordInterrupt(reason.Code);
            }
            OnComplete(false, reason != null ? reason.Code : "interrupted");
        }

        public void OnComplete(bool success, string reason)
        {
            if (_completed)
            {
                Debug.LogWarning($"[ActionIdempotent] Action already completed. Silent ignore subsequent OnComplete call (success={success}, reason={reason}).");
                return;
            }

            _completed = true;
            IsSuccess = success;
            Trace.RecordEnd(success, reason, Time.time);

            try
            {
                OnCompleteCore(success, reason);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[ActionProcessBase] Error in OnCompleteCore: {ex}");
            }
        }

        protected abstract void OnStartCore();
        protected abstract void OnTickCore(float deltaTime);
        protected abstract void OnCompleteCore(bool success, string reason);
    }
}
