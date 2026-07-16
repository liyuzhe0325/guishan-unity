using System;
using System.Collections.Generic;
using UnityEngine;
using Guishan.Box;

namespace Guishan.Execution
{
    /// <summary>
    /// 避碰规划器 (ORCA 机制简化模拟)
    /// 解决多 NPC 推挤，实现狭窄通道优先级让行及对玩家的最优避让
    /// </summary>
    public class AvoidancePlanner
    {
        private const float DetectionRadius = 5.0f;
        private const float MinSpacing = 0.8f;

        public Vector2 CalculateAvoidanceVelocity(WorldGraph graph, string npcId, Vector2 currentPos, Vector2 preferredVelocity)
        {
            if (graph == null) return preferredVelocity;

            GraphNode selfNode = graph.GetNode(npcId);
            if (selfNode == null) return preferredVelocity;

            float selfPriority = selfNode.GetNumericProp("priority_level", 50f);

            // 1. 寻找 5 米范围内的所有其他 Character/Player 节点
            List<GraphNode> neighbors = new List<GraphNode>();
            var characters = graph.QueryNodesByTag("character");

            foreach (var character in characters)
            {
                if (character.Id == npcId) continue;

                float cx = character.GetNumericProp("x", 0f);
                float cy = character.GetNumericProp("y", 0f);
                float dist = Vector2.Distance(currentPos, new Vector2(cx, cy));

                if (dist <= DetectionRadius)
                {
                    neighbors.Add(character);
                }
            }

            if (neighbors.Count == 0)
            {
                return preferredVelocity; // 无邻近实体，直接输出期望速度
            }

            Vector2 avoidanceForce = Vector2.zero;
            bool shouldStop = false;

            // 2. 对每个邻居计算碰撞规避
            foreach (var neighbor in neighbors)
            {
                float nx = neighbor.GetNumericProp("x", 0f);
                float ny = neighbor.GetNumericProp("y", 0f);
                Vector2 neighborPos = new Vector2(nx, ny);

                Vector2 toNeighbor = neighborPos - currentPos;
                float distance = toNeighbor.magnitude;

                if (distance < 0.1f) continue;

                // 2.1 玩家最高优先级让行判定
                if (neighbor.Id == "player")
                {
                    if (distance <= 2.0f)
                    {
                        // 距离玩家极近，直接完全停行让路
                        shouldStop = true;
                        break;
                    }
                }

                // 2.2 狭窄通道对头避让判定 (如果都在同一狭窄通道，优先级低的让行)
                float neighborPriority = neighbor.GetNumericProp("priority_level", 50f);
                if (distance <= 3.0f && selfPriority < neighborPriority)
                {
                    // 对方优先级高，自己减速靠边
                    shouldStop = true;
                    break;
                }

                // 2.3 普通 ORCA 碰撞微调：施加横向侧向偏离排斥力
                if (distance < DetectionRadius)
                {
                    // 越近排斥力越大
                    float forceStrength = (DetectionRadius - distance) / DetectionRadius;

                    // 计算法线向量 (侧向偏离)
                    Vector2 normal = new Vector2(-toNeighbor.y, toNeighbor.x).normalized;

                    // 顺着期望速度偏角法向推开
                    if (Vector2.Dot(normal, preferredVelocity) < 0f)
                    {
                        normal = -normal;
                    }

                    avoidanceForce += normal * forceStrength;
                }
            }

            if (shouldStop)
            {
                // 让行：速度归零或极低
                return Vector2.zero;
            }

            if (avoidanceForce != Vector2.zero)
            {
                // 将规避排斥力注入期望速度，进行速度方向的微调偏转
                Vector2 adjustedVelocity = preferredVelocity + avoidanceForce * preferredVelocity.magnitude * 0.8f;
                // 限制最大速度
                return adjustedVelocity.normalized * preferredVelocity.magnitude;
            }

            return preferredVelocity;
        }
    }
}
