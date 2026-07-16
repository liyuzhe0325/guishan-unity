using System;
using System.Collections.Generic;
using UnityEngine;
using Guishan.Shared;

namespace Guishan.Brain.Memory
{
    /// <summary>
    /// 记忆库排序与检索权重评分计算器
    /// 模拟心理学认知记忆：结合记忆强度、时间新近度、提取频次与重要性得出提取评分
    /// </summary>
    public static class MemorySorter
    {
        public static void SortMemories(List<MemoryNode> list, float currentKe)
        {
            if (list == null || list.Count == 0) return;

            // 计算每条记忆的评分并降序排序
            list.Sort((a, b) =>
            {
                float scoreA = CalculateScore(a, currentKe);
                float scoreB = CalculateScore(b, currentKe);
                return scoreB.CompareTo(scoreA); // 降序
            });
        }

        public static float CalculateScore(MemoryNode node, float currentKe)
        {
            if (node == null) return 0f;

            // 1. 强度分数 (Strength, 权重 1.0f)
            // 如果处于抑制状态，强度大幅打折为 30%
            float effectiveStrength = node.Strength;
            if (node.IsSuppressed)
            {
                effectiveStrength *= Mathf.Clamp01(1.0f - node.SuppressionFactor);
            }

            // 2. 新近度分数 (Recency, 权重 0.7f)
            float createKe = node.CreatedAt != null ? (float)node.CreatedAt.ToTotalKe() : 0f;
            float dt = Math.Max(0f, currentKe - createKe);
            // 距离当前时间越近，新近度得分越高 (渐近双曲衰减)
            float recencyScore = 1.0f / (1.0f + 0.005f * dt);

            // 3. 提取频度分数 (Frequency, 权重 0.3f)
            // 提取次数越多分数越高，最高为 1.0
            float frequencyScore = Mathf.Min(1.0f, node.RecallCount * 0.05f);

            // 4. 重要性分数 (Importance, 权重 0.5f)
            float importanceScore = node.Importance;

            // 5. 综合计算基础评分
            float baseScore = (effectiveStrength * 1.0f) + (recencyScore * 0.7f) + (frequencyScore * 0.3f) + (importanceScore * 0.5f);

            // 6. 模糊区间置信度折算 (0.4-0.7模糊，0.1-0.4淡忘)
            if (node.Strength < 0.4f)
            {
                baseScore *= 0.5f; // 淡忘记忆
            }
            else if (node.Strength < 0.7f)
            {
                baseScore *= 0.8f; // 模糊记忆
            }

            return baseScore;
        }
    }
}
