using System;
using System.Collections.Generic;
using UnityEngine;
using Guishan.Box;

namespace Guishan.Execution
{
    /// <summary>
    /// 导航层网格精确路径规划器
    /// 负责将战术通道细化为物理坐标路点，并在执行中进行共线平滑、重规划条件校验
    /// </summary>
    public class NavigationPlanner
    {
        private readonly TacticalPlanner tacticalPlanner = new TacticalPlanner();

        /// <summary>
        /// 基于战术地块路由和精确目标，规划物理路点点集
        /// </summary>
        public PathResult PlanDetailedPath(WorldGraph graph, string npcId, string startLocId, string targetLocId, Vector2 finalPreciseTarget)
        {
            PathResult pathResult = new PathResult();
            if (graph == null) return pathResult;

            // 1. 获取战术地块层通道
            List<string> locRoute = tacticalPlanner.PlanLocationRoute(graph, npcId, startLocId, targetLocId);
            if (locRoute.Count == 0) return pathResult;

            pathResult.TraversedLocationIds.AddRange(locRoute);

            // 2. 转换为物理坐标路点 (直接以地块的中心点为基础路点)
            List<Vector2> rawPoints = new List<Vector2>();
            foreach (var locId in locRoute)
            {
                GraphNode locNode = graph.GetNode(locId);
                if (locNode != null)
                {
                    float x = locNode.GetNumericProp("x", 0f);
                    float y = locNode.GetNumericProp("y", 0f);
                    rawPoints.Add(new Vector2(x, y));
                }
            }

            // 追加最终精确目标点 (如玩家的具体坐标)
            if (rawPoints.Count > 0)
            {
                float distToFinal = Vector2.Distance(rawPoints[rawPoints.Count - 1], finalPreciseTarget);
                if (distToFinal > 0.5f)
                {
                    rawPoints.Add(finalPreciseTarget);
                }
            }
            else
            {
                rawPoints.Add(finalPreciseTarget);
            }

            // 3. 路径平滑 (共线化简)
            List<Vector2> smoothedPoints = SmoothPath(rawPoints);
            pathResult.Waypoints.AddRange(smoothedPoints);

            return pathResult;
        }

        /// <summary>
        /// 校验目标是否大幅偏移 (目标位移 > 2 米)，指示是否触发重规划
        /// </summary>
        public bool ShouldReplan(Vector2 initialTargetPos, Vector2 currentTargetPos)
        {
            return Vector2.Distance(initialTargetPos, currentTargetPos) >= 2.0f;
        }

        private List<Vector2> SmoothPath(List<Vector2> rawPoints)
        {
            if (rawPoints.Count <= 2) return rawPoints;

            List<Vector2> result = new List<Vector2> { rawPoints[0] };

            for (int i = 1; i < rawPoints.Count - 1; i++)
            {
                Vector2 prev = result[result.Count - 1];
                Vector2 curr = rawPoints[i];
                Vector2 next = rawPoints[i + 1];

                // 计算 prev->curr 和 curr->next 两个向量的夹角
                Vector2 d1 = (curr - prev).normalized;
                Vector2 d2 = (next - curr).normalized;

                float dot = Vector2.Dot(d1, d2);
                // 夹角极小（共线）时跳过当前点 curr，直接连接 prev 和 next
                if (dot < 0.996f) // 约等于 5 度以内的偏差
                {
                    result.Add(curr);
                }
            }

            result.Add(rawPoints[rawPoints.Count - 1]);
            return result;
        }
    }
}
