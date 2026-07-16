using System.Collections.Generic;
using UnityEngine;
using Guishan.Box;
using Guishan.Brain.Config;
using Guishan.Brain.SceneSeed;
using Guishan.Shared;

namespace Guishan.Execution.Recipe
{
    public static class ConsumeRecipeCompiler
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

            Debug.Log($"[recipe.compile] consume START actor_id: {actorId}, target_id: {targetId}");

            if (!TryValidateConsume(actorId, targetId, graph, out GraphNode actorNode, out GraphNode targetNode, out float nutrition, out failureReason))
            {
                LogFail(actorId, targetId, failureReason);
                return false;
            }

            float currentHunger = actorNode.GetNumericProp("hunger", 0f);
            float newHunger = Mathf.Max(0f, currentHunger - nutrition);
            bool wasHeldByActor = IsHeldByActor(graph, actorNode.Id, targetId);
            int heldCount = CountHeldItems(graph, actorNode.Id);
            bool holderPointsToActor = targetNode.HasStringProp("holder_id") &&
                                       targetNode.GetStringProp("holder_id") == actorNode.Id;

            changes.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = actorNode.Id, Key = "hunger", FloatValue = newHunger });
            changes.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = actorNode.Id, Key = "hunger_satisfied", FloatValue = 1.0f });
            changes.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = targetId, Key = "hp", FloatValue = 0f });
            changes.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = targetId, Key = "amount", FloatValue = 0f });
            changes.Add(new WorldChange { Type = ChangeType.AddTag, NodeId = targetId, Key = "consumed" });
            changes.Add(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = targetId, Key = "state", StringValue = "consumed" });

            if (wasHeldByActor)
            {
                changes.Add(new WorldChange
                {
                    Type = ChangeType.RemoveEdge,
                    NodeId = targetId,
                    TargetId = actorNode.Id,
                    Relation = "held_by"
                });
            }

            if (wasHeldByActor || holderPointsToActor)
            {
                changes.Add(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = targetId, Key = "holder_id", StringValue = "" });
            }

            if ((wasHeldByActor && heldCount <= 1) || (!wasHeldByActor && holderPointsToActor))
            {
                changes.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = actorNode.Id, Key = "has_food_item", FloatValue = 0f });
            }

            Debug.Log($"[recipe.compile] consume SUCCESS actor_id: {actorId}, target_id: {targetId}, world_change_count: {changes.Count}");
            return true;
        }

        public static bool CanConsume(string actorId, string targetId, WorldGraph graph, out string failureReason)
        {
            return TryValidateConsume(actorId, targetId, graph, out _, out _, out _, out failureReason);
        }

        private static bool TryValidateConsume(
            string actorId,
            string targetId,
            WorldGraph graph,
            out GraphNode actorNode,
            out GraphNode targetNode,
            out float nutrition,
            out string failureReason)
        {
            actorNode = null;
            targetNode = null;
            nutrition = 0f;
            failureReason = "";

            if (graph == null)
            {
                failureReason = "graph_missing";
                return false;
            }

            actorNode = graph.GetNode(actorId);
            if (actorNode == null)
            {
                failureReason = "actor_missing";
                return false;
            }

            targetNode = graph.GetNode(targetId);
            if (targetNode == null)
            {
                failureReason = "target_missing";
                return false;
            }

            if (!TryResolveConsumeRecipe(out _, out failureReason))
            {
                return false;
            }

            bool isConsumed = targetNode.HasTag("consumed");
            float currentHp = targetNode.GetNumericProp("hp", 0f);
            float currentAmount = targetNode.GetNumericProp("amount", 0f);
            if (isConsumed || currentHp <= 0f || currentAmount <= 0f)
            {
                failureReason = "already_consumed";
                return false;
            }

            bool isFood = targetNode.HasTag("tag_food") || targetNode.HasTag("food");
            nutrition = targetNode.GetNumericProp("nutrition", 0f);

            if (!isFood)
            {
                failureReason = "not_food";
                return false;
            }

            if (nutrition <= 0f)
            {
                failureReason = "no_nutrition";
                return false;
            }

            bool isHeld = false;
            var heldEdges = graph.GetInEdges(actorNode.Id, "held_by");
            foreach (var edge in heldEdges)
            {
                if (edge.FromId == targetId)
                {
                    isHeld = true;
                    break;
                }
            }

            float ax = actorNode.GetNumericProp("x", 0f);
            float ay = actorNode.GetNumericProp("y", 0f);
            float tx = targetNode.GetNumericProp("x", 0f);
            float ty = targetNode.GetNumericProp("y", 0f);
            float distance = Mathf.Sqrt((ax - tx) * (ax - tx) + (ay - ty) * (ay - ty));

            if (!isHeld && distance > 1.0f)
            {
                failureReason = "not_holding_or_near";
                return false;
            }

            return true;
        }

        private static bool IsHeldByActor(WorldGraph graph, string actorId, string targetId)
        {
            var heldEdges = graph.GetInEdges(actorId, "held_by");
            if (heldEdges == null) return false;

            foreach (var edge in heldEdges)
            {
                if (edge.FromId == targetId)
                {
                    return true;
                }
            }

            return false;
        }

        private static int CountHeldItems(WorldGraph graph, string actorId)
        {
            var heldEdges = graph.GetInEdges(actorId, "held_by");
            return heldEdges != null ? heldEdges.Count : 0;
        }

        private static bool TryResolveConsumeRecipe(out RecipeDefinition definition, out string failureReason)
        {
            var registry = ConfigRegistry.Recipes;
            if (!registry.Lookup(RecipeRegistry.BaselineConsumeFoodRecipeId, out definition))
            {
                failureReason = "recipe_missing";
                return false;
            }

            if (definition.ActionId != "consume")
            {
                failureReason = "recipe_action_mismatch";
                return false;
            }

            failureReason = "";
            return true;
        }

        private static void LogFail(string actorId, string targetId, string failureReason)
        {
            Debug.LogWarning($"[recipe.compile] consume FAIL actor_id: {actorId}, target_id: {targetId}, reason: {failureReason}");
        }
    }
}
