using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using Guishan.Box;
using Guishan.Shared;
using Guishan.Brain.Perception;

namespace Guishan.Brain.Memory
{
    // =============================================================================
    // 模块定位：脑 / 规则③ 记忆层（七层栈 · 编码/检索/遗忘）
    // 职责：MemoryNode 写入图、去重合并、查询排序、强化衰减与时辰遗忘。
    // 关联：Perception/Decision/Feedback → MemoryProvider → GraphNode(memory tag)；⑥ 残余见 MemoryResidueConverter。
    // 扩展：新记忆类型扩 MemoryNode 字段须过合同；社交传播走 MemoryPropagation，勿直改边。
    // 红线：写图经 WorldChange/ApplyChange；DTO MemoryNode 语义不擅自改；≠ 流言服务（⑦）。
    // 文档：brain-rule-entry-directory §1 ③/⑥ · CONTRACT_SHORT
    // =============================================================================
    public class MemoryProvider : IMemoryProvider
    {
        private WorldGraph GetGraph() => WorldGraphLocator.Active;

        private float GetCurrentKe()
        {
            return TimeManager.Instance != null ? (float)TimeManager.Instance.CurrentTime.ToTotalKe() : 0f;
        }

        private GameTime GetCurrentGameTime()
        {
            return TimeManager.Instance != null ? TimeManager.Instance.CurrentTime : new GameTime(1, 0, 0);
        }

        // ==========================================
        // 1. 新增、合并与去重机制 (Memory Encoding)
        // ==========================================
        public void AddMemory(string npcId, MemoryNode mem)
        {
            WorldGraph graph = GetGraph();
            if (graph == null || !graph.NodeExists(npcId)) return;

            // 1.1 相似记忆判定与去重合并 (相同 SubjectId, VerbType, 且时间差在 24 刻/6时辰内)
            List<MemoryNode> existingMemories = RetrieveMemoriesFromGraph(graph, npcId);
            MemoryNode similar = existingMemories.Find(m =>
                m.SubjectId == mem.SubjectId &&
                m.VerbType == mem.VerbType &&
                Math.Abs(m.CreatedAt.ToTotalKe() - mem.CreatedAt.ToTotalKe()) < 24f);

            if (similar != null)
            {
                // 合并至老记忆节点中
                List<WorldChange> mergeChanges = new List<WorldChange>();

                // 强度叠加与上限
                float newStrength = Mathf.Min(1.0f, similar.Strength + mem.Strength * 0.5f);
                mergeChanges.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = similar.Id, Key = "strength", FloatValue = newStrength });

                // 重要性取最大
                float newImportance = Mathf.Max(similar.Importance, mem.Importance);
                mergeChanges.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = similar.Id, Key = "importance", FloatValue = newImportance });

                // 情绪叠加
                foreach (var kvp in mem.EmotionalTags)
                {
                    similar.EmotionalTags.TryGetValue(kvp.Key, out float oldVal);
                    float newVal = Mathf.Min(1.0f, oldVal + kvp.Value);
                    mergeChanges.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = similar.Id, Key = "emotion_" + kvp.Key, FloatValue = newVal });
                }

                // 时间刷新
                mergeChanges.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = similar.Id, Key = "created_day", FloatValue = mem.CreatedAt.Day });
                mergeChanges.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = similar.Id, Key = "created_shichen", FloatValue = mem.CreatedAt.Shichen });
                mergeChanges.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = similar.Id, Key = "created_ke", FloatValue = mem.CreatedAt.Ke });

                foreach (var change in mergeChanges)
                {
                    graph.ApplyChange(change);
                }
                Debug.Log($"[Memory] 合并相似记忆：{similar.Id} 强度升级为 {newStrength}。");
            }
            else
            {
                // 全新记忆节点创建
                var createChanges = MemoryNode.BuildCreateChanges(mem, npcId);
                foreach (var change in createChanges)
                {
                    graph.ApplyChange(change);
                }
                Debug.Log($"[Memory] 编码新记忆：{mem.Id} 已关联至 NPC {npcId}。");
            }

            // 🌟 性能与机制联动：记忆更新强制失效感知缓存，使新心智立刻影响感知
            PerceptionCache.Invalidate(npcId);
        }

        // ==========================================
        // 2. 核心多维查询与排序提取 (Memory Retrieval)
        // ==========================================
        public List<MemoryNode> GetMemories(string npcId, string targetId = null)
        {
            WorldGraph graph = GetGraph();
            List<MemoryNode> list = RetrieveMemoriesFromGraph(graph, npcId);

            if (!string.IsNullOrEmpty(targetId))
            {
                list = list.FindAll(m => m.SubjectId == targetId || m.ObjectId == targetId);
            }

            SortAndMarkRecalled(graph, list);
            return list;
        }

        public List<MemoryNode> GetMemoriesByType(string npcId, string verbType)
        {
            WorldGraph graph = GetGraph();
            List<MemoryNode> list = RetrieveMemoriesFromGraph(graph, npcId);
            list = list.FindAll(m => m.VerbType == verbType);

            SortAndMarkRecalled(graph, list);
            return list;
        }

        public List<MemoryNode> GetMemoriesByTag(string npcId, string tag)
        {
            WorldGraph graph = GetGraph();
            List<MemoryNode> list = RetrieveMemoriesFromGraph(graph, npcId);
            list = list.FindAll(m => m.Tags.Contains(tag));

            SortAndMarkRecalled(graph, list);
            return list;
        }

        public List<MemoryNode> GetRecentMemories(string npcId, float durationKe)
        {
            WorldGraph graph = GetGraph();
            List<MemoryNode> list = RetrieveMemoriesFromGraph(graph, npcId);
            float currentKe = GetCurrentKe();
            list = list.FindAll(m => currentKe - m.CreatedAt.ToTotalKe() <= durationKe);

            SortAndMarkRecalled(graph, list);
            return list;
        }

        public MemoryNode GetMemoryById(string npcId, string memoryId)
        {
            WorldGraph graph = GetGraph();
            if (graph == null || !graph.NodeExists(memoryId)) return null;
            return MemoryNode.FromGraphNode(graph, graph.GetNode(memoryId));
        }

        public List<MemoryNode> GetAssociatedMemories(string npcId, string memoryId)
        {
            WorldGraph graph = GetGraph();
            var mem = GetMemoryById(npcId, memoryId);
            if (mem == null) return new List<MemoryNode>();

            List<MemoryNode> list = new List<MemoryNode>();
            foreach (var assocId in mem.AssociationStrength.Keys)
            {
                var assocMem = GetMemoryById(npcId, assocId);
                if (assocMem != null)
                {
                    list.Add(assocMem);
                }
            }

            SortAndMarkRecalled(graph, list);
            return list;
        }

        // ==========================================
        // 3. 记忆载体附着与靠近感知 (Memory Carriers)
        // ==========================================
        public List<MemoryNode> GetMemoriesAtLocation(string locationId)
        {
            return GetMemoriesFromCarrierTarget(locationId);
        }

        public List<MemoryNode> GetMemoriesOnItem(string itemId)
        {
            return GetMemoriesFromCarrierTarget(itemId);
        }

        private List<MemoryNode> GetMemoriesFromCarrierTarget(string targetId)
        {
            WorldGraph graph = GetGraph();
            List<MemoryNode> list = new List<MemoryNode>();
            if (graph == null || !graph.NodeExists(targetId)) return list;

            // 在图中寻找 targetId ──[carries_memory]──> memoryNodeId 关系边
            var carrierEdges = graph.GetOutEdges(targetId, "carries_memory");
            foreach (var edge in carrierEdges)
            {
                GraphNode node = graph.GetNode(edge.TargetId);
                if (node != null && node.HasTag("memory"))
                {
                    var mem = MemoryNode.FromGraphNode(graph, node);
                    if (mem != null) list.Add(mem);
                }
            }

            MemorySorter.SortMemories(list, GetCurrentKe());
            return list;
        }

        // ==========================================
        // 4. 记忆抑制与释放 (Memory Suppression)
        // ==========================================
        public void SuppressMemory(string npcId, string memoryId)
        {
            WorldGraph graph = GetGraph();
            if (graph != null && graph.NodeExists(memoryId))
            {
                graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = memoryId, Key = "is_suppressed", FloatValue = 1f });
                graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = memoryId, Key = "suppression_factor", FloatValue = 0.7f }); // 扣减 70% 权重 (Strength * 0.3)
            }
        }

        public void ReleaseSuppression(string npcId, string memoryId)
        {
            WorldGraph graph = GetGraph();
            if (graph != null && graph.NodeExists(memoryId))
            {
                graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = memoryId, Key = "is_suppressed", FloatValue = 0f });
                graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = memoryId, Key = "suppression_factor", FloatValue = 0f });
            }
        }

        // ==========================================
        // 5. 反馈强化与衰减 (Memory Lifecycle Feedback)
        // ==========================================
        public void ProvideFeedback(string npcId, string memoryId, string outcome)
        {
            WorldGraph graph = GetGraph();
            if (graph == null || !graph.NodeExists(memoryId)) return;

            GraphNode node = graph.GetNode(memoryId);
            float strength = node.GetNumericProp("strength", 1.0f);

            if (outcome == "success")
            {
                // 成功：强化记忆 +0.12f，并使未来衰减减半 (multiplier = 0.5f)
                float newStrength = Mathf.Min(1.0f, strength + 0.12f);
                graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = memoryId, Key = "strength", FloatValue = newStrength });
                graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = memoryId, Key = "decay_multiplier", FloatValue = 0.5f });
            }
            else if (outcome == "failure")
            {
                // 失败：折损记忆 -0.04f，并使未来衰减翻倍 (multiplier = 2.0f)
                float newStrength = Mathf.Max(0f, strength - 0.04f);
                graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = memoryId, Key = "strength", FloatValue = newStrength });
                graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = memoryId, Key = "decay_multiplier", FloatValue = 2.0f });
            }

            // 反馈算作一次检索
            float recallCount = node.GetNumericProp("recall_count", 0f);
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = memoryId, Key = "recall_count", FloatValue = recallCount + 1f });

            GameTime now = GetCurrentGameTime();
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = memoryId, Key = "recalled_day", FloatValue = now.Day });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = memoryId, Key = "recalled_shichen", FloatValue = now.Shichen });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = memoryId, Key = "recalled_ke", FloatValue = now.Ke });

            // 🌟 性能与机制联动：反馈强化或衰减记忆后，强制失效感知缓存
            PerceptionCache.Invalidate(npcId);
        }

        // ==========================================
        // 6. 时辰客观衰减与遗忘运转 (Memory Decay)
        // ==========================================
        public void ProcessHourlyDecay(float elapsedShichen)
        {
            WorldGraph graph = GetGraph();
            if (graph == null) return;

            var memoryNodes = graph.QueryNodesByTag("memory");
            float currentKe = GetCurrentKe();

            foreach (var node in memoryNodes)
            {
                float strength = node.GetNumericProp("strength", 1.0f);
                float decayMultiplier = node.GetNumericProp("decay_multiplier", 1.0f);

                // 24 时辰以上未被检索，产生闲置衰减
                float lastRecalledKe = GetLastRecalledKe(node);
                bool isIdle = (currentKe - lastRecalledKe) >= 96f; // 24时辰 = 96刻

                float baseDecay = 0.01f;
                float idleDecay = isIdle ? 0.02f : 0f;

                float totalDecay = (baseDecay + idleDecay) * elapsedShichen * decayMultiplier;
                float newStrength = strength - totalDecay;

                if (newStrength <= 0.1f)
                {
                    // 遗忘：销毁记忆节点
                    graph.ApplyChange(new WorldChange { Type = ChangeType.RemoveNode, NodeId = node.Id });
                    Debug.Log($"[Memory] 遗忘：记忆节点 {node.Id} 因强度归零({newStrength})而被销毁。");
                }
                else
                {
                    graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = node.Id, Key = "strength", FloatValue = newStrength });
                }
            }
        }

        // ==========================================
        // 7. 诊断明细报告工具 (Debug tool)
        // ==========================================
        public string GetMemoryReport(string npcId)
        {
            WorldGraph graph = GetGraph();
            List<MemoryNode> list = RetrieveMemoriesFromGraph(graph, npcId);
            MemorySorter.SortMemories(list, GetCurrentKe());

            StringBuilder sb = new StringBuilder();
            sb.AppendLine($"=== NPC {npcId} 记忆层诊断报告 ===");
            sb.AppendLine($"活跃记忆数: {list.Count}");
            foreach (var m in list)
            {
                sb.AppendLine($"- [{m.Id}] 强度: {m.Strength:F2}, 重要性: {m.Importance:F2}, 动作: {m.VerbType}, 主体: {m.SubjectId}, 客体: {m.ObjectId}, 检索次数: {m.RecallCount}");
                sb.AppendLine($"  创建时间: Day {m.CreatedAt.Day} 时辰 {m.CreatedAt.Shichen}");
                if (m.IsSuppressed) sb.AppendLine($"  [已抑制] 抑制因子: {m.SuppressionFactor:F2}");
                if (m.IsResidue) sb.AppendLine($"  [轮回残余] 保真度: {m.ResidueQuality}");
            }
            return sb.ToString();
        }

        // ==========================================
        // 内部辅助
        // ==========================================
        private List<MemoryNode> RetrieveMemoriesFromGraph(WorldGraph graph, string npcId)
        {
            List<MemoryNode> list = new List<MemoryNode>();
            if (graph == null) return list;

            // 查找 npcId ──[has_memory]──> MemoryNode 关系边
            var edges = graph.GetOutEdges(npcId, "has_memory");
            foreach (var edge in edges)
            {
                GraphNode node = graph.GetNode(edge.TargetId);
                if (node != null && node.HasTag("memory"))
                {
                    MemoryNode mem = MemoryNode.FromGraphNode(graph, node);
                    if (mem != null)
                    {
                        list.Add(mem);
                    }
                }
            }
            return list;
        }

        private void SortAndMarkRecalled(WorldGraph graph, List<MemoryNode> list)
        {
            float currentKe = GetCurrentKe();
            MemorySorter.SortMemories(list, currentKe);

            // 更新检索次数和时间戳
            GameTime now = GetCurrentGameTime();
            foreach (var mem in list)
            {
                // 检索次数累加
                graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = mem.Id, Key = "recall_count", FloatValue = mem.RecallCount + 1f });

                // 时间戳刷新
                graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = mem.Id, Key = "recalled_day", FloatValue = now.Day });
                graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = mem.Id, Key = "recalled_shichen", FloatValue = now.Shichen });
                graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = mem.Id, Key = "recalled_ke", FloatValue = now.Ke });

                // 局部实例同步（防止同一次会话里引用旧数据）
                mem.RecallCount++;
                mem.LastRecalledAt = now;
            }
        }

        private float GetLastRecalledKe(GraphNode node)
        {
            int rDay = (int)node.GetNumericProp("recalled_day", 1f);
            int rShichen = (int)node.GetNumericProp("recalled_shichen", 0f);
            int rKe = (int)node.GetNumericProp("recalled_ke", 0f);
            return (float)new GameTime(rDay, rShichen, rKe).ToTotalKe();
        }
    }
}
