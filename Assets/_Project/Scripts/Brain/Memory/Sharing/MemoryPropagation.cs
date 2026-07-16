using System;
using System.Collections.Generic;
using UnityEngine;
using Guishan.Box;
using Guishan.Shared;

namespace Guishan.Brain.Memory
{
    /// <summary>
    /// 记忆社交共享传播控制器
    /// 计算 NPC 间的信任度、兴趣对齐、传播损耗及动机反馈效果
    /// </summary>
    public static class MemoryPropagation
    {
        public static MemoryShareEvent PropagateMemory(WorldGraph graph, string srcNpcId, string dstNpcId, string memoryId, ShareMotivation motivation)
        {
            if (graph == null || !graph.NodeExists(srcNpcId) || !graph.NodeExists(dstNpcId) || !graph.NodeExists(memoryId))
            {
                return null;
            }

            GraphNode srcNode = graph.GetNode(srcNpcId);
            GraphNode dstNode = graph.GetNode(dstNpcId);
            GraphNode memNode = graph.GetNode(memoryId);
            MemoryNode srcMemory = MemoryNode.FromGraphNode(graph, memNode);

            if (srcMemory == null) return null;

            // 1. 获取社交关系强度 (comrade_of 或者是社交连边权重，若无则默认为 0.2f 陌生人关系)
            float relationStrength = 0.2f;
            var outEdges = graph.GetOutEdges(srcNpcId, "comrade_of");
            foreach (var edge in outEdges)
            {
                if (edge.ToId == dstNpcId)
                {
                    relationStrength = edge.Weight > 0f ? edge.Weight : 1.0f; // Weight 若为默认 0 则视作 1.0
                    break;
                }
            }

            // 2. 提取最强情绪强度
            float maxEmotionVal = 0.5f;
            foreach (var val in srcMemory.EmotionalTags.Values)
            {
                if (val > maxEmotionVal) maxEmotionVal = val;
            }

            // 3. 计算兴趣匹配度 (如果接收者在图中也拥有关于 SubjectId 或者是 ObjectId 的记忆，说明对其感兴趣)
            float interestAlignment = 0.5f;
            var dstMemories = graph.GetOutEdges(dstNpcId, "has_memory");
            foreach (var edge in dstMemories)
            {
                GraphNode subMemNode = graph.GetNode(edge.TargetId);
                if (subMemNode != null && (subMemNode.GetStringProp("subject_id", "") == srcMemory.SubjectId || subMemNode.GetStringProp("object_id", "") == srcMemory.ObjectId))
                {
                    interestAlignment = 0.9f;
                    break;
                }
            }

            // 4. 传播概率计算: 关系强度 * 重要性 * 情绪 * 兴趣
            float acceptanceRate = relationStrength * srcMemory.Importance * maxEmotionVal * interestAlignment;

            // 确保有基础接受率
            acceptanceRate = Mathf.Clamp(acceptanceRate, 0.05f, 0.95f);

            // 5. 随机摇筛子决定传播结果
            float roll = UnityEngine.Random.value;
            MemoryShareResult result;
            if (roll <= acceptanceRate)
            {
                result = MemoryShareResult.Accepted;
            }
            else if (roll <= acceptanceRate * 1.5f)
            {
                result = MemoryShareResult.Partial;
            }
            else
            {
                result = MemoryShareResult.Rejected;
            }

            string resultingMemId = null;

            // 6. 执行传播后果
            if (result == MemoryShareResult.Accepted || result == MemoryShareResult.Partial)
            {
                float lossFactor = result == MemoryShareResult.Accepted ? 0.8f : 0.4f;

                // 创建损耗克隆记忆
                resultingMemId = $"mem_prop_{UnityEngine.Random.Range(100, 999)}";
                MemoryNode propMemory = new MemoryNode
                {
                    Id = resultingMemId,
                    SubjectId = srcMemory.SubjectId,
                    VerbType = srcMemory.VerbType,
                    ObjectId = srcMemory.ObjectId,
                    Context = srcMemory.Context + $" (由 {srcNpcId} 告知)",
                    Strength = srcMemory.Strength * lossFactor,
                    Importance = srcMemory.Importance * 0.9f,
                    RecallCount = 0,
                    LoopOrigin = srcMemory.LoopOrigin,
                    CreatedAt = TimeManager.Instance != null ? TimeManager.Instance.CurrentTime : new GameTime(1, 0, 0)
                };

                // 克隆情绪并衰减
                foreach (var kvp in srcMemory.EmotionalTags)
                {
                    propMemory.EmotionalTags[kvp.Key] = kvp.Value * 0.9f;
                }
                propMemory.Tags.Add("shared");
                propMemory.Tags.Add($"from_{srcNpcId}");

                // 写入接收者记忆中
                var createChanges = MemoryNode.BuildCreateChanges(propMemory, dstNpcId);
                foreach (var change in createChanges)
                {
                    graph.ApplyChange(change);
                }

                // 7. 共享动机后效影响
                ApplyMotivationEffects(graph, srcNpcId, dstNpcId, srcMemory.SubjectId, motivation);
            }

            // 返回共享事件记录
            return new MemoryShareEvent
            {
                EventId = $"evt_share_{UnityEngine.Random.Range(100, 999)}",
                Timestamp = TimeManager.Instance != null ? TimeManager.Instance.CurrentTime : new GameTime(1, 0, 0),
                SourceId = srcNpcId,
                SourceMemoryId = memoryId,
                Motivation = motivation,
                TargetId = dstNpcId,
                AcceptanceRate = acceptanceRate,
                Result = result,
                ResultingMemoryId = resultingMemId
            };
        }

        private static void ApplyMotivationEffects(WorldGraph graph, string srcId, string dstId, string subjectId, ShareMotivation motivation)
        {
            if (motivation == ShareMotivation.Warning)
            {
                // 警告他人：提升接收者的警觉度
                GraphNode dstNode = graph.GetNode(dstId);
                if (dstNode != null)
                {
                    float currentAlert = dstNode.GetNumericProp("alert_level", 0f);
                    graph.ApplyChange(new WorldChange
                    {
                        Type = ChangeType.ModifyNumericProp,
                        NodeId = dstId,
                        Key = "alert_level",
                        FloatValue = Mathf.Min(100f, currentAlert + 30f)
                    });
                    Debug.Log($"[Memory Share] 警告动机生效：接收者 {dstId} 警觉度提升 30 点。");
                }
            }
            else if (motivation == ShareMotivation.Intimidation)
            {
                // 恐吓：让接收者对分享者产生恐惧记忆
                string fearMemId = $"mem_fear_{UnityEngine.Random.Range(100, 999)}";
                MemoryNode fearMemory = new MemoryNode
                {
                    Id = fearMemId,
                    SubjectId = srcId,
                    VerbType = "intimidated",
                    Context = $"{srcId} 恐吓了我",
                    Strength = 0.8f,
                    Importance = 0.7f,
                    CreatedAt = TimeManager.Instance != null ? TimeManager.Instance.CurrentTime : new GameTime(1, 0, 0)
                };
                fearMemory.EmotionalTags["fear"] = 0.8f;
                fearMemory.Tags.Add("fear");

                var createChanges = MemoryNode.BuildCreateChanges(fearMemory, dstId);
                foreach (var change in createChanges)
                {
                    graph.ApplyChange(change);
                }
                Debug.Log($"[Memory Share] 恐吓动机生效：接收者 {dstId} 获得了对 {srcId} 的恐惧记忆。");
            }
            else if (motivation == ShareMotivation.Gossip || motivation == ShareMotivation.Bonding)
            {
                // 八卦与示好：提升双方的 comrade_of 关系边权重 (+0.1f)
                var outEdges = graph.GetOutEdges(srcId, "comrade_of");
                foreach (var edge in outEdges)
                {
                    if (edge.ToId == dstId)
                    {
                        float currentWeight = edge.Weight > 0f ? edge.Weight : 0.5f;
                        float newWeight = Mathf.Min(1.0f, currentWeight + 0.1f);
                        // 移除老连边，加新连边 (由于 WorldGraph 的边一般由 AddEdge 更改，我们可以通过重新 AddEdge 覆盖权重)
                        graph.ApplyChange(new WorldChange
                        {
                            Type = ChangeType.AddEdge,
                            NodeId = srcId,
                            TargetId = dstId,
                            Relation = "comrade_of",
                            Category = "social",
                            FloatValue = newWeight
                        });
                        break;
                    }
                }
                Debug.Log($"[Memory Share] 八卦/示好生效：{srcId} 与 {dstId} 的社交关系拉近。");
            }
        }
    }
}
