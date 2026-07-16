using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using Guishan.Box;
using Guishan.Execution;

namespace Guishan.Brain.Translation
{
    // =============================================================================
    // 模块定位：脑 / 玩家命令正门（M4 点击分诊）
    // 职责：把 WorldViewSync 上行的 Click InputSignal 校验后交给 PlayerOrderBoard（move/obtain 等）。
    // 关联：WorldViewSync.OnInputSignalCaptured → RouteClick → PlayerOrderBoard → ActionScheduler。
    // 扩展：新点击意图在此分诊；加动作工厂在 ActionScheduler，不经 Planning/GOAP。
    // 红线：禁止 View / ACE / PlayerInteractionService 旁路直写箱；不经本 Router 的点击写图一律非正式。
    // 文档：docs/how-to/plans/architecture-literacy-plan.md · CONTRACT_SHORT.md
    // =============================================================================
    public class PlayerCommandRouter
    {
        private static PlayerCommandRouter _instance;
        public static PlayerCommandRouter Instance => _instance ?? (_instance = new PlayerCommandRouter());

        private WorldGraph _graph;

        /// <summary>
        /// Player Node ID, injected by GameBootstrap or test harnesses.
        /// </summary>
        public string PlayerId
        {
            get => PlayerOrderBoard.Instance.ControlledActorId;
            set => PlayerOrderBoard.Instance.ControlledActorId = value;
        }

        /// <summary>
        /// Rejection callback for testing and telemetry. Args: (targetId, reason)
        /// </summary>
        public static event Action<string, string> OnRejected;

        public void Initialize(WorldGraph graph)
        {
            _graph = graph;
        }

        /// <summary>L5：PLAY-BASELINE / demo 断言用；不暴露图引用。</summary>
        public bool IsChannelReady
        {
            get { return _graph != null; }
        }

        public bool RouteClick(InputSignal signal, out string rejectReason)
        {
            rejectReason = null;

            if (signal == null)
            {
                return false;
            }

            // Only process formal player command signals owned by WorldViewSync/GameBootstrap.
            if (signal.Type != SignalType.ClickType &&
                signal.Type != SignalType.MouseClick &&
                signal.Type != SignalType.KeyPress)
            {
                return false;
            }

            if (signal.Key != "EntityClick" && signal.Key != "GroundClick" && signal.Key != "UseHeld")
            {
                return false;
            }

            if (_graph == null)
            {
                Debug.LogWarning("[PlayerCommandRouter] WorldGraph reference is null! Cannot perform checks.");
                return false;
            }

            // 1. player_not_found
            var playerNode = _graph.GetNode(PlayerId);
            if (playerNode == null)
            {
                rejectReason = "player_not_found";
                TriggerRejection(signal.TargetId ?? "_ground", rejectReason);
                return false;
            }

            // 2. action_locked (Bypassed for the controlled player actor to allow command replacement)
            if (PlayerId != PlayerOrderBoard.Instance.ControlledActorId && BrainGate.IsLocked(PlayerId))
            {
                rejectReason = "action_locked";
                TriggerRejection(signal.TargetId ?? "_ground", rejectReason);
                return false;
            }

            // Parse queue parameter
            bool isQueue = false;
            if (signal.Parameters != null && signal.Parameters.TryGetValue("queue", out var queueStr))
            {
                isQueue = (queueStr == "1" || queueStr.ToLower() == "true");
            }

            // Keyboard default-use route: Space uses the current held item on self.
            if (signal.Key == "UseHeld")
            {
                return RouteUseHeld(isQueue, out rejectReason);
            }

            // GroundClick Route
            if (signal.Key == "GroundClick")
            {
                float x = 0f, y = 0f, z = 0f;
                bool parsed = false;

                if (signal.Parameters != null &&
                    signal.Parameters.TryGetValue("x", out var xs) &&
                    signal.Parameters.TryGetValue("y", out var ys))
                {
                    if (TryParseFloat(xs, out x) && TryParseFloat(ys, out y))
                    {
                        if (signal.Parameters.TryGetValue("z", out var zs))
                        {
                            TryParseFloat(zs, out z);
                        }
                        parsed = true;
                    }
                }

                if (!parsed)
                {
                    // Fallback to signal.Position
                    if (HasUsablePositionFallback(signal))
                    {
                        x = signal.Position.x;
                        y = signal.Position.y;
                        z = signal.Position.z;
                        parsed = true;
                    }
                }

                if (!parsed)
                {
                    rejectReason = "invalid_ground";
                    TriggerRejection("_ground", rejectReason);
                    return false;
                }

                // M5 F1/F2: held → drop；无 held 但有 equipped_item → drop 卸装；否则 move_to
                bool isHolding = false;
                bool isEquipped = false;
                if (isQueue)
                {
                    isHolding = PlayerOrderBoard.Instance.PredictWillBeHolding(PlayerId);
                    isEquipped = PlayerOrderBoard.Instance.PredictWillBeEquipped(PlayerId);
                }
                else
                {
                    var possession = _graph.GetInEdges(PlayerId, "held_by");
                    isHolding = possession != null && possession.Count > 0;
                    isEquipped = !string.IsNullOrEmpty(playerNode.GetStringProp("equipped_item", ""));
                }

                if (isHolding)
                {
                    PlayerOrderBoard.Instance.SubmitDrop(PlayerId, x, y, z, isQueue);
                    Debug.Log($"[PlayerCommandRouter] Submitted drop (GroundClick while holding; far→move then drop) at ({x}, {y}, {z}), queue={isQueue}");
                    return true;
                }

                if (isEquipped)
                {
                    PlayerOrderBoard.Instance.SubmitDrop(PlayerId, x, y, z, isQueue);
                    Debug.Log($"[PlayerCommandRouter] Submitted drop (GroundClick while equipped) at ({x}, {y}, {z}), queue={isQueue}");
                    return true;
                }

                PlayerOrderBoard.Instance.SubmitMoveTo(PlayerId, "_ground", x, y, z, isQueue);
                Debug.Log($"[PlayerCommandRouter] Submitted move_to (GroundClick) to Board at ({x}, {y}, {z}), queue={isQueue}");
                return true;
            }

            // EntityClick Route
            string targetId = signal.TargetId;
            if (string.IsNullOrEmpty(targetId))
            {
                if (signal.Parameters != null && signal.Parameters.TryGetValue("entity_id", out var fallbackId))
                {
                    targetId = fallbackId;
                }
            }

            if (string.IsNullOrEmpty(targetId))
            {
                rejectReason = "target_missing";
                TriggerRejection("", rejectReason);
                return false;
            }

            // 3. target_missing
            var targetNode = _graph.GetNode(targetId);
            if (targetNode == null)
            {
                rejectReason = "target_missing";
                TriggerRejection(targetId, rejectReason);
                return false;
            }

            // M5 F2 / Showcase 幕5：点己 + 有持有物 → equippable=use_on；food=consume；否则 move_to
            if (string.Equals(targetId, PlayerId, StringComparison.Ordinal))
            {
                string heldItemId = null;
                if (isQueue)
                {
                    heldItemId = PlayerOrderBoard.Instance.PredictLastHeldItem(PlayerId);
                }
                else
                {
                    var held = _graph.GetInEdges(PlayerId, "held_by");
                    if (held != null && held.Count > 0)
                    {
                        heldItemId = held[0].FromId;
                    }
                }

                if (!string.IsNullOrEmpty(heldItemId))
                {
                    var heldNode = _graph.GetNode(heldItemId);
                    if (heldNode != null && heldNode.HasTag("tag_equippable"))
                    {
                        PlayerOrderBoard.Instance.SubmitUseOnEquip(PlayerId, heldItemId, isQueue);
                        Debug.Log($"[PlayerCommandRouter] Submitted use_on equip-self (EntityClick self) item={heldItemId}, queue={isQueue}");
                        return true;
                    }

                    if (heldNode != null &&
                        (heldNode.HasTag("tag_food") || heldNode.HasTag("tag_consumable")))
                    {
                        PlayerOrderBoard.Instance.SubmitConsume(PlayerId, heldItemId, isQueue);
                        Debug.Log($"[PlayerCommandRouter] Submitted consume (EntityClick self while holding food) item={heldItemId}, queue={isQueue}");
                        return true;
                    }
                }

                // 空手点己：保持既有 move_to（不发明第二入口）
                PlayerOrderBoard.Instance.SubmitMoveTo(PlayerId, targetId, null, null, null, isQueue);
                Debug.Log($"[PlayerCommandRouter] Submitted move_to (EntityClick self, empty hands) for Player: {PlayerId}, queue={isQueue}");
                return true;
            }

            // M5 F3: tag_container → 持有则 put；空手则 take（穿中空手点箱 = 取出，不是卸装）
            if (targetNode.HasTag("tag_container"))
            {
                bool isHolding = false;
                if (isQueue)
                {
                    isHolding = PlayerOrderBoard.Instance.PredictWillBeHolding(PlayerId);
                }
                else
                {
                    var heldForContainer = _graph.GetInEdges(PlayerId, "held_by");
                    isHolding = heldForContainer != null && heldForContainer.Count > 0;
                }

                if (isHolding)
                {
                    PlayerOrderBoard.Instance.SubmitPutInto(PlayerId, targetId, isQueue);
                    Debug.Log($"[PlayerCommandRouter] Submitted put-into (EntityClick container) container={targetId}, queue={isQueue}");
                    return true;
                }

                List<string> contents = null;
                if (isQueue)
                {
                    contents = PlayerOrderBoard.Instance.PredictContainerContents(targetId);
                }
                else
                {
                    contents = new List<string>();
                    var locatedEdges = _graph.GetInEdges(targetId, "located_in");
                    if (locatedEdges != null)
                    {
                        foreach (var edge in locatedEdges)
                        {
                            contents.Add(edge.FromId);
                        }
                    }
                }

                if (contents == null || contents.Count == 0)
                {
                    rejectReason = "container_empty";
                    TriggerRejection(targetId, rejectReason);
                    return false;
                }

                string itemId = contents[0];
                PlayerOrderBoard.Instance.SubmitTakeFrom(PlayerId, targetId, itemId, isQueue);
                Debug.Log($"[PlayerCommandRouter] Submitted take-from (EntityClick container) container={targetId}, item={itemId}, queue={isQueue}");
                return true;
            }

            if (targetNode.HasTag("tag_pickable"))
            {
                // 6. already_held (has held_by outgoing edge or non-empty holder_id prop)
                var heldEdges = _graph.GetOutEdges(targetId, "held_by");
                bool hasHeldByEdge = heldEdges != null && heldEdges.Count > 0;
                bool hasHolderId = targetNode.HasStringProp("holder_id") && !string.IsNullOrEmpty(targetNode.GetStringProp("holder_id"));
                if (hasHeldByEdge || hasHolderId)
                {
                    rejectReason = "already_held";
                    TriggerRejection(targetId, rejectReason);
                    return false;
                }

                // 7. already_consumed (tag consumed, or state is consumed/depleted, or hp <= 0 / amount <= 0 if they exist)
                string state = targetNode.GetStringProp("state", "");
                bool isConsumed = targetNode.HasTag("consumed") ||
                                 state == "consumed" ||
                                 state == "depleted" ||
                                 (targetNode.HasNumericProp("hp") && targetNode.GetNumericProp("hp") <= 0f) ||
                                 (targetNode.HasNumericProp("amount") && targetNode.GetNumericProp("amount") <= 0f);
                if (isConsumed)
                {
                    rejectReason = "already_consumed";
                    TriggerRejection(targetId, rejectReason);
                    return false;
                }

                PlayerOrderBoard.Instance.SubmitObtain(PlayerId, targetId, isQueue);
                Debug.Log($"[PlayerCommandRouter] Submitted obtain to Board for Player: {PlayerId}, Target: {targetId}, queue={isQueue}");
                return true;
            }
            else
            {
                // EntityClick + 无 tag_pickable -> move_to!
                PlayerOrderBoard.Instance.SubmitMoveTo(PlayerId, targetId, null, null, null, isQueue);
                Debug.Log($"[PlayerCommandRouter] Submitted move_to (EntityClick) to Board for Player: {PlayerId}, Target: {targetId}, queue={isQueue}");
                return true;
            }
        }

        private bool RouteUseHeld(bool isQueue, out string rejectReason)
        {
            rejectReason = null;

            string heldItemId = isQueue
                ? PlayerOrderBoard.Instance.PredictLastHeldItem(PlayerId)
                : GetCurrentHeldItemId(PlayerId);

            Debug.Log($"[PlayerCommandRouter] UseHeld received: player={PlayerId}, held={heldItemId ?? "none"}, queue={isQueue}");

            if (string.IsNullOrEmpty(heldItemId))
            {
                rejectReason = "not_holding";
                TriggerRejection(PlayerId, rejectReason);
                return false;
            }

            var heldNode = _graph.GetNode(heldItemId);
            if (heldNode == null)
            {
                rejectReason = "target_missing";
                TriggerRejection(heldItemId, rejectReason);
                return false;
            }

            if (heldNode.HasTag("tag_equippable"))
            {
                PlayerOrderBoard.Instance.SubmitUseOnEquip(PlayerId, heldItemId, isQueue);
                Debug.Log($"[PlayerCommandRouter] Submitted use_on equip-self (UseHeld) item={heldItemId}, queue={isQueue}");
                return true;
            }

            if (heldNode.HasTag("tag_food") || heldNode.HasTag("tag_consumable"))
            {
                PlayerOrderBoard.Instance.SubmitConsume(PlayerId, heldItemId, isQueue);
                Debug.Log($"[PlayerCommandRouter] Submitted consume (UseHeld while holding food) item={heldItemId}, queue={isQueue}");
                return true;
            }

            rejectReason = "not_usable";
            TriggerRejection(heldItemId, rejectReason);
            return false;
        }

        private string GetCurrentHeldItemId(string actorId)
        {
            var held = _graph.GetInEdges(actorId, "held_by");
            if (held != null && held.Count > 0)
            {
                return held[0].FromId;
            }

            return null;
        }

        private void TriggerRejection(string targetId, string reason)
        {
            Debug.LogWarning($"[PlayerCommandRouter] Click to pickup on '{targetId}' rejected. Reason: {reason}");
            OnRejected?.Invoke(targetId, reason);
        }

        private static bool TryParseFloat(string value, out float result)
        {
            if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out result))
            {
                return true;
            }

            return float.TryParse(value, NumberStyles.Float, CultureInfo.CurrentCulture, out result);
        }

        private static bool HasUsablePositionFallback(InputSignal signal)
        {
            if (signal == null)
            {
                return false;
            }

            if (signal.Position != Vector3.zero)
            {
                return true;
            }

            return !string.IsNullOrEmpty(signal.SourceDevice) || signal.Timestamp > 0f;
        }
    }
}
