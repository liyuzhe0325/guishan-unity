using System;
using System.Collections.Generic;
using UnityEngine;
using Guishan.Box;
using Guishan.Execution;

namespace Guishan.Brain.Translation
{
    // =============================================================================
    // 模块定位：脑 / 玩家改单板（队列 + Obtain 展开）
    // 职责：维护受控角色的 ActionRequest 队列；改单打断；Obtain 展开为 move→pickup 等后再喂给 Scheduler。
    // 关联：PlayerCommandRouter → PlayerOrderBoard.Tick → ActionScheduler.EnqueueRequest。
    // 扩展：新组合命令在此展开为 Golden 原子动作序列；单原子仍走 Scheduler 工厂。
    // 红线：本板不直接 ApplyChange；写箱只经 Scheduler 进程缓冲路径。
    // 文档：docs/reference/AtomicAction_Design.md · Object_Capability_Contract.md
    // =============================================================================
    public class PlayerOrderBoard
    {
        private static PlayerOrderBoard _instance;
        public static PlayerOrderBoard Instance => _instance ?? (_instance = new PlayerOrderBoard());

        private WorldGraph _graph;
        private readonly Dictionary<string, List<ActionRequest>> _actorQueues = new Dictionary<string, List<ActionRequest>>();

        public string ControlledActorId { get; set; } = "player";

        public void SetControlledActor(string actorId)
        {
            ControlledActorId = actorId;
        }

        public void Initialize(WorldGraph graph)
        {
            _graph = graph;
        }

        public void Clear()
        {
            _actorQueues.Clear();
        }

        public void Tick(float deltaTime)
        {
            if (_graph == null) return;

            // Tick for all actors that have queues
            foreach (var actorId in new List<string>(_actorQueues.Keys))
            {
                UpdateQueueExecution(actorId);
            }
        }

        public void SubmitMoveTo(string actorId, string targetId, float? x, float? y, float? z, bool queue)
        {
            if (_graph == null)
            {
                Debug.LogWarning("[PlayerOrderBoard] WorldGraph is null! Cannot submit move command.");
                return;
            }

            var request = new ActionRequest("move_to", actorId, targetId, "player_click", Time.time);
            if (x.HasValue) request.numeric_args["x"] = x.Value;
            if (y.HasValue) request.numeric_args["y"] = y.Value;
            if (z.HasValue) request.numeric_args["z"] = z.Value;

            if (!queue)
            {
                InterruptAndClearQueue(actorId);
            }

            EnqueueRequest(actorId, request);
        }

        public void SubmitObtain(string actorId, string targetId, bool queue)
        {
            if (_graph == null)
            {
                Debug.LogWarning("[PlayerOrderBoard] WorldGraph is null! Cannot submit obtain command.");
                return;
            }

            var actorNode = _graph.GetNode(actorId);
            var targetNode = _graph.GetNode(targetId);

            if (actorNode == null || targetNode == null)
            {
                Debug.LogWarning($"[PlayerOrderBoard] Cannot find actor {actorId} or target {targetId} in WorldGraph.");
                return;
            }

            // Horizonal distance calculation (X and Z plane)
            float ax = actorNode.GetNumericProp("x", actorNode.Position.x);
            float az = actorNode.GetNumericProp("z", actorNode.Position.z);
            float tx = targetNode.GetNumericProp("x", targetNode.Position.x);
            float tz = targetNode.GetNumericProp("z", targetNode.Position.z);
            float dist = Mathf.Sqrt((ax - tx) * (ax - tx) + (az - tz) * (az - tz));

            if (!queue)
            {
                InterruptAndClearQueue(actorId);
            }

            if (dist > 1.0f)
            {
                // Expand to move_to -> pickup
                var moveReq = new ActionRequest("move_to", actorId, targetId, "player_click", Time.time);
                var pickupReq = new ActionRequest("pickup", actorId, targetId, "player_click", Time.time);
                EnqueueRequest(actorId, moveReq);
                EnqueueRequest(actorId, pickupReq);
            }
            else
            {
                // Expand to pickup
                var pickupReq = new ActionRequest("pickup", actorId, targetId, "player_click", Time.time);
                EnqueueRequest(actorId, pickupReq);
            }
        }

        /// <summary>
        /// M5 F1/F2: drop first held item, or equipped_item if hands empty.
        /// Near click → drop; far click → move_to then drop.
        /// </summary>
        public void SubmitDrop(string actorId, float x, float y, float z, bool queue)
        {
            if (_graph == null)
            {
                Debug.LogWarning("[PlayerOrderBoard] WorldGraph is null! Cannot submit drop command.");
                return;
            }

            var actorNode = _graph.GetNode(actorId);
            if (actorNode == null)
            {
                Debug.LogWarning($"[PlayerOrderBoard] SubmitDrop: actor {actorId} missing.");
                return;
            }

            string itemId = null;
            if (queue)
            {
                itemId = PredictLastHeldItem(actorId);
            }

            if (string.IsNullOrEmpty(itemId))
            {
                var heldEdges = _graph.GetInEdges(actorId, "held_by");
                if (heldEdges != null && heldEdges.Count > 0)
                {
                    itemId = heldEdges[0].FromId;
                }
                else
                {
                    string equipped = actorNode.GetStringProp("equipped_item", "");
                    if (!string.IsNullOrEmpty(equipped))
                        itemId = equipped;
                }
            }

            if (string.IsNullOrEmpty(itemId))
            {
                Debug.LogWarning($"[PlayerOrderBoard] SubmitDrop: actor {actorId} holds nothing (not_holding).");
                return;
            }

            var dropReq = new ActionRequest("drop", actorId, itemId, "player_click", Time.time);
            dropReq.numeric_args["x"] = x;
            dropReq.numeric_args["y"] = y;
            dropReq.numeric_args["z"] = z;

            float ax = actorNode.GetNumericProp("x", actorNode.Position.x);
            float az = actorNode.GetNumericProp("z", actorNode.Position.z);
            float dist = Mathf.Sqrt((ax - x) * (ax - x) + (az - z) * (az - z));

            if (!queue)
            {
                InterruptAndClearQueue(actorId);
            }

            if (dist > 1.0f)
            {
                var moveReq = new ActionRequest("move_to", actorId, "_ground", "player_click", Time.time);
                moveReq.numeric_args["x"] = x;
                moveReq.numeric_args["y"] = y;
                moveReq.numeric_args["z"] = z;
                EnqueueRequest(actorId, moveReq);
                EnqueueRequest(actorId, dropReq);
                Debug.Log($"[PlayerOrderBoard] Far drop expanded to move_to then drop at ({x}, {y}, {z}), dist={dist:F2}.");
            }
            else
            {
                EnqueueRequest(actorId, dropReq);
            }
        }

        /// <summary>M5 F2: use_on equip-self（target = held item）。</summary>
        public void SubmitUseOnEquip(string actorId, string itemId, bool queue)
        {
            if (_graph == null)
            {
                Debug.LogWarning("[PlayerOrderBoard] WorldGraph is null! Cannot submit use_on.");
                return;
            }

            if (string.IsNullOrEmpty(actorId) || string.IsNullOrEmpty(itemId))
            {
                Debug.LogWarning("[PlayerOrderBoard] SubmitUseOnEquip: actor/item missing.");
                return;
            }

            var request = new ActionRequest("use_on", actorId, itemId, "player_click", Time.time);
            request.string_args["on"] = "self";

            if (!queue)
            {
                InterruptAndClearQueue(actorId);
            }

            EnqueueRequest(actorId, request);
        }

        /// <summary>Showcase / M4：持食物点己 → consume。</summary>
        public void SubmitConsume(string actorId, string foodItemId, bool queue)
        {
            if (_graph == null)
            {
                Debug.LogWarning("[PlayerOrderBoard] WorldGraph is null! Cannot submit consume.");
                return;
            }

            if (string.IsNullOrEmpty(actorId) || string.IsNullOrEmpty(foodItemId))
            {
                Debug.LogWarning("[PlayerOrderBoard] SubmitConsume: actor/item missing.");
                return;
            }

            var request = new ActionRequest("consume", actorId, foodItemId, "player_click", Time.time);

            if (!queue)
            {
                InterruptAndClearQueue(actorId);
            }

            EnqueueRequest(actorId, request);
            Debug.Log($"[PlayerOrderBoard] Submitted consume for actor={actorId}, food={foodItemId}, queue={queue}");
        }

        /// <summary>M5 F3: 持有物放入 tag_container（入队 drop + container_id）。</summary>
        public void SubmitPutInto(string actorId, string containerId, bool queue)
        {
            if (_graph == null)
            {
                Debug.LogWarning("[PlayerOrderBoard] WorldGraph is null! Cannot submit put-into.");
                return;
            }

            var actorNode = _graph.GetNode(actorId);
            var containerNode = _graph.GetNode(containerId);
            if (actorNode == null || containerNode == null)
            {
                Debug.LogWarning($"[PlayerOrderBoard] SubmitPutInto: actor {actorId} or container {containerId} missing.");
                return;
            }

            string itemId = null;
            if (queue)
            {
                itemId = PredictLastHeldItem(actorId);
            }

            if (string.IsNullOrEmpty(itemId))
            {
                var heldEdges = _graph.GetInEdges(actorId, "held_by");
                if (heldEdges != null && heldEdges.Count > 0)
                {
                    itemId = heldEdges[0].FromId;
                }
            }

            if (string.IsNullOrEmpty(itemId))
            {
                Debug.LogWarning($"[PlayerOrderBoard] SubmitPutInto: actor {actorId} holds nothing (not_holding).");
                return;
            }
            var dropReq = new ActionRequest("drop", actorId, itemId, "player_click", Time.time);
            dropReq.string_args["container_id"] = containerId;

            float ax = actorNode.GetNumericProp("x", actorNode.Position.x);
            float az = actorNode.GetNumericProp("z", actorNode.Position.z);
            float tx = containerNode.GetNumericProp("x", containerNode.Position.x);
            float tz = containerNode.GetNumericProp("z", containerNode.Position.z);
            float dist = Mathf.Sqrt((ax - tx) * (ax - tx) + (az - tz) * (az - tz));

            if (!queue)
            {
                InterruptAndClearQueue(actorId);
            }

            if (dist > 1.0f)
            {
                var moveReq = new ActionRequest("move_to", actorId, containerId, "player_click", Time.time);
                EnqueueRequest(actorId, moveReq);
                EnqueueRequest(actorId, dropReq);
                Debug.Log($"[PlayerOrderBoard] Far put-into expanded to move_to then drop→container {containerId}, dist={dist:F2}.");
            }
            else
            {
                EnqueueRequest(actorId, dropReq);
            }
        }

        /// <summary>M5 F3: 从容器取出唯一内容物（入队 pickup）。</summary>
        public void SubmitTakeFrom(string actorId, string containerId, string itemId, bool queue)
        {
            if (_graph == null)
            {
                Debug.LogWarning("[PlayerOrderBoard] WorldGraph is null! Cannot submit take-from.");
                return;
            }

            var actorNode = _graph.GetNode(actorId);
            var containerNode = _graph.GetNode(containerId);
            if (actorNode == null || containerNode == null || string.IsNullOrEmpty(itemId))
            {
                Debug.LogWarning($"[PlayerOrderBoard] SubmitTakeFrom: missing actor/container/item.");
                return;
            }

            float ax = actorNode.GetNumericProp("x", actorNode.Position.x);
            float az = actorNode.GetNumericProp("z", actorNode.Position.z);
            float tx = containerNode.GetNumericProp("x", containerNode.Position.x);
            float tz = containerNode.GetNumericProp("z", containerNode.Position.z);
            float dist = Mathf.Sqrt((ax - tx) * (ax - tx) + (az - tz) * (az - tz));

            if (!queue)
            {
                InterruptAndClearQueue(actorId);
            }

            var pickupReq = new ActionRequest("pickup", actorId, itemId, "player_click", Time.time);
            if (dist > 1.0f)
            {
                var moveReq = new ActionRequest("move_to", actorId, containerId, "player_click", Time.time);
                EnqueueRequest(actorId, moveReq);
                EnqueueRequest(actorId, pickupReq);
                Debug.Log($"[PlayerOrderBoard] Far take-from expanded to move_to then pickup {itemId} from {containerId}, dist={dist:F2}.");
            }
            else
            {
                EnqueueRequest(actorId, pickupReq);
            }
        }

        private void InterruptAndClearQueue(string actorId)
        {
            // Interrupt current active process for this actor with L1 reason
            var reason = new InterruptReason("player_replace_order", "player_replace_order", InterruptReason.L1);
            ActionScheduler.Instance.InterruptProcess(actorId, reason);

            // Clear pending requests for this actor already in ActionScheduler
            ActionScheduler.Instance.ClearPendingRequests(actorId);

            // Clear internal queue
            int clearedCount = 0;
            if (_actorQueues.TryGetValue(actorId, out var queue))
            {
                clearedCount = queue.Count;
                queue.Clear();
            }

            Debug.Log($"[PlayerOrderBoard] Replace order: Interrupted actor {actorId} and cleared {clearedCount} pending requests from Board queue.");
        }

        private void EnqueueRequest(string actorId, ActionRequest request)
        {
            if (!_actorQueues.TryGetValue(actorId, out var queue))
            {
                queue = new List<ActionRequest>();
                _actorQueues[actorId] = queue;
            }
            queue.Add(request);

            Debug.Log($"[PlayerOrderBoard] Enqueued request: {request.action_id} targeting {request.target_id} for Actor {actorId}. Current Board queue depth: {queue.Count}.");

            // Try to execute immediately if not busy
            UpdateQueueExecution(actorId);
        }

        private void UpdateQueueExecution(string actorId)
        {
            if (IsActorBusy(actorId)) return;

            if (_actorQueues.TryGetValue(actorId, out var queue) && queue.Count > 0)
            {
                var nextReq = queue[0];
                queue.RemoveAt(0);
                nextReq.enqueue_time = Time.time; // Reset enqueue time to prevent backlog timeout!
                ActionScheduler.Instance.EnqueueRequest(nextReq);
            }
        }

        private bool IsActorBusy(string actorId)
        {
            if (ActionScheduler.Instance.ActiveProcesses.ContainsKey(actorId))
            {
                return true;
            }

            foreach (var req in ActionScheduler.Instance.PendingQueue)
            {
                if (req.actor_id == actorId)
                {
                    return true;
                }
            }

            return false;
        }

        public bool PredictWillBeHolding(string actorId)
        {
            if (_graph == null) return false;

            // 1. Start with current state in graph
            var heldEdges = _graph.GetInEdges(actorId, "held_by");
            int predictedHeldCount = heldEdges != null ? heldEdges.Count : 0;

            // 2. Scan active process in ActionScheduler
            var activeProcesses = ActionScheduler.Instance.ActiveProcesses;
            if (activeProcesses != null && activeProcesses.TryGetValue(actorId, out var activeProcess))
            {
                string actionId = activeProcess.ActionId.ToLower();
                if (actionId == "pickup")
                {
                    predictedHeldCount++;
                }
                else if (actionId == "drop" || actionId == "consume" || actionId == "use_on")
                {
                    predictedHeldCount = Mathf.Max(0, predictedHeldCount - 1);
                }
            }

            // 3. Scan pending queue in ActionScheduler
            var pendingQueue = ActionScheduler.Instance.PendingQueue;
            if (pendingQueue != null)
            {
                foreach (var req in pendingQueue)
                {
                    if (req.actor_id == actorId)
                    {
                        string actionId = req.action_id.ToLower();
                        if (actionId == "pickup")
                        {
                            predictedHeldCount++;
                        }
                        else if (actionId == "drop" || actionId == "consume" || actionId == "use_on")
                        {
                            predictedHeldCount = Mathf.Max(0, predictedHeldCount - 1);
                        }
                    }
                }
            }

            // 4. Scan internal queue in PlayerOrderBoard
            if (_actorQueues.TryGetValue(actorId, out var queue) && queue != null)
            {
                foreach (var req in queue)
                {
                    string actionId = req.action_id.ToLower();
                    if (actionId == "pickup")
                    {
                        predictedHeldCount++;
                    }
                    else if (actionId == "drop" || actionId == "consume" || actionId == "use_on")
                    {
                        predictedHeldCount = Mathf.Max(0, predictedHeldCount - 1);
                    }
                }
            }

            return predictedHeldCount > 0;
        }

        public bool PredictWillBeEquipped(string actorId)
        {
            if (_graph == null) return false;

            var actorNode = _graph.GetNode(actorId);
            if (actorNode == null) return false;

            string predictedEquipped = actorNode.GetStringProp("equipped_item", "");

            // Helper to process a request
            Action<string, string> processAction = (actionId, targetId) =>
            {
                if (actionId == "use_on")
                {
                    predictedEquipped = targetId;
                }
                else if (actionId == "drop" && targetId == predictedEquipped)
                {
                    predictedEquipped = "";
                }
            };

            // 2. Scan active process in ActionScheduler
            var activeProcesses = ActionScheduler.Instance.ActiveProcesses;
            if (activeProcesses != null && activeProcesses.TryGetValue(actorId, out var activeProcess))
            {
                processAction(activeProcess.ActionId.ToLower(), activeProcess.TargetId);
            }

            // 3. Scan pending queue in ActionScheduler
            var pendingQueue = ActionScheduler.Instance.PendingQueue;
            if (pendingQueue != null)
            {
                foreach (var req in pendingQueue)
                {
                    if (req.actor_id == actorId)
                    {
                        processAction(req.action_id.ToLower(), req.target_id);
                    }
                }
            }

            // 4. Scan internal queue in PlayerOrderBoard
            if (_actorQueues.TryGetValue(actorId, out var queue) && queue != null)
            {
                foreach (var req in queue)
                {
                    processAction(req.action_id.ToLower(), req.target_id);
                }
            }

            return !string.IsNullOrEmpty(predictedEquipped);
        }

        public string PredictLastHeldItem(string actorId)
        {
            if (_graph == null) return null;

            string predictedItemId = null;

            // 1. Start with current state in graph (first held item)
            var heldEdges = _graph.GetInEdges(actorId, "held_by");
            if (heldEdges != null && heldEdges.Count > 0)
            {
                predictedItemId = heldEdges[0].FromId;
            }

            // 2. Scan active process in ActionScheduler
            var activeProcesses = ActionScheduler.Instance.ActiveProcesses;
            if (activeProcesses != null && activeProcesses.TryGetValue(actorId, out var activeProcess))
            {
                string actionId = activeProcess.ActionId.ToLower();
                if (actionId == "pickup")
                {
                    predictedItemId = activeProcess.TargetId;
                }
                else if (actionId == "drop" || actionId == "consume" || actionId == "use_on")
                {
                    predictedItemId = null;
                }
            }

            // 3. Scan pending queue in ActionScheduler
            var pendingQueue = ActionScheduler.Instance.PendingQueue;
            if (pendingQueue != null)
            {
                foreach (var req in pendingQueue)
                {
                    if (req.actor_id == actorId)
                    {
                        string actionId = req.action_id.ToLower();
                        if (actionId == "pickup")
                        {
                            predictedItemId = req.target_id;
                        }
                        else if (actionId == "drop" || actionId == "consume" || actionId == "use_on")
                        {
                            predictedItemId = null;
                        }
                    }
                }
            }

            // 4. Scan internal queue in PlayerOrderBoard
            if (_actorQueues.TryGetValue(actorId, out var queue) && queue != null)
            {
                foreach (var req in queue)
                {
                    string actionId = req.action_id.ToLower();
                    if (actionId == "pickup")
                    {
                        predictedItemId = req.target_id;
                    }
                    else if (actionId == "drop" || actionId == "consume" || actionId == "use_on")
                    {
                        predictedItemId = null;
                    }
                }
            }

            return predictedItemId;
        }

        public List<string> PredictContainerContents(string containerId)
        {
            var result = new List<string>();
            if (_graph == null) return result;

            // 1. Start with current state in graph
            var locatedEdges = _graph.GetInEdges(containerId, "located_in");
            if (locatedEdges != null)
            {
                foreach (var edge in locatedEdges)
                {
                    result.Add(edge.FromId);
                }
            }

            // Helper to process a request
            Action<ActionRequest> processReq = (req) =>
            {
                string actionId = req.action_id.ToLower();
                if (actionId == "drop")
                {
                    if (req.string_args != null && req.string_args.TryGetValue("container_id", out var cid) && cid == containerId)
                    {
                        if (!result.Contains(req.target_id))
                        {
                            result.Add(req.target_id);
                        }
                    }
                }
                else if (actionId == "pickup")
                {
                    result.Remove(req.target_id);
                }
            };

            // 2. Scan pending queue in ActionScheduler
            var pendingQueue = ActionScheduler.Instance.PendingQueue;
            if (pendingQueue != null)
            {
                foreach (var req in pendingQueue)
                {
                    processReq(req);
                }
            }

            // 3. Scan internal queue in PlayerOrderBoard
            foreach (var queue in _actorQueues.Values)
            {
                if (queue != null)
                {
                    foreach (var req in queue)
                    {
                        processReq(req);
                    }
                }
            }

            return result;
        }
    }
}
