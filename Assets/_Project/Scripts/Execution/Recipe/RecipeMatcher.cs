using System.Collections.Generic;
using UnityEngine;
using Guishan.Box;

namespace Guishan.Execution.Recipe
{
    public sealed class RecipeCandidate
    {
        public RecipeCandidate(string actionId, string note)
        {
            ActionId = actionId;
            Note = note;
        }

        public string ActionId { get; private set; }
        public string Note { get; private set; }
    }

    public static class RecipeMatcher
    {
        public static IReadOnlyList<RecipeCandidate> Query(string actorId, string targetId, WorldGraph graph)
        {
            var candidates = new List<RecipeCandidate>();

            if (graph == null)
            {
                LogResult(actorId, targetId, candidates);
                return candidates;
            }

            GraphNode actorNode = graph.GetNode(actorId);
            GraphNode targetNode = graph.GetNode(targetId);
            if (actorNode == null || targetNode == null)
            {
                LogResult(actorId, targetId, candidates);
                return candidates;
            }

            // Candidate only: Query never enqueues or orders movement by itself.
            candidates.Add(new RecipeCandidate("move_to", "candidate_only"));

            if (IsPickupCandidate(targetNode, graph))
            {
                candidates.Add(new RecipeCandidate("pickup", "target_tag_pickable"));
            }

            if (ConsumeRecipeCompiler.CanConsume(actorId, targetId, graph, out _))
            {
                candidates.Add(new RecipeCandidate("consume", "consume_precheck_pass"));
            }

            LogResult(actorId, targetId, candidates);
            return candidates;
        }

        private static bool IsPickupCandidate(GraphNode targetNode, WorldGraph graph)
        {
            if (!targetNode.HasTag("tag_pickable"))
            {
                return false;
            }

            if (targetNode.HasTag("consumed"))
            {
                return false;
            }

            foreach (GraphEdge edge in graph.GetOutEdges(targetNode.Id, "held_by"))
            {
                if (!string.IsNullOrEmpty(edge.ToId))
                {
                    return false;
                }
            }

            return true;
        }

        private static void LogResult(string actorId, string targetId, IReadOnlyList<RecipeCandidate> candidates)
        {
            var actionIds = new List<string>();
            foreach (RecipeCandidate candidate in candidates)
            {
                actionIds.Add(candidate.ActionId);
            }

            Debug.Log($"[recipe.match] actor={actorId} target={targetId} candidates={string.Join(",", actionIds)}");
        }
    }
}
