using System;
using System.Collections.Generic;
using UnityEngine;
using Guishan.Box;
using Guishan.Shared;
using Guishan.Execution.Recipe;

namespace Guishan.Execution
{
    public class ExecutionResult
    {
        public string ActionId;
        public string AtomicAction;
        public string ActorId;
        public string TargetId;
        public bool Success;
        public string FailureReason;
        public int WorldChangeCount;
    }

    public static class AtomicActionExecutor
    {
        public static ExecutionResult Execute(
            string actionId,
            string atomicAction,
            string actorId,
            string targetId,
            WorldGraph graph)
        {
            var result = new ExecutionResult
            {
                ActionId = actionId,
                AtomicAction = atomicAction,
                ActorId = actorId,
                TargetId = targetId,
                Success = false,
                FailureReason = "",
                WorldChangeCount = 0
            };

            try
            {
                // 鏍￠獙 actor 瀛樺湪
                GraphNode actorNode = graph.GetNode(actorId);
                if (actorNode == null)
                {
                    result.FailureReason = "actor_missing";
                    LogResult(result);
                    return result;
                }

                switch (atomicAction.ToLower())
                {
                    case "move_to":
                        ExecuteMoveTo(actorNode, targetId, graph, result);
                        break;
                    case "pickup":
                        ExecutePickup(actorNode, targetId, graph, result);
                        break;
                    case "consume":
                        ExecuteConsume(actorNode, targetId, graph, result);
                        break;
                    default:
                        result.FailureReason = "unsupported_action";
                        break;
                }
            }
            catch (Exception ex)
            {
                result.FailureReason = "exception_" + ex.Message;
            }

            LogResult(result);
            return result;
        }

        private static void ExecuteMoveTo(GraphNode actorNode, string targetId, WorldGraph graph, ExecutionResult result)
        {
            GraphNode targetNode = graph.GetNode(targetId);
            if (targetNode == null)
            {
                result.FailureReason = "target_missing";
                return;
            }

            // Get target position.
            float tx = targetNode.GetNumericProp("x", 0f);
            float ty = targetNode.GetNumericProp("y", 0f);

            // Update actor position and arrival state.
            var changes = new List<WorldChange>
            {
                new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = actorNode.Id, Key = "x", FloatValue = tx },
                new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = actorNode.Id, Key = "y", FloatValue = ty },
                new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = actorNode.Id, Key = "is_at_food_location", FloatValue = 1.0f }
            };

            foreach (var change in changes)
            {
                ApplyAtomicChange(graph, change, result);
            }

            result.Success = true;
        }

        private static void ExecutePickup(GraphNode actorNode, string targetId, WorldGraph graph, ExecutionResult result)
        {
            List<WorldChange> changes;
            string failureReason;
            if (!PickupRecipeCompiler.TryCompile(actorNode.Id, targetId, graph, out changes, out failureReason))
            {
                result.FailureReason = failureReason;
                return;
            }

            foreach (var change in changes)
            {
                ApplyAtomicChange(graph, change, result);
            }

            result.Success = true;
        }

        private static void ExecuteConsume(GraphNode actorNode, string targetId, WorldGraph graph, ExecutionResult result)
        {
            List<WorldChange> changes;
            string failureReason;
            if (!ConsumeRecipeCompiler.TryCompile(actorNode.Id, targetId, graph, out changes, out failureReason))
            {
                result.FailureReason = failureReason;
                return;
            }

            foreach (var change in changes)
            {
                ApplyAtomicChange(graph, change, result);
            }

            result.Success = true;
        }

        private static void LogResult(ExecutionResult res)
        {
            string log = $"[AtomicActionExecutor] Log -> " +
                         $"action_id: {res.ActionId}, " +
                         $"atomic_action: {res.AtomicAction}, " +
                         $"actor_id: {res.ActorId}, " +
                         $"target_id: {res.TargetId}, " +
                         $"success: {res.Success}, " +
                         $"failure_reason: {(string.IsNullOrEmpty(res.FailureReason) ? "none" : res.FailureReason)}, " +
                         $"world_change_count: {res.WorldChangeCount}";
            if (res.Success)
            {
                Debug.Log(log);
            }
            else
            {
                Debug.LogWarning(log);
            }
        }

        private static void ApplyAtomicChange(WorldGraph graph, WorldChange change, ExecutionResult result)
        {
            if (change == null) return;
            if (graph == null || result == null) return;

            bool applied = graph.TryApplyChange(change);
            if (applied)
            {
                result.WorldChangeCount++;
            }

            Debug.Log($"[AtomicActionExecutor] ApplyAtomicChange -> ActionId: {result.ActionId}, " +
                      $"AtomicAction: {result.AtomicAction}, ActorId: {result.ActorId}, " +
                      $"TargetId: {result.TargetId}, ChangeType: {change.Type}, NodeId: {change.NodeId}, Applied: {applied}");
        }
    }
}
