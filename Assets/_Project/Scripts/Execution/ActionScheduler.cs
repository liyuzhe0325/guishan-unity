using System;
using System.Collections.Generic;
using UnityEngine;
using Guishan.Box;
using Guishan.Brain.Feedback;
using Guishan.Brain.Planning;
using Guishan.Brain.Translation;

namespace Guishan.Execution
{
    // =============================================================================
    // 模块定位：Execution 执行过程机模块（DEC-063）· 顶层 Scripts/Execution/ · ≠规则④全文 · ≠第四运行时层
    // 职责：挂起队列 → 工厂造 IActionProcess → Tick 推进 → TransactionBuffer 提交写箱。
    // 关联：Brain/Translation（OrderBoard）Enqueue ActionRequest → 本 Scheduler → WorldGraph.ApplyChange。
    // 扩展：新原子动作 RegisterFactory(actionId, …)；域切片进程挂本 Scheduler，勿另开写图通道。
    // 红线：写箱只经批准路径；Buffer 外禁止散落 ApplyChange；View 严禁持有/调用写图；禁止回写 Translation。
    // 文档：execution-module-s1-memo.md · AtomicAction_Design.md · ARCHITECTURE_MAP.md
    // =============================================================================
    public class ActionScheduler
    {
        private static ActionScheduler _instance;
        public static ActionScheduler Instance => _instance ?? (_instance = new ActionScheduler());

        private readonly List<ActionRequest> _pendingQueue = new List<ActionRequest>();
        private readonly Dictionary<string, IActionProcess> _activeProcesses = new Dictionary<string, IActionProcess>();
        private readonly Dictionary<string, TransactionBuffer> _buffers = new Dictionary<string, TransactionBuffer>();

        private readonly Dictionary<string, Func<ActionRequest, IActionProcess>> _factories =
            new Dictionary<string, Func<ActionRequest, IActionProcess>>();

        private WorldGraph _graph;

        public IReadOnlyDictionary<string, IActionProcess> ActiveProcesses => _activeProcesses;
        public IReadOnlyList<ActionRequest> PendingQueue => _pendingQueue;

        private ActionScheduler()
        {
            // 默认注册 dummy 动作工厂
            RegisterFactory("dummy", req =>
            {
                bool neverComplete = req.string_args.TryGetValue("neverComplete", out var val) && val == "true";
                return new DummyProcess(req.actor_id, req.target_id, req.trace_id, neverComplete);
            });

            // 注册 move_to 和 pickup 动作工厂
            RegisterFactory("move_to", req => new MoveProcess(req, _graph));
            RegisterFactory("pickup", req => new PickupProcess(req.actor_id, req.target_id, req.trace_id, _graph));
            RegisterFactory("drop", req => new DropProcess(req, _graph));
            RegisterFactory("use_on", req => new UseOnProcess(req, _graph));
            RegisterFactory("consume", req => new ConsumeProcess(req.actor_id, req.target_id, req.trace_id, _graph));
        }

        public void Initialize(WorldGraph graph)
        {
            _graph = graph;
        }

        /// <summary>L5：PLAY-BASELINE / demo 断言用；不暴露图引用。</summary>
        public bool IsChannelReady
        {
            get { return _graph != null; }
        }

        public void RegisterFactory(string actionId, Func<ActionRequest, IActionProcess> factory)
        {
            if (string.IsNullOrEmpty(actionId) || factory == null) return;
            _factories[actionId.ToLower()] = factory;
        }

        public void EnqueueRequest(ActionRequest request)
        {
            if (request == null) return;
            _pendingQueue.Add(request);
            Debug.Log($"[ActionScheduler] Request enqueued: {request.action_id} for Actor: {request.actor_id}. Trace: {request.trace_id}.");
        }

        // C-07: ActionScheduler.Tick 必须传入 deltaTime
        public void Tick(float deltaTime)
        {
            if (_graph == null)
            {
                Debug.LogWarning("[ActionScheduler] WorldGraph is null! Initialize scheduler first.");
                return;
            }

            // Tick player order board to feed commands to scheduler
            PlayerOrderBoard.Instance.Tick(deltaTime);

            // 调用健康监护仪
            HealthMonitor.Instance.Tick();

            float currentTime = Time.time;

            // 1. 处理挂起队列超时 (C-28: pending request 等待超过 1 秒未启动，失败并报告 scheduler_backlog)
            for (int i = _pendingQueue.Count - 1; i >= 0; i--)
            {
                var req = _pendingQueue[i];
                if (currentTime - req.enqueue_time > 1.0f)
                {
                    _pendingQueue.RemoveAt(i);
                    ReportActionFailed(req.actor_id, req.action_id, req.trace_id, "scheduler_backlog");
                }
            }

            // 2. 启动可启动的动作 (C-27: active process 超过 50 时，新请求等待)
            int index = 0;
            while (_activeProcesses.Count < 50 && index < _pendingQueue.Count)
            {
                var req = _pendingQueue[index];

                // 如果当前 actor 已经有 active process，则不能启动，寻找下一个没有 active process 的 actor 的请求
                if (_activeProcesses.ContainsKey(req.actor_id))
                {
                    index++;
                    continue;
                }

                _pendingQueue.RemoveAt(index);
                StartProcess(req);
            }

            // 3. Tick 所有的运行中动作并处理完成情况
            // 为了安全，我们需要先拷贝运行中列表，避免 Tick 过程中因为 FinalizeProcess 造成 Collection Modified 异常
            var activeList = new List<IActionProcess>(_activeProcesses.Values);
            foreach (var process in activeList)
            {
                try
                {
                    process.Tick(deltaTime);
                    if (process.IsComplete)
                    {
                        FinalizeProcess(process, process.IsSuccess, process.Trace.FailureReason);
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[ActionScheduler] Error ticking process {process.ActionId} ({process.TraceId}): {ex}");
                    FinalizeProcess(process, false, "exception_" + ex.Message);
                }
            }

            // CR-040 窄修复：空闲 NPC 将 Planning 下一步送入 Scheduler
            NpcAutonomyDispatchBridge.TryDispatchIdleNpcs(_graph);
        }

        private void StartProcess(ActionRequest req)
        {
            IActionProcess process = null;
            string key = req.action_id.ToLower();
            if (_factories.TryGetValue(key, out var factory))
            {
                process = factory(req);
            }

            if (process == null)
            {
                ReportActionFailed(req.actor_id, req.action_id, req.trace_id, "unknown_action");
                return;
            }

            _activeProcesses[req.actor_id] = process;
            _buffers[req.actor_id] = new TransactionBuffer(req.actor_id, _graph);

            if (process.IsLongRunning)
            {
                BrainGate.Lock(req.actor_id);
            }

            process.OnStart();
        }

        // C-06: ActionScheduler 必须在完成后移除 active process 并清理 buffer
        public void FinalizeProcess(IActionProcess process, bool success, string reason)
        {
            if (process == null) return;

            string actorId = process.ActorId;

            // 1. 获取并提交/释放事务缓冲
            if (_buffers.TryGetValue(actorId, out var buffer))
            {
                buffer.FinalizeProcess(success);
                _buffers.Remove(actorId);
            }

            // 2. 移除活跃状态
            _activeProcesses.Remove(actorId);

            // 3. 释放脑层控制闸门
            if (process.IsLongRunning)
            {
                BrainGate.Unlock(actorId);
            }

            // 4. 报告结果给决策层
            if (success)
            {
                ReportActionCompleted(actorId, process.ActionId, process.TraceId);
            }
            else
            {
                ReportActionFailed(actorId, process.ActionId, process.TraceId, reason);
            }
        }

        public TransactionBuffer GetTransactionBuffer(string actorId)
        {
            return _buffers.TryGetValue(actorId, out var buf) ? buf : null;
        }

        public void CancelAllActiveProcesses(InterruptReason reason)
        {
            var activeList = new List<IActionProcess>(_activeProcesses.Values);
            foreach (var process in activeList)
            {
                process.Interrupt(reason);
                // 强制触发 finalize
                FinalizeProcess(process, false, reason.Code);
            }
            _activeProcesses.Clear();
            _buffers.Clear();
        }

        public bool InterruptProcess(string actorId, InterruptReason reason)
        {
            if (string.IsNullOrEmpty(actorId)) return false;
            if (_activeProcesses.TryGetValue(actorId, out var process))
            {
                process.Interrupt(reason);
                FinalizeProcess(process, false, reason.Code);
                return true;
            }
            return false;
        }

        public void ClearPendingRequests(string actorId)
        {
            if (string.IsNullOrEmpty(actorId)) return;
            for (int i = _pendingQueue.Count - 1; i >= 0; i--)
            {
                if (_pendingQueue[i].actor_id == actorId)
                {
                    _pendingQueue.RemoveAt(i);
                }
            }
        }

        public void InterruptAll(InterruptReason reason)
        {
            // L0 InterruptAll 增加 reset guard (Task 3)
            BrainGate.BeginReset();
            try
            {
                CancelAllActiveProcesses(reason);
            }
            finally
            {
                BrainGate.EndReset();
            }
        }

        private void ReportActionCompleted(string actorId, string actionId, string traceId)
        {
            Debug.Log($"[ReportActionCompleted] actor_id: {actorId}, action_id: {actionId}, trace_id: {traceId}");
            if (BrainGate.IsResetting)
            {
                Debug.Log($"[ActionScheduler] Suppressing replan report for {actorId} during L0 reset.");
                return;
            }
            PlanningManager.Instance.ReportComplete(actorId, actionId, 0f);
            TryProcessActionFeedback(actorId, actionId, rawSuccess: true, interrupted: false);
        }

        // C-08: ReportActionFailed 必须携带 actor_id / action_id / trace_id / reason
        private void ReportActionFailed(string actorId, string actionId, string traceId, string reason)
        {
            Debug.LogWarning($"[ReportActionFailed] actor_id: {actorId}, action_id: {actionId}, trace_id: {traceId}, reason: {reason}");
            if (BrainGate.IsResetting)
            {
                Debug.Log($"[ActionScheduler] Suppressing replan report for {actorId} during L0 reset.");
                return;
            }
            PlanningManager.Instance.ReportFailed(actorId, actionId, reason);
            TryProcessActionFeedback(actorId, actionId, rawSuccess: false, interrupted: true);
        }

        // Eng-Clean CR-041：完成/失败回灌 Feedback 流水线
        private void TryProcessActionFeedback(string actorId, string actionId, bool rawSuccess, bool interrupted)
        {
            var graph = _graph ?? WorldGraphLocator.Active;
            if (graph == null || string.IsNullOrEmpty(actorId))
            {
                return;
            }

            string actionType = ResolveFeedbackActionType(actionId);
            FeedbackManager.Instance.ProcessActionFeedback(
                graph,
                actorId,
                actionId ?? string.Empty,
                actionType,
                rawSuccess,
                string.Empty,
                string.Empty,
                0f,
                interrupted,
                null,
                Time.time);
        }

        private static string ResolveFeedbackActionType(string actionId)
        {
            if (string.IsNullOrEmpty(actionId)) return "generic";
            if (actionId.StartsWith("move")) return "move";
            if (actionId == "pickup" || actionId == "obtain") return "pickup";
            if (actionId == "drop") return "drop";
            if (actionId == "use_on" || actionId == "consume") return "interact";
            return actionId;
        }

        public void Clear()
        {
            _pendingQueue.Clear();
            _activeProcesses.Clear();
            _buffers.Clear();
        }
    }
}
