using System;
using System.Collections.Generic;
using UnityEngine;
using Guishan.Box;

namespace Guishan.Execution
{
    /// <summary>
    /// 动作拆解与选择器 (动态评估版)
    /// 承接决策层动机输入，动态分析情境得分，完成原子动作拆解与执行中持续监视重算
    /// </summary>
    public class ActionSelector
    {
        private readonly ActionConfidence confidenceManager;

        public ActionSelector(ActionConfidence confidence)
        {
            this.confidenceManager = confidence ?? new ActionConfidence();
        }

        /// <summary>
        /// 根据决策层传来的动机，从候选动作库里拆解选出最合适的原子动作
        /// </summary>
        public ActionData SelectAction(WorldGraph graph, string npcId, string motive, string targetId, List<ActionData> candidates, string lastActionId)
        {
            if (graph == null || candidates == null || candidates.Count == 0) return null;

            ActionData bestAction = null;
            float maxScore = -1f;

            // 1. 根据动机初步筛选匹配动作类型
            List<ActionData> filteredCandidates = new List<ActionData>();
            foreach (var action in candidates)
            {
                // 绑定当前的目标实体
                action.TargetId = targetId;

                // 简单的动机与类型匹配
                if (motive == "combat" && (action.Type == ActionType.Attack || action.Type == ActionType.Move))
                {
                    filteredCandidates.Add(action);
                }
                else if (motive == "gather" && (action.Type == ActionType.Gather || action.Type == ActionType.Move))
                {
                    filteredCandidates.Add(action);
                }
                else if (motive == "smelt" && (action.Type == ActionType.Smelt || action.Type == ActionType.Move))
                {
                    filteredCandidates.Add(action);
                }
                else if (motive == "escape" && (action.Type == ActionType.Move || action.Type == ActionType.Rest))
                {
                    filteredCandidates.Add(action);
                }
                else if (motive == "idle")
                {
                    filteredCandidates.Add(action);
                }
            }

            // 如果无过滤结果，使用全部候选进行评估
            if (filteredCandidates.Count == 0)
            {
                filteredCandidates = candidates;
            }

            // 2. 动态评分评估
            foreach (var action in filteredCandidates)
            {
                float score = ActionScorer.CalculateScore(graph, npcId, action, lastActionId, confidenceManager);
                if (score > maxScore)
                {
                    maxScore = score;
                    bestAction = action;
                }
            }

            return bestAction;
        }

        /// <summary>
        /// 执行过程中每帧持续评估，检测环境/状态偏离度是否达到重规划触发阈值
        /// </summary>
        public bool ShouldReevaluate(WorldGraph graph, string npcId, ActionData activeAction, float initialDistance, float initialStamina)
        {
            if (graph == null || activeAction == null) return false;

            GraphNode npcNode = graph.GetNode(npcId);
            if (npcNode == null) return true;

            // 1. 检测目标是否存在与死亡状态
            if (!string.IsNullOrEmpty(activeAction.TargetId))
            {
                if (!graph.NodeExists(activeAction.TargetId))
                {
                    Debug.Log($"[ActionSelector] 持续评估：目标 {activeAction.TargetId} 消失，强制中断重算。");
                    return true;
                }

                GraphNode targetNode = graph.GetNode(activeAction.TargetId);
                if (targetNode.GetNumericProp("is_dead", 0f) > 0f)
                {
                    Debug.Log($"[ActionSelector] 持续评估：目标 {activeAction.TargetId} 已死亡，强制中断重算。");
                    return true;
                }

                // 2. 距离偏离度检测 (目标移动距离 > 50%)
                float curDist = CalculateDistance(graph, npcId, activeAction.TargetId);
                if (initialDistance > 0f)
                {
                    float distChangeRatio = Mathf.Abs(curDist - initialDistance) / initialDistance;
                    if (distChangeRatio >= 0.50f) // 距离变化超 50%
                    {
                        Debug.Log($"[ActionSelector] 持续评估：目标移动偏差 ({distChangeRatio:P}) 触发重算。");
                        return true;
                    }
                }
            }

            // 3. 体力耗尽度检测 (体力消耗超 30%)
            float currentStamina = npcNode.GetNumericProp("stamina", 100f);
            if (initialStamina > 0f)
            {
                float staminaUsageRatio = (initialStamina - currentStamina) / initialStamina;
                if (staminaUsageRatio >= 0.30f) // 体力下降超 30%
                {
                    Debug.Log($"[ActionSelector] 持续评估：体力下降偏差 ({staminaUsageRatio:P}) 触发重算。");
                    return true;
                }
            }

            return false;
        }

        private static float CalculateDistance(WorldGraph graph, string nodeAId, string nodeBId)
        {
            GraphNode nodeA = graph.GetNode(nodeAId);
            GraphNode nodeB = graph.GetNode(nodeBId);
            if (nodeA == null || nodeB == null) return 0f;

            float ax = nodeA.GetNumericProp("x", 0f);
            float ay = nodeA.GetNumericProp("y", 0f);
            float bx = nodeB.GetNumericProp("x", 0f);
            float by = nodeB.GetNumericProp("y", 0f);

            return Mathf.Sqrt((ax - bx) * (ax - bx) + (ay - by) * (ay - by));
        }
    }
}
