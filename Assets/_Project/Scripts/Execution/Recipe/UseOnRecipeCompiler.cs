using System;
using System.Collections.Generic;
using UnityEngine;
using Guishan.Box;
using Guishan.Brain.Config;
using Guishan.Brain.SceneSeed;

namespace Guishan.Execution.Recipe
{
    public static class UseOnRecipeCompiler
    {
        public static bool TryCompile(
            string actorId,
            string targetId,
            WorldGraph graph,
            string onTarget,
            out List<WorldChange> changes,
            out string failureReason)
        {
            changes = new List<WorldChange>();
            failureReason = "";

            Debug.Log($"[recipe.compile] use_on START actor_id: {actorId}, target_id: {targetId}, on: {onTarget}");

            if (!TryValidateUseOn(actorId, targetId, graph, onTarget,
                    out GraphNode actorNode, out GraphNode targetNode, out failureReason))
            {
                LogFail(actorId, targetId, failureReason);
                return false;
            }

            changes.Add(new WorldChange
            {
                Type = ChangeType.RemoveEdge,
                NodeId = targetId,
                TargetId = actorId,
                Relation = "held_by"
            });
            changes.Add(new WorldChange
            {
                Type = ChangeType.ModifyStringProp,
                NodeId = targetId,
                Key = "holder_id",
                StringValue = ""
            });
            changes.Add(new WorldChange
            {
                Type = ChangeType.ModifyStringProp,
                NodeId = targetId,
                Key = "state",
                StringValue = "equipped"
            });
            changes.Add(new WorldChange
            {
                Type = ChangeType.ModifyStringProp,
                NodeId = actorId,
                Key = "equipped_item",
                StringValue = targetId
            });

            var heldEdges = graph.GetInEdges(actorId, "held_by");
            int heldCount = heldEdges != null ? heldEdges.Count : 0;
            if (heldCount <= 1)
            {
                changes.Add(new WorldChange
                {
                    Type = ChangeType.ModifyNumericProp,
                    NodeId = actorId,
                    Key = "has_food_item",
                    FloatValue = 0f
                });
            }

            Debug.Log($"[recipe.compile] use_on SUCCESS actor_id: {actorId}, target_id: {targetId}, world_change_count: {changes.Count}");
            return true;
        }

        public static bool CanUseOn(
            string actorId,
            string targetId,
            WorldGraph graph,
            string onTarget,
            out string failureReason)
        {
            return TryValidateUseOn(actorId, targetId, graph, onTarget, out _, out _, out failureReason);
        }

        private static bool TryValidateUseOn(
            string actorId,
            string targetId,
            WorldGraph graph,
            string onTarget,
            out GraphNode actorNode,
            out GraphNode targetNode,
            out string failureReason)
        {
            actorNode = null;
            targetNode = null;
            failureReason = "";

            if (graph == null)
            {
                failureReason = "graph_missing";
                return false;
            }

            actorNode = graph.GetNode(actorId);
            targetNode = graph.GetNode(targetId);
            if (actorNode == null || targetNode == null)
            {
                failureReason = "invalid_nodes";
                return false;
            }

            if (!TryResolveUseOnRecipe(out _, out failureReason))
                return false;

            if (!IsSelfTarget(actorId, onTarget))
            {
                failureReason = "self_target_invalid";
                return false;
            }

            if (!IsHoldingItem(graph, actorId, targetId, targetNode))
            {
                failureReason = "not_holding";
                return false;
            }

            if (!targetNode.HasTag("tag_equippable"))
            {
                failureReason = "not_equippable";
                return false;
            }

            string equipped = actorNode.GetStringProp("equipped_item", "");
            if (!string.IsNullOrEmpty(equipped))
            {
                failureReason = "slot_occupied";
                return false;
            }

            return true;
        }

        private static bool IsSelfTarget(string actorId, string onTarget)
        {
            if (string.IsNullOrEmpty(onTarget) || string.Equals(onTarget, "self", StringComparison.Ordinal))
                return true;

            return string.Equals(onTarget, actorId, StringComparison.Ordinal);
        }

        private static bool IsHoldingItem(WorldGraph graph, string actorId, string targetId, GraphNode itemNode)
        {
            var heldEdges = graph.GetInEdges(actorId, "held_by");
            if (heldEdges != null)
            {
                for (int i = 0; i < heldEdges.Count; i++)
                {
                    if (heldEdges[i].FromId == targetId)
                        return true;
                }
            }

            return itemNode.HasStringProp("holder_id") &&
                   string.Equals(itemNode.GetStringProp("holder_id"), actorId, StringComparison.Ordinal);
        }

        private static bool TryResolveUseOnRecipe(out RecipeDefinition definition, out string failureReason)
        {
            var registry = ConfigRegistry.Recipes;
            if (!registry.Lookup(RecipeRegistry.BaselineUseOnEquipRecipeId, out definition))
            {
                failureReason = "recipe_missing";
                return false;
            }

            if (definition.ActionId != "use_on")
            {
                failureReason = "recipe_action_mismatch";
                return false;
            }

            failureReason = "";
            return true;
        }

        private static void LogFail(string actorId, string targetId, string failureReason)
        {
            Debug.LogWarning($"[recipe.compile] use_on FAIL actor_id: {actorId}, target_id: {targetId}, reason: {failureReason}");
        }
    }
}
