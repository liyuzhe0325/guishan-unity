using System;
using System.Collections.Generic;
using UnityEngine;
using Guishan.Box;
using Guishan.Brain.Config;
using Guishan.Brain.SceneSeed;

namespace Guishan.Execution.Recipe
{
    public static class DropRecipeCompiler
    {
        public static bool TryCompile(
            string actorId,
            string targetId,
            WorldGraph graph,
            float dropX,
            float dropY,
            float dropZ,
            out List<WorldChange> changes,
            out string failureReason)
        {
            changes = new List<WorldChange>();
            failureReason = "";

            Debug.Log($"[recipe.compile] drop START actor_id: {actorId}, target_id: {targetId}");

            if (!TryValidateDrop(actorId, targetId, graph, dropX, dropY, dropZ, true,
                    out GraphNode actorNode, out GraphNode targetNode, out bool droppingEquipped, out failureReason))
            {
                LogFail(actorId, targetId, failureReason);
                return false;
            }

            if (droppingEquipped)
            {
                changes.Add(new WorldChange
                {
                    Type = ChangeType.ModifyStringProp,
                    NodeId = actorId,
                    Key = "equipped_item",
                    StringValue = ""
                });
            }
            else
            {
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
            }

            changes.Add(new WorldChange
            {
                Type = ChangeType.ModifyStringProp,
                NodeId = targetId,
                Key = "state",
                StringValue = "available"
            });
            changes.Add(new WorldChange
            {
                Type = ChangeType.ModifyNumericProp,
                NodeId = targetId,
                Key = "x",
                FloatValue = dropX
            });
            changes.Add(new WorldChange
            {
                Type = ChangeType.ModifyNumericProp,
                NodeId = targetId,
                Key = "y",
                FloatValue = dropY
            });
            changes.Add(new WorldChange
            {
                Type = ChangeType.ModifyNumericProp,
                NodeId = targetId,
                Key = "z",
                FloatValue = dropZ
            });
            changes.Add(new WorldChange
            {
                Type = ChangeType.ModifyPosition,
                NodeId = targetId,
                PositionValue = new Vector3(dropX, dropY, dropZ)
            });

            Debug.Log($"[recipe.compile] drop SUCCESS actor_id: {actorId}, target_id: {targetId}, equipped={droppingEquipped}, world_change_count: {changes.Count}");
            return true;
        }

        public static bool CanDrop(
            string actorId,
            string targetId,
            WorldGraph graph,
            float? dropX,
            float? dropY,
            float? dropZ,
            out bool droppingEquipped,
            out string failureReason)
        {
            return TryValidateDrop(actorId, targetId, graph, dropX, dropY, dropZ, false,
                out _, out _, out droppingEquipped, out failureReason);
        }

        /// <summary>M5 F3: put into container（容量硬编码 1；仅持有物，不含卸装）。</summary>
        public const int ContainerHardCapacity = 1;

        public static bool CanDropIntoContainer(
            string actorId,
            string itemId,
            string containerId,
            WorldGraph graph,
            out string failureReason)
        {
            return TryValidateDropIntoContainer(actorId, itemId, containerId, graph,
                out _, out _, out _, out failureReason);
        }

        public static bool TryCompileIntoContainer(
            string actorId,
            string itemId,
            string containerId,
            WorldGraph graph,
            out List<WorldChange> changes,
            out string failureReason)
        {
            changes = new List<WorldChange>();
            failureReason = "";

            Debug.Log($"[recipe.compile] drop→container START actor_id: {actorId}, item_id: {itemId}, container_id: {containerId}");

            if (!TryValidateDropIntoContainer(actorId, itemId, containerId, graph,
                    out GraphNode actorNode, out GraphNode itemNode, out GraphNode containerNode, out failureReason))
            {
                LogFail(actorId, itemId, failureReason);
                return false;
            }

            changes.Add(new WorldChange
            {
                Type = ChangeType.RemoveEdge,
                NodeId = itemId,
                TargetId = actorId,
                Relation = "held_by"
            });
            changes.Add(new WorldChange
            {
                Type = ChangeType.ModifyStringProp,
                NodeId = itemId,
                Key = "holder_id",
                StringValue = ""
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

            var existingLocated = graph.GetOutEdges(itemId, "located_in");
            if (existingLocated != null)
            {
                foreach (var edge in existingLocated)
                {
                    changes.Add(new WorldChange
                    {
                        Type = ChangeType.RemoveEdge,
                        NodeId = itemId,
                        TargetId = edge.ToId,
                        Relation = "located_in"
                    });
                }
            }

            changes.Add(new WorldChange
            {
                Type = ChangeType.AddEdge,
                NodeId = itemId,
                TargetId = containerId,
                Relation = "located_in",
                Category = "spatial"
            });

            float cx = containerNode.GetNumericProp("x", containerNode.Position.x);
            float cy = containerNode.GetNumericProp("y", containerNode.Position.y);
            float cz = containerNode.GetNumericProp("z", containerNode.Position.z);

            changes.Add(new WorldChange
            {
                Type = ChangeType.ModifyStringProp,
                NodeId = itemId,
                Key = "state",
                StringValue = "available"
            });
            changes.Add(new WorldChange
            {
                Type = ChangeType.ModifyNumericProp,
                NodeId = itemId,
                Key = "x",
                FloatValue = cx
            });
            changes.Add(new WorldChange
            {
                Type = ChangeType.ModifyNumericProp,
                NodeId = itemId,
                Key = "y",
                FloatValue = cy
            });
            changes.Add(new WorldChange
            {
                Type = ChangeType.ModifyNumericProp,
                NodeId = itemId,
                Key = "z",
                FloatValue = cz
            });
            changes.Add(new WorldChange
            {
                Type = ChangeType.ModifyPosition,
                NodeId = itemId,
                PositionValue = new Vector3(cx, cy, cz)
            });

            Debug.Log($"[recipe.compile] drop→container SUCCESS actor_id: {actorId}, item_id: {itemId}, container_id: {containerId}, world_change_count: {changes.Count}");
            return true;
        }

        private static bool TryValidateDropIntoContainer(
            string actorId,
            string itemId,
            string containerId,
            WorldGraph graph,
            out GraphNode actorNode,
            out GraphNode itemNode,
            out GraphNode containerNode,
            out string failureReason)
        {
            actorNode = null;
            itemNode = null;
            containerNode = null;
            failureReason = "";

            if (graph == null)
            {
                failureReason = "graph_missing";
                return false;
            }

            actorNode = graph.GetNode(actorId);
            itemNode = graph.GetNode(itemId);
            containerNode = graph.GetNode(containerId);
            if (actorNode == null || itemNode == null || containerNode == null)
            {
                failureReason = "invalid_nodes";
                return false;
            }

            if (!TryResolveDropRecipe(out _, out failureReason))
                return false;

            if (!IsHoldingItem(graph, actorId, itemId, itemNode))
            {
                failureReason = "not_holding";
                return false;
            }

            if (!containerNode.HasTag("tag_container"))
            {
                failureReason = "target_not_container";
                return false;
            }

            var contents = graph.GetInEdges(containerId, "located_in");
            int count = contents != null ? contents.Count : 0;
            if (count >= ContainerHardCapacity)
            {
                failureReason = "container_full";
                return false;
            }

            return true;
        }

        private static bool TryValidateDrop(
            string actorId,
            string targetId,
            WorldGraph graph,
            float? dropX,
            float? dropY,
            float? dropZ,
            bool requireCoords,
            out GraphNode actorNode,
            out GraphNode targetNode,
            out bool droppingEquipped,
            out string failureReason)
        {
            actorNode = null;
            targetNode = null;
            droppingEquipped = false;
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

            if (!TryResolveDropRecipe(out _, out failureReason))
                return false;

            if (IsHoldingItem(graph, actorId, targetId, targetNode))
            {
                droppingEquipped = false;
            }
            else if (IsEquippedItem(actorNode, targetId))
            {
                droppingEquipped = true;
            }
            else
            {
                failureReason = "not_holding";
                return false;
            }

            if (!dropX.HasValue || !dropY.HasValue)
            {
                failureReason = "invalid_destination";
                return false;
            }

            if (requireCoords && !dropZ.HasValue)
            {
                // z optional — default 0 at compile time in caller
            }

            return true;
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

        private static bool IsEquippedItem(GraphNode actorNode, string targetId)
        {
            string equipped = actorNode.GetStringProp("equipped_item", "");
            return !string.IsNullOrEmpty(equipped) &&
                   string.Equals(equipped, targetId, StringComparison.Ordinal);
        }

        private static bool TryResolveDropRecipe(out RecipeDefinition definition, out string failureReason)
        {
            var registry = ConfigRegistry.Recipes;
            if (!registry.Lookup(RecipeRegistry.BaselineDropItemRecipeId, out definition))
            {
                failureReason = "recipe_missing";
                return false;
            }

            if (definition.ActionId != "drop")
            {
                failureReason = "recipe_action_mismatch";
                return false;
            }

            failureReason = "";
            return true;
        }

        private static void LogFail(string actorId, string targetId, string failureReason)
        {
            Debug.LogWarning($"[recipe.compile] drop FAIL actor_id: {actorId}, target_id: {targetId}, reason: {failureReason}");
        }
    }
}
