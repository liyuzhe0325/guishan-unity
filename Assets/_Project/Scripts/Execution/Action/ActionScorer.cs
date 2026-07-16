using System;
using UnityEngine;
using Guishan.Box;

namespace Guishan.Execution
{
    /// <summary>
    /// 动作评分评估计算器
    /// 结合距离、体力、动作衔接链、装备条件及经验信心计算动作动态评分
    /// </summary>
    public static class ActionScorer
    {
        public static float CalculateScore(WorldGraph graph, string npcId, ActionData action, string lastActionId, ActionConfidence confidenceManager)
        {
            if (graph == null || action == null) return 0f;

            GraphNode npcNode = graph.GetNode(npcId);
            if (npcNode == null) return 0f;

            // 1. 基础评分
            float baseScore = action.BaseScore;

            // 2. 装备/环境标签过滤 (RequiredTags)
            if (action.RequiredTags.Count > 0)
            {
                bool hasRequired = true;
                foreach (var tag in action.RequiredTags)
                {
                    // 在 NPC 连边中寻找拥有具备该 tag 的道具
                    bool found = false;
                    var outEdges = graph.GetOutEdges(npcId, "owns");
                    foreach (var edge in outEdges)
                    {
                        var itemNode = graph.GetNode(edge.TargetId);
                        if (itemNode != null && itemNode.HasTag(tag))
                        {
                            found = true;
                            break;
                        }
                    }
                    if (!found)
                    {
                        hasRequired = false;
                        break;
                    }
                }
                if (!hasRequired) return 0f; // 缺乏必要条件，无法执行
            }

            // 3. 距离修正 (DistanceModifier)
            float distanceModifier = 1.0f;
            if (!string.IsNullOrEmpty(action.TargetId) && graph.NodeExists(action.TargetId))
            {
                float dist = CalculateDistance(graph, npcId, action.TargetId);
                if (dist > action.MaxDistance)
                {
                    // 超出最大距离，按距离梯度衰减合适度
                    distanceModifier = 1.0f / (1.0f + 0.3f * (dist - action.MaxDistance));
                }
                else if (dist < action.MinDistance)
                {
                    // 低于最小距离
                    distanceModifier = 1.0f - Mathf.Clamp01((action.MinDistance - dist) / action.MinDistance) * 0.5f;
                }
            }

            // 4. 体力修正 (StaminaModifier)
            float staminaModifier = 1.0f;
            float currentStamina = npcNode.GetNumericProp("stamina", 100f);
            if (currentStamina < action.StaminaCost)
            {
                staminaModifier = 0.05f; // 体力不足，评分打入冷宫
            }

            // 5. 目标状态修正 (TargetStateModifier)
            float targetStateModifier = 1.0f;
            if (!string.IsNullOrEmpty(action.TargetId) && graph.NodeExists(action.TargetId))
            {
                GraphNode targetNode = graph.GetNode(action.TargetId);
                float isDead = targetNode.GetNumericProp("is_dead", 0f);
                float isStunned = targetNode.GetNumericProp("is_stunned", 0f);

                if (isDead > 0f)
                {
                    if (action.Type == ActionType.Attack)
                    {
                        return 0f; // 目标已死，不进行攻击，评分归零
                    }
                }
                else if (isStunned > 0f)
                {
                    if (action.Type == ActionType.Attack)
                    {
                        targetStateModifier = 1.3f; // 目标受控，增加攻击评分
                    }
                }
            }

            // 6. 动作链连击修正 (ComboModifier)
            float comboModifier = 1.0f;
            float comboBonus = 0f;
            if (!string.IsNullOrEmpty(lastActionId) && lastActionId == action.PredecessorActionId)
            {
                comboModifier = 1.25f; // 形成连击链，评分提升
                comboBonus = action.ComboBonus;
            }

            // 7. 经验信心值修正 (Confidence)
            float confidence = confidenceManager != null ? confidenceManager.GetConfidence(npcId, action.ActionId) : 1.0f;

            // 8. 综合汇总计算
            float finalScore = (baseScore * distanceModifier * staminaModifier * targetStateModifier * comboModifier + comboBonus) * confidence;

            action.FinalScore = finalScore;
            action.SelectedReason = $"DistMod: {distanceModifier:F2}, StaminaMod: {staminaModifier:F2}, ComboBonus: {comboBonus}, Confidence: {confidence:F2}";

            return finalScore;
        }

        private static float CalculateDistance(WorldGraph graph, string nodeAId, string nodeBId)
        {
            GraphNode nodeA = graph.GetNode(nodeAId);
            GraphNode nodeB = graph.GetNode(nodeBId);
            if (nodeA == null || nodeB == null) return 0f;

            // 优先读取 x, y 二维坐标
            float ax = nodeA.GetNumericProp("x", 0f);
            float ay = nodeA.GetNumericProp("y", 0f);
            float bx = nodeB.GetNumericProp("x", 0f);
            float by = nodeB.GetNumericProp("y", 0f);

            // 如果两个节点都无 x,y 属性，读取它们所在的地块位置计算距离
            bool hasA = nodeA.HasNumericProp("x");
            bool hasB = nodeB.HasNumericProp("x");

            if (!hasA || !hasB)
            {
                // 从 located_in 寻找关联地块坐标
                string locAId = GetLocatedId(graph, nodeAId);
                string locBId = GetLocatedId(graph, nodeBId);
                if (locAId != null && locBId != null)
                {
                    GraphNode locA = graph.GetNode(locAId);
                    GraphNode locB = graph.GetNode(locBId);
                    if (locA != null && locB != null)
                    {
                        ax = locA.GetNumericProp("x", 0f);
                        ay = locA.GetNumericProp("y", 0f);
                        bx = locB.GetNumericProp("x", 0f);
                        by = locB.GetNumericProp("y", 0f);
                    }
                }
            }

            float dx = ax - bx;
            float dy = ay - by;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        private static string GetLocatedId(WorldGraph graph, string nodeId)
        {
            var edges = graph.GetOutEdges(nodeId, "located_in");
            if (edges.Count > 0) return edges[0].TargetId;
            return null;
        }
    }
}
