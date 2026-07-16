using System;
using UnityEngine;
using Guishan.Box;
using Guishan.Shared;

namespace Guishan.Brain.Perception
{
    /// <summary>
    /// 空间距离条件评估器：判断目标是否在感知者的感官（视距/听距/自定义距离）范围内
    /// </summary>
    public class LocationEvaluator : IConditionEvaluator
    {
        public string ConditionType => "location";

        public bool Evaluate(IReadOnlyWorldGraph graph, GraphNode conditionNode, PerceptionSnapshot perceiverSnapshot, GraphNode targetNode)
        {
            if (targetNode == null) return false;

            // 1. 获取目标实体的坐标
            float targetX = 0f;
            float targetY = 0f;

            if (targetNode.HasTag("location"))
            {
                targetX = targetNode.GetNumericProp("x", 0f);
                targetY = targetNode.GetNumericProp("y", 0f);
            }
            else
            {
                var locEdges = graph.GetOutEdges(targetNode.Id, "located_in");
                if (locEdges.Count > 0)
                {
                    GraphNode locNode = graph.GetNode(locEdges[0].TargetId);
                    if (locNode != null)
                    {
                        targetX = locNode.GetNumericProp("x", 0f);
                        targetY = locNode.GetNumericProp("y", 0f);
                    }
                }
                else
                {
                    // 没有所在位置的悬空节点，无法被空间感知
                    return false;
                }
            }

            // 2. 计算距离
            float dx = perceiverSnapshot.X - targetX;
            float dy = perceiverSnapshot.Y - targetY;
            float distance = Mathf.Sqrt(dx * dx + dy * dy);

            // 3. 判断感官介质与范围限制
            string medium = conditionNode.GetStringProp("perception_medium", "vision");
            float maxAllowedDistance = conditionNode.GetNumericProp("max_distance", -1f);

            // 如果节点上显式限定了距离限制
            if (maxAllowedDistance >= 0f && distance > maxAllowedDistance)
            {
                return false;
            }

            // 根据视听感官限制进一步判定
            if (medium.ToLower() == "hearing")
            {
                return distance <= perceiverSnapshot.HearingDistance;
            }
            else // vision 视觉
            {
                return distance <= perceiverSnapshot.VisionDistance;
            }
        }
    }
}
