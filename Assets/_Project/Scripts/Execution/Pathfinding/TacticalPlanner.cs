using System;
using System.Collections.Generic;
using UnityEngine;
using Guishan.Box;

namespace Guishan.Execution
{
    /// <summary>
    /// 战术层规划器
    /// 执行区域地块级别的 A* 粗规划，结合 NPC 路线偏好（大路/小路）对地块开销（Cost）实施动态偏导修正
    /// </summary>
    public class TacticalPlanner
    {
        public List<string> PlanLocationRoute(WorldGraph graph, string npcId, string startLocId, string targetLocId)
        {
            if (graph == null || !graph.NodeExists(startLocId) || !graph.NodeExists(targetLocId))
            {
                return new List<string>();
            }

            if (startLocId == targetLocId)
            {
                return new List<string> { startLocId };
            }

            // 1. 初始化 A* 数据
            var openSet = new List<string> { startLocId };
            var cameFrom = new Dictionary<string, string>();
            var gScore = new Dictionary<string, float> { [startLocId] = 0f };
            var fScore = new Dictionary<string, float> { [startLocId] = Heuristic(graph, startLocId, targetLocId) };

            while (openSet.Count > 0)
            {
                // 寻找 fScore 最小节点
                string current = openSet[0];
                float minF = float.MaxValue;
                foreach (var node in openSet)
                {
                    if (fScore.TryGetValue(node, out float f) && f < minF)
                    {
                        minF = f;
                        current = node;
                    }
                }

                if (current == targetLocId)
                {
                    return ReconstructPath(cameFrom, current);
                }

                openSet.Remove(current);

                // 遍历相邻地块
                var edges = graph.GetOutEdges(current, "connected_to");
                foreach (var edge in edges)
                {
                    string neighbor = edge.TargetId;
                    if (!graph.NodeExists(neighbor)) continue;

                    float tentativeG = gScore[current] + CalculateStepCost(graph, npcId, current, neighbor);

                    if (!gScore.TryGetValue(neighbor, out float oldG) || tentativeG < oldG)
                    {
                        cameFrom[neighbor] = current;
                        gScore[neighbor] = tentativeG;
                        fScore[neighbor] = tentativeG + Heuristic(graph, neighbor, targetLocId);

                        if (!openSet.Contains(neighbor))
                        {
                            openSet.Add(neighbor);
                        }
                    }
                }
            }

            return new List<string>(); // 寻路失败
        }

        private float Heuristic(WorldGraph graph, string locAId, string locBId)
        {
            GraphNode a = graph.GetNode(locAId);
            GraphNode b = graph.GetNode(locBId);
            if (a == null || b == null) return 0f;

            float ax = a.GetNumericProp("x", 0f);
            float ay = a.GetNumericProp("y", 0f);
            float bx = b.GetNumericProp("x", 0f);
            float by = b.GetNumericProp("y", 0f);

            return Mathf.Sqrt((ax - bx) * (ax - bx) + (ay - by) * (ay - by));
        }

        private float CalculateStepCost(WorldGraph graph, string npcId, string fromLocId, string toLocId)
        {
            GraphNode fromNode = graph.GetNode(fromLocId);
            GraphNode toNode = graph.GetNode(toLocId);
            if (fromNode == null || toNode == null) return 1f;

            // 基础代价：欧氏距离
            float fx = fromNode.GetNumericProp("x", 0f);
            float fy = fromNode.GetNumericProp("y", 0f);
            float tx = toNode.GetNumericProp("x", 0f);
            float ty = toNode.GetNumericProp("y", 0f);
            float baseDistance = Mathf.Sqrt((fx - tx) * (fx - tx) + (fy - ty) * (fy - ty));

            // NPC 路线偏好乘数修正
            float preferenceMultiplier = 1.0f;

            if (npcId == "npc_laotie") // 老铁：偏好安全大路 (road 开销折半，forest 开销翻倍)
            {
                if (toNode.HasTag("road"))
                {
                    preferenceMultiplier = 0.5f;
                }
                else if (toNode.HasTag("forest"))
                {
                    preferenceMultiplier = 2.0f;
                }
            }
            else if (npcId == "npc_awang") // 阿旺：偏好隐蔽林间 (forest 开销折半，road 开销翻倍)
            {
                if (toNode.HasTag("forest"))
                {
                    preferenceMultiplier = 0.5f;
                }
                else if (toNode.HasTag("road"))
                {
                    preferenceMultiplier = 2.0f;
                }
            }

            return baseDistance * preferenceMultiplier;
        }

        private List<string> ReconstructPath(Dictionary<string, string> cameFrom, string current)
        {
            var path = new List<string> { current };
            while (cameFrom.TryGetValue(current, out string parent))
            {
                current = parent;
                path.Insert(0, current);
            }
            return path;
        }
    }
}
