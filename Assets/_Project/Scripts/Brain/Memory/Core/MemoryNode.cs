using System;
using System.Collections.Generic;
using Guishan.Box;
using Guishan.Shared;

namespace Guishan.Brain.Memory
{
    // 见 MemoryProvider 模块头（③ 记忆节点 DTO）
    /// <summary>
    /// 强类型记忆节点
    /// 扮演图数据库中 GraphNode (NodeType == "Memory") 的 C# 强类型包装器
    /// </summary>
    public class MemoryNode
    {
        public string Id { get; set; }
        public string OwnerId { get; set; }

        // 记忆基本内容
        public string SubjectId { get; set; }
        public string VerbType { get; set; }
        public string ObjectId { get; set; }
        public string Context { get; set; }

        // 记忆属性
        public float Strength { get; set; }
        public float Importance { get; set; }
        public int RecallCount { get; set; }

        // 情绪标签 {"fear": 0.7, "joy": 0.2}
        public Dictionary<string, float> EmotionalTags { get; } = new Dictionary<string, float>();

        // 分类标签
        public List<string> Tags { get; } = new List<string>();

        // 时间属性
        public GameTime CreatedAt { get; set; }
        public GameTime LastRecalledAt { get; set; }
        public int LoopOrigin { get; set; }

        // 残余与轮回属性
        public bool IsResidue { get; set; }
        public string ResidueQuality { get; set; } // "high", "low", "fragment"

        // 抑制状态
        public bool IsSuppressed { get; set; }
        public float SuppressionFactor { get; set; } // 0-1

        // 冲突状态
        public bool HasConflict { get; set; }
        public string ConflictResolution { get; set; } // "strength_wins", "recency_wins", "unresolved"

        // 外部植入源信息
        public ExternalSourceInfo ExternalSource { get; set; }

        // 联想关联关系：记忆 ID ──> 关联强度 (由图中的 associated_with 边映射)
        public Dictionary<string, float> AssociationStrength { get; } = new Dictionary<string, float>();

        public static MemoryNode FromGraphNode(IReadOnlyWorldGraph graph, GraphNode node)
        {
            if (node == null || !node.HasTag("memory")) return null;

            var mem = new MemoryNode
            {
                Id = node.Id,
                SubjectId = node.GetStringProp("subject_id", null),
                VerbType = node.GetStringProp("verb_type", null),
                ObjectId = node.GetStringProp("object_id", null),
                Context = node.GetStringProp("context", null),
                Strength = node.GetNumericProp("strength", 1.0f),
                Importance = node.GetNumericProp("importance", 0.5f),
                RecallCount = (int)node.GetNumericProp("recall_count", 0f),
                LoopOrigin = (int)node.GetNumericProp("loop_origin", 1f),
                IsResidue = node.GetNumericProp("is_residue", 0f) > 0f,
                ResidueQuality = node.GetStringProp("residue_quality", null),
                IsSuppressed = node.GetNumericProp("is_suppressed", 0f) > 0f,
                SuppressionFactor = node.GetNumericProp("suppression_factor", 1.0f),
                HasConflict = node.GetNumericProp("has_conflict", 0f) > 0f,
                ConflictResolution = node.GetStringProp("conflict_resolution", "unresolved")
            };

            // 1. 获取 OwnerId (来自 has_memory 边的源节点)
            var ownerEdges = graph.GetInEdges(node.Id, "has_memory");
            if (ownerEdges.Count > 0)
            {
                mem.OwnerId = ownerEdges[0].SourceId;
            }

            // 2. 解析情绪标签 (从以 emotion_ 开头的属性中读取)
            foreach (var propName in node.GetAllNumericPropKeys())
            {
                if (propName.StartsWith("emotion_"))
                {
                    string emotionName = propName.Substring("emotion_".Length);
                    mem.EmotionalTags[emotionName] = node.GetNumericProp(propName);
                }
            }

            // 3. 解析分类标签 (从以逗号分隔的 tags 属性中读取)
            string tagsStr = node.GetStringProp("tags", null);
            if (!string.IsNullOrEmpty(tagsStr))
            {
                string[] parts = tagsStr.Split(',');
                foreach (var part in parts)
                {
                    mem.Tags.Add(part.Trim());
                }
            }

            // 4. 解析时间属性
            int cDay = (int)node.GetNumericProp("created_day", 1f);
            int cShichen = (int)node.GetNumericProp("created_shichen", 0f);
            int cKe = (int)node.GetNumericProp("created_ke", 0f);
            mem.CreatedAt = new GameTime(cDay, cShichen, cKe);

            int rDay = (int)node.GetNumericProp("recalled_day", 1f);
            int rShichen = (int)node.GetNumericProp("recalled_shichen", 0f);
            int rKe = (int)node.GetNumericProp("recalled_ke", 0f);
            mem.LastRecalledAt = new GameTime(rDay, rShichen, rKe);

            // 5. 解析外部植入源信息
            string srcType = node.GetStringProp("ext_source_type", null);
            if (!string.IsNullOrEmpty(srcType))
            {
                mem.ExternalSource = new ExternalSourceInfo
                {
                    SourceType = srcType,
                    ImplantPower = node.GetNumericProp("ext_implant_power", 1.0f),
                    IsVerified = node.GetNumericProp("ext_is_verified", 0f) > 0f
                };
                int iDay = (int)node.GetNumericProp("ext_implanted_day", 1f);
                int iShichen = (int)node.GetNumericProp("ext_implanted_shichen", 0f);
                int iKe = (int)node.GetNumericProp("ext_implanted_ke", 0f);
                mem.ExternalSource.ImplantedAt = new GameTime(iDay, iShichen, iKe);
            }

            // 6. 解析联想关联关系 (来自 associated_with 边)
            var assocEdges = graph.GetOutEdges(node.Id, "associated_with");
            foreach (var edge in assocEdges)
            {
                mem.AssociationStrength[edge.TargetId] = edge.Weight;
            }

            return mem;
        }

        public static List<WorldChange> BuildCreateChanges(MemoryNode mem, string targetNpcId)
        {
            var list = new List<WorldChange>();

            // 1. 新增节点
            list.Add(new WorldChange { Type = ChangeType.AddNode, NodeId = mem.Id, NodeType = "Memory", Category = "memory" });
            list.Add(new WorldChange { Type = ChangeType.AddTag, NodeId = mem.Id, Tag = "memory" });

            // 2. 映射基本属性
            if (!string.IsNullOrEmpty(mem.SubjectId))
                list.Add(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = mem.Id, Key = "subject_id", StringValue = mem.SubjectId });
            if (!string.IsNullOrEmpty(mem.VerbType))
                list.Add(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = mem.Id, Key = "verb_type", StringValue = mem.VerbType });
            if (!string.IsNullOrEmpty(mem.ObjectId))
                list.Add(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = mem.Id, Key = "object_id", StringValue = mem.ObjectId });
            if (!string.IsNullOrEmpty(mem.Context))
                list.Add(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = mem.Id, Key = "context", StringValue = mem.Context });

            list.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = mem.Id, Key = "strength", FloatValue = mem.Strength });
            list.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = mem.Id, Key = "importance", FloatValue = mem.Importance });
            list.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = mem.Id, Key = "recall_count", FloatValue = mem.RecallCount });
            list.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = mem.Id, Key = "loop_origin", FloatValue = mem.LoopOrigin });
            list.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = mem.Id, Key = "is_residue", FloatValue = mem.IsResidue ? 1f : 0f });

            if (!string.IsNullOrEmpty(mem.ResidueQuality))
                list.Add(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = mem.Id, Key = "residue_quality", StringValue = mem.ResidueQuality });

            list.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = mem.Id, Key = "is_suppressed", FloatValue = mem.IsSuppressed ? 1f : 0f });
            list.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = mem.Id, Key = "suppression_factor", FloatValue = mem.SuppressionFactor });
            list.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = mem.Id, Key = "has_conflict", FloatValue = mem.HasConflict ? 1f : 0f });

            if (!string.IsNullOrEmpty(mem.ConflictResolution))
                list.Add(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = mem.Id, Key = "conflict_resolution", StringValue = mem.ConflictResolution });

            // 3. 映射情绪
            foreach (var kvp in mem.EmotionalTags)
            {
                list.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = mem.Id, Key = "emotion_" + kvp.Key, FloatValue = kvp.Value });
            }

            // 4. 映射分类标签
            if (mem.Tags.Count > 0)
            {
                string tagsJoined = string.Join(",", mem.Tags);
                list.Add(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = mem.Id, Key = "tags", StringValue = tagsJoined });
            }

            // 5. 映射创建时间
            if (mem.CreatedAt != null)
            {
                list.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = mem.Id, Key = "created_day", FloatValue = mem.CreatedAt.Day });
                list.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = mem.Id, Key = "created_shichen", FloatValue = mem.CreatedAt.Shichen });
                list.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = mem.Id, Key = "created_ke", FloatValue = mem.CreatedAt.Ke });
            }

            // 6. 映射外部植入源
            if (mem.ExternalSource != null)
            {
                list.Add(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = mem.Id, Key = "ext_source_type", StringValue = mem.ExternalSource.SourceType });
                list.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = mem.Id, Key = "ext_implant_power", FloatValue = mem.ExternalSource.ImplantPower });
                list.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = mem.Id, Key = "ext_is_verified", FloatValue = mem.ExternalSource.IsVerified ? 1f : 0f });
                if (mem.ExternalSource.ImplantedAt != null)
                {
                    list.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = mem.Id, Key = "ext_implanted_day", FloatValue = mem.ExternalSource.ImplantedAt.Day });
                    list.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = mem.Id, Key = "ext_implanted_shichen", FloatValue = mem.ExternalSource.ImplantedAt.Shichen });
                    list.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = mem.Id, Key = "ext_implanted_ke", FloatValue = mem.ExternalSource.ImplantedAt.Ke });
                }
            }

            // 7. 连接 NPC have 边 (has_memory)
            list.Add(new WorldChange
            {
                Type = ChangeType.AddEdge,
                SourceId = targetNpcId,
                TargetId = mem.Id,
                Relation = "has_memory",
                Category = "knowledge"
            });

            return list;
        }
    }

    public class ExternalSourceInfo
    {
        public string SourceType { get; set; } // "dream_monster", "pet", "underworld", "player"
        public float ImplantPower { get; set; }
        public GameTime ImplantedAt { get; set; }
        public bool IsVerified { get; set; }
    }
}
