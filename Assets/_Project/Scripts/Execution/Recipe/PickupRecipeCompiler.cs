using System.Collections.Generic;
using UnityEngine;
using Guishan.Box;
using Guishan.Brain.Config;
using Guishan.Brain.SceneSeed;

namespace Guishan.Execution.Recipe
{
    public static class PickupRecipeCompiler
    {
        public static bool TryCompile(
            string actorId,
            string targetId,
            WorldGraph graph,
            out List<WorldChange> changes,
            out string failureReason)
        {
            changes = new List<WorldChange>();
            failureReason = "";

            Debug.Log($"[recipe.compile] pickup START actor_id: {actorId}, target_id: {targetId}");

            if (!TryValidatePickup(actorId, targetId, graph, out GraphNode actorNode, out GraphNode targetNode, out failureReason))
            {
                LogFail(actorId, targetId, failureReason);
                return false;
            }

            changes.Add(new WorldChange
            {
                Type = ChangeType.ModifyNumericProp,
                NodeId = actorNode.Id,
                Key = "has_food_item",
                FloatValue = 1.0f
            });
            changes.Add(new WorldChange
            {
                Type = ChangeType.AddEdge,
                NodeId = targetId,
                TargetId = actorNode.Id,
                Relation = "held_by",
                Category = "possession"
            });
            changes.Add(new WorldChange
            {
                Type = ChangeType.ModifyStringProp,
                NodeId = targetId,
                Key = "holder_id",
                StringValue = actorId
            });
            changes.Add(new WorldChange
            {
                Type = ChangeType.ModifyStringProp,
                NodeId = targetId,
                Key = "state",
                StringValue = "held"
            });

            var locatedEdges = graph.GetOutEdges(targetId, "located_in");
            if (locatedEdges != null)
            {
                foreach (var edge in locatedEdges)
                {
                    changes.Add(new WorldChange
                    {
                        Type = ChangeType.RemoveEdge,
                        NodeId = targetId,
                        TargetId = edge.ToId,
                        Relation = "located_in"
                    });
                }
            }

            Debug.Log($"[recipe.compile] pickup SUCCESS actor_id: {actorId}, target_id: {targetId}, world_change_count: {changes.Count}");
            return true;
        }

        public static bool CanPickup(string actorId, string targetId, WorldGraph graph, out string failureReason)
        {
            return TryValidatePickup(actorId, targetId, graph, out _, out _, out failureReason);
        }

        private static bool TryValidatePickup(
            string actorId,
            string targetId,
            WorldGraph graph,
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

            if (!TryResolvePickupRecipe(out _, out failureReason))
                return false;

            // M5 F3: 容器自身不可捡（防拓扑洞）；优先于 tag_pickable
            if (targetNode.HasTag("tag_container"))
            {
                failureReason = "not_pickable";
                return false;
            }

            if (!targetNode.HasTag("tag_pickable"))
            {
                failureReason = "not_pickable";
                return false;
            }

            if (!string.IsNullOrEmpty(actorNode.GetStringProp("equipped_item", "")))
            {
                failureReason = "slot_occupied";
                return false;
            }

            float ax = actorNode.GetNumericProp("x", actorNode.Position.x);
            float az = actorNode.GetNumericProp("z", actorNode.Position.z);
            float tx = targetNode.GetNumericProp("x", targetNode.Position.x);
            float tz = targetNode.GetNumericProp("z", targetNode.Position.z);
            float dist = Mathf.Sqrt((ax - tx) * (ax - tx) + (az - tz) * (az - tz));

            if (dist > 1.0f)
            {
                failureReason = "too_far";
                return false;
            }

            var heldEdges = graph.GetInEdges(actorId, "held_by");
            float capacity = actorNode.GetNumericProp("carry_capacity", 3f);
            if (heldEdges.Count >= capacity)
            {
                failureReason = "backpack_full";
                return false;
            }

            return true;
        }

        private static bool TryResolvePickupRecipe(out RecipeDefinition definition, out string failureReason)
        {
            var registry = ConfigRegistry.Recipes;
            if (!registry.Lookup(RecipeRegistry.BaselinePickupItemRecipeId, out definition))
            {
                failureReason = "recipe_missing";
                return false;
            }

            if (definition.ActionId != "pickup")
            {
                failureReason = "recipe_action_mismatch";
                return false;
            }

            failureReason = "";
            return true;
        }

        private static void LogFail(string actorId, string targetId, string failureReason)
        {
            Debug.LogWarning($"[recipe.compile] pickup FAIL actor_id: {actorId}, target_id: {targetId}, reason: {failureReason}");
        }
    }
}
