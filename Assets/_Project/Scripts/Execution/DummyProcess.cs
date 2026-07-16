using System;
using UnityEngine;

namespace Guishan.Execution
{
    public class DummyProcess : ActionProcessBase
    {
        private readonly bool _neverComplete;
        private int _ticksRun = 0;

        public override bool IsLongRunning => true;

        public DummyProcess(string actorId, string targetId, string traceId = null, bool neverComplete = false)
            : base("dummy", actorId, targetId, traceId)
        {
            _neverComplete = neverComplete;
        }

        protected override void OnStartCore()
        {
            Debug.Log($"[DummyProcess] Started for Actor: {ActorId}, Target: {TargetId}, Trace: {TraceId}.");
        }

        protected override void OnTickCore(float deltaTime)
        {
            _ticksRun++;
            Debug.Log($"[DummyProcess] Ticked: {_ticksRun}/10. Trace: {TraceId}.");

            if (!_neverComplete && _ticksRun >= 10)
            {
                OnComplete(true, "dummy_completed");
            }
        }

        protected override void OnCompleteCore(bool success, string reason)
        {
            Debug.Log($"[DummyProcess] Completed. Success: {success}, Reason: {reason}. Trace: {TraceId}.");
        }
    }
}
