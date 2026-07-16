using UnityEngine;
using Guishan.Box;
using Guishan.Execution.Recipe;

namespace Guishan.Execution
{
    /// <summary>
    /// M5 F1/F2/F3：放下持有物、卸下 equipped_item，或放入容器（string_args.container_id）。
    /// C6：结果性效果经 DropRecipeCompiler。
    /// </summary>
    public class DropProcess : ActionProcessBase
    {
        private readonly WorldGraph _graph;
        private readonly ActionRequest _req;
        private float _dropX;
        private float _dropY;
        private float _dropZ;
        private string _containerId;
        private bool _intoContainer;

        public override bool IsLongRunning => false;

        public DropProcess(ActionRequest req, WorldGraph graph)
            : base("drop", req != null ? req.actor_id : null, req != null ? req.target_id : null, req != null ? req.trace_id : null)
        {
            _graph = graph;
            _req = req;
        }

        protected override void OnStartCore()
        {
            if (_req == null)
            {
                OnComplete(false, "invalid_destination");
                return;
            }

            if (_req.string_args != null &&
                _req.string_args.TryGetValue("container_id", out var containerId) &&
                !string.IsNullOrEmpty(containerId))
            {
                if (!DropRecipeCompiler.CanDropIntoContainer(ActorId, TargetId, containerId, _graph, out string containerFail))
                {
                    OnComplete(false, containerFail);
                    return;
                }

                _intoContainer = true;
                _containerId = containerId;
                OnComplete(true, "success");
                return;
            }

            float? x = null;
            float? y = null;
            float? z = null;
            if (_req.numeric_args != null)
            {
                if (_req.numeric_args.TryGetValue("x", out float xVal)) x = xVal;
                if (_req.numeric_args.TryGetValue("y", out float yVal)) y = yVal;
                if (_req.numeric_args.TryGetValue("z", out float zVal)) z = zVal;
            }

            if (!DropRecipeCompiler.CanDrop(ActorId, TargetId, _graph, x, y, z, out _, out string failureReason))
            {
                OnComplete(false, failureReason);
                return;
            }

            _intoContainer = false;
            _dropX = x.Value;
            _dropY = y.Value;
            _dropZ = z ?? 0f;
            OnComplete(true, "success");
        }

        protected override void OnTickCore(float deltaTime)
        {
        }

        protected override void OnCompleteCore(bool success, string reason)
        {
            var buffer = ActionScheduler.Instance.GetTransactionBuffer(ActorId);
            if (buffer == null) return;

            if (!success)
            {
                Debug.LogWarning($"[DropProcess] Failed to drop: {reason}.");
                return;
            }

            System.Collections.Generic.List<WorldChange> changes;
            string compileFail;
            if (_intoContainer)
            {
                if (!DropRecipeCompiler.TryCompileIntoContainer(ActorId, TargetId, _containerId, _graph,
                        out changes, out compileFail))
                {
                    Debug.LogWarning($"[DropProcess] Container compile failed after validation: {compileFail}");
                    return;
                }

                foreach (WorldChange change in changes)
                    buffer.AddResultChange(change);

                Debug.Log($"[DropProcess] Put item {TargetId} into container {_containerId}.");
                return;
            }

            if (!DropRecipeCompiler.TryCompile(ActorId, TargetId, _graph, _dropX, _dropY, _dropZ,
                    out changes, out compileFail))
            {
                Debug.LogWarning($"[DropProcess] Compiler failed after validation: {compileFail}");
                return;
            }

            foreach (WorldChange change in changes)
                buffer.AddResultChange(change);

            Debug.Log($"[DropProcess] Dropped item {TargetId} at ({_dropX}, {_dropY}, {_dropZ}).");
        }
    }
}
