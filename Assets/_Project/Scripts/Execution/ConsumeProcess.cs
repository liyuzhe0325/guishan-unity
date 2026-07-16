using UnityEngine;
using Guishan.Box;

namespace Guishan.Execution
{
    public class ConsumeProcess : ActionProcessBase
    {
        private readonly WorldGraph _graph;

        public override bool IsLongRunning => false;

        public ConsumeProcess(string actorId, string targetId, string traceId, WorldGraph graph)
            : base("consume", actorId, targetId, traceId)
        {
            _graph = graph;
        }

        protected override void OnStartCore()
        {
            var result = AtomicActionExecutor.Execute(ActionId, "consume", ActorId, TargetId, _graph);
            OnComplete(result.Success, string.IsNullOrEmpty(result.FailureReason) ? "success" : result.FailureReason);
        }

        protected override void OnTickCore(float deltaTime)
        {
        }

        protected override void OnCompleteCore(bool success, string reason)
        {
            if (success)
            {
                Debug.Log($"[ConsumeProcess] Successfully consumed item {TargetId} by {ActorId}.");
            }
            else
            {
                Debug.LogWarning($"[ConsumeProcess] Failed to consume item {TargetId}: {reason}.");
            }
        }
    }
}
