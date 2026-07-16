using System.Collections.Generic;
using UnityEngine;
using Guishan.Box;
using Guishan.Execution.Recipe;

namespace Guishan.Execution
{
    public class PickupProcess : ActionProcessBase
    {
        private readonly WorldGraph _graph;

        public override bool IsLongRunning => false;

        public PickupProcess(string actorId, string targetId, string traceId, WorldGraph graph)
            : base("pickup", actorId, targetId, traceId)
        {
            _graph = graph;
        }

        protected override void OnStartCore()
        {
            if (!PickupRecipeCompiler.CanPickup(ActorId, TargetId, _graph, out string failureReason))
            {
                OnComplete(false, failureReason);
                return;
            }

            OnComplete(true, "success");
        }

        protected override void OnTickCore(float deltaTime)
        {
        }

        protected override void OnCompleteCore(bool success, string reason)
        {
            var buffer = ActionScheduler.Instance.GetTransactionBuffer(ActorId);
            if (buffer == null) return;

            if (success)
            {
                if (!PickupRecipeCompiler.TryCompile(ActorId, TargetId, _graph, out List<WorldChange> changes, out string compileFail))
                {
                    Debug.LogWarning($"[PickupProcess] Compiler failed after validation: {compileFail}");
                    return;
                }

                foreach (WorldChange change in changes)
                    buffer.AddResultChange(change);

                buffer.CleanupReservation(TargetId, "reserved_by");
                buffer.CleanupReservation(TargetId, "occupied_by");

                Debug.Log($"[PickupProcess] Successfully picked up item {TargetId} into backpack.");
            }
            else
            {
                Debug.LogWarning($"[PickupProcess] Failed to pick up: {reason}.");
            }
        }
    }
}
