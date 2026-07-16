using UnityEngine;
using Guishan.Box;
using Guishan.Execution.Recipe;

namespace Guishan.Execution
{
    /// <summary>
    /// M5 F2：本刀仅实现 equip-self（use_on + 点己）。
    /// C7：结果性效果经 UseOnRecipeCompiler；同批清 held 写 equipped，防幽灵双态。
    /// </summary>
    public class UseOnProcess : ActionProcessBase
    {
        private readonly WorldGraph _graph;
        private readonly ActionRequest _req;
        private string _onTarget;

        public override bool IsLongRunning => false;

        public UseOnProcess(ActionRequest req, WorldGraph graph)
            : base("use_on", req != null ? req.actor_id : null, req != null ? req.target_id : null, req != null ? req.trace_id : null)
        {
            _graph = graph;
            _req = req;
        }

        protected override void OnStartCore()
        {
            if (_req == null)
            {
                OnComplete(false, "self_target_invalid");
                return;
            }

            _onTarget = "self";
            if (_req.string_args != null && _req.string_args.TryGetValue("on", out var onArg) && !string.IsNullOrEmpty(onArg))
                _onTarget = onArg;

            if (!UseOnRecipeCompiler.CanUseOn(ActorId, TargetId, _graph, _onTarget, out string failureReason))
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

            if (!success)
            {
                Debug.LogWarning($"[UseOnProcess] equip-self failed: {reason}.");
                return;
            }

            if (!UseOnRecipeCompiler.TryCompile(ActorId, TargetId, _graph, _onTarget,
                    out System.Collections.Generic.List<WorldChange> changes, out string compileFail))
            {
                Debug.LogWarning($"[UseOnProcess] Compiler failed after validation: {compileFail}");
                return;
            }

            foreach (WorldChange change in changes)
                buffer.AddResultChange(change);

            Debug.Log($"[UseOnProcess] Equipped {TargetId} onto {ActorId} (equipped_item).");
        }
    }
}
