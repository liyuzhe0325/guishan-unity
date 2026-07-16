using System;
using System.Collections.Generic;
using UnityEngine;
using Guishan.Shared;
using Guishan.Brain;

namespace Guishan.Box
{
    // =============================================================================
    // 模块定位：箱 / 世界真相图（唯一权威状态）
    // 职责：节点/边/tag 索引、脏块、changeLog；正式世界写入走 ApplyChange（或批准事务路径）。
    // 关联：SceneSeedLoader / ActionScheduler / PhaseRuleEngine → WorldGraph → WorldViewSync（只拉快照）。
    // 扩展：加实体改种子/tag_*；勿发明 WorldChange.Payload / RelationMutation / can_*。
    // 红线：公开 DTO 不擅自改；View 禁止写图；禁止静默直改节点绕过 ApplyChange（对齐债见 CR-034）。
    // 文档：CONTRACT_SHORT.md · Object_Capability_Contract.md
    // =============================================================================
    [Serializable]
    public class WorldGraph : IReadOnlyWorldGraph, IWorldSnapshotProvider
    {
        // 核心内存存储
        private Dictionary<string, GraphNode> nodes = new Dictionary<string, GraphNode>();

        // 🌟 脏标记状态与集合（V2.0 下行同步脏块拉取）
        private readonly HashSet<string> dirtyEntities = new HashSet<string>();
        private bool isDirty = false;
        private readonly List<string> pendingSyncList = new List<string>();

        // 极速双向索引：出边表与入边表
        private Dictionary<string, List<GraphEdge>> outEdges = new Dictionary<string, List<GraphEdge>>();
        private Dictionary<string, List<GraphEdge>> inEdges = new Dictionary<string, List<GraphEdge>>();

        // 标签快速索引：标签 -> 节点ID集合
        private Dictionary<string, HashSet<string>> tagIndex = new Dictionary<string, HashSet<string>>();

        // 增量审计日志与时间戳
        private List<WorldChange> changeLog = new List<WorldChange>();
        private GameTime currentTime;

        public WorldGraph()
        {
            Clear();
        }

        public void Clear()
        {
            nodes.Clear();
            outEdges.Clear();
            inEdges.Clear();
            tagIndex.Clear();
            changeLog.Clear();
            currentTime = new GameTime(1, 0, 0); // 默认第一天子时一刻
            dirtyEntities.Clear();
            isDirty = false;
            pendingSyncList.Clear();
        }

        public GameTime GetCurrentTime() => currentTime;
        public void SetCurrentTime(GameTime time) => currentTime = time;

        #region == 只读检索接口 (O(1)) ==

        public GraphNode GetNode(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            return nodes.TryGetValue(id, out var node) ? node : null;
        }

        public bool NodeExists(string id) => nodes.ContainsKey(id);

        // 获取出边（我指向谁）
        public List<GraphEdge> GetOutEdges(string nodeId, string relationFilter = null)
        {
            var list = new List<GraphEdge>();
            if (outEdges.TryGetValue(nodeId, out var edges))
            {
                foreach (var edge in edges)
                {
                    if (relationFilter == null || edge.Relation == relationFilter)
                    {
                        list.Add(edge); // 返回浅拷贝列表，防止外部直接修改原边集合
                    }
                }
            }
            return list;
        }

        // 获取入边（谁指向我）
        public List<GraphEdge> GetInEdges(string nodeId, string relationFilter = null)
        {
            var list = new List<GraphEdge>();
            if (inEdges.TryGetValue(nodeId, out var edges))
            {
                foreach (var edge in edges)
                {
                    if (relationFilter == null || edge.Relation == relationFilter)
                    {
                        list.Add(edge);
                    }
                }
            }
            return list;
        }

        // 快速标签检索
        public List<GraphNode> QueryNodesByTag(string tag)
        {
            var results = new List<GraphNode>();
            if (tagIndex.TryGetValue(tag, out var ids))
            {
                foreach (var id in ids)
                {
                    if (nodes.TryGetValue(id, out var node))
                    {
                        results.Add(node);
                    }
                }
            }
            return results;
        }

        // 检查边是否存在
        public bool HasEdge(string fromId, string toId, string relation)
        {
            if (outEdges.TryGetValue(fromId, out var edges))
            {
                foreach (var edge in edges)
                {
                    if (edge.ToId == toId && edge.Relation == relation) return true;
                }
            }
            return false;
        }

        // 获取边关系强度
        public float GetEdgeStrength(string fromId, string toId, string relation)
        {
            if (outEdges.TryGetValue(fromId, out var edges))
            {
                foreach (var edge in edges)
                {
                    if (edge.ToId == toId && edge.Relation == relation) return edge.Strength;
                }
            }
            return 0f;
        }

        public List<GraphNode> GetAllNodes()
        {
            return new List<GraphNode>(nodes.Values);
        }

        #endregion

        #region == 统一修改接口 (脑层唯一写入通道) ==

        public void ApplyChange(WorldChange change)
        {
            TryApplyChange(change);
        }

        public bool TryApplyChange(WorldChange change)
        {
            if (!CanApplyChange(change))
            {
                if (change != null)
                {
                    Debug.LogWarning($"[WorldGraph][NO_OP] skipped invalid change type={change.Type} node={change.NodeId} target={change.TargetId} key={change.Key}");
                }
                return false;
            }

            ApplyChangeUnchecked(change);
            return true;
        }

        private bool CanApplyChange(WorldChange change)
        {
            if (change == null) return false;

            switch (change.Type)
            {
                case ChangeType.AddNode:
                    return !string.IsNullOrEmpty(change.NodeId);
                case ChangeType.RemoveNode:
                    return !string.IsNullOrEmpty(change.NodeId) && nodes.ContainsKey(change.NodeId);
                case ChangeType.AddEdge:
                    return !string.IsNullOrEmpty(change.NodeId) && !string.IsNullOrEmpty(change.TargetId);
                case ChangeType.RemoveEdge:
                    return !string.IsNullOrEmpty(change.NodeId)
                        && !string.IsNullOrEmpty(change.TargetId)
                        && HasEdge(change.NodeId, change.TargetId, change.Relation);
                case ChangeType.ModifyNumericProp:
                case ChangeType.ModifyStringProp:
                case ChangeType.ModifyPosition:
                case ChangeType.AddTag:
                case ChangeType.RemoveTag:
                    return !string.IsNullOrEmpty(change.NodeId) && nodes.ContainsKey(change.NodeId);
                default:
                    return false;
            }
        }

        private void ApplyChangeUnchecked(WorldChange change)
        {
            change.Timestamp = currentTime; // 自动打上当前时间戳

            // 遥测审计：向天道元脑自动报备图变更动作 (DEC-020)
            if (MetaBrain.Instance != null)
            {
                MetaBrain.Instance.RecordChange(change);
            }

            switch (change.Type)
            {
                case ChangeType.AddNode:
                    ExecuteAddNode(change);
                    break;
                case ChangeType.RemoveNode:
                    ExecuteRemoveNode(change);
                    break;
                case ChangeType.AddEdge:
                    ExecuteAddEdge(change);
                    // 🌟 响应式派发：边新增事件
                    WorldGraphEventBus.DispatchEdgeChanged(change.NodeId, change.TargetId, change.Relation, true);
                    break;
                case ChangeType.RemoveEdge:
                    ExecuteRemoveEdge(change);
                    // 🌟 响应式派发：边删除事件
                    WorldGraphEventBus.DispatchEdgeChanged(change.NodeId, change.TargetId, change.Relation, false);
                    break;
                case ChangeType.ModifyNumericProp:
                    ExecuteModifyNumericProp(change);
                    // 🌟 响应式派发：数值属性变更事件
                    WorldGraphEventBus.DispatchPropertyChanged(change.NodeId, change.Key, change.FloatValue, null, true);
                    break;
                case ChangeType.ModifyStringProp:
                    ExecuteModifyStringProp(change);
                    // 🌟 响应式派发：字符串属性变更事件
                    WorldGraphEventBus.DispatchPropertyChanged(change.NodeId, change.Key, 0f, change.StringValue, false);
                    break;
                case ChangeType.ModifyPosition:
                    ExecuteModifyPosition(change);
                    break;
                case ChangeType.AddTag:
                    ExecuteAddTag(change);
                    break;
                case ChangeType.RemoveTag:
                    ExecuteRemoveTag(change);
                    break;
            }

            changeLog.Add(change);

            // 🌟 脏标记收集（V2.0 下行帧末拉取同步）
            if (!string.IsNullOrEmpty(change.NodeId))
            {
                dirtyEntities.Add(change.NodeId);
                isDirty = true;
                if (nodes.TryGetValue(change.NodeId, out var node))
                {
                    node.Version++;
                }
            }
        }

        private void ExecuteAddNode(WorldChange c)
        {
            var node = new GraphNode(c.NodeId, c.StringValue)
            {
                CreatedAt = currentTime,
                Position = c.PositionValue
            };
            // 新建节点时 Position 与 numeric 对齐
            MirrorPositionToNumeric(node, c.PositionValue);
            nodes[c.NodeId] = node;

            // 初始化出入边插槽
            if (!outEdges.ContainsKey(c.NodeId)) outEdges[c.NodeId] = new List<GraphEdge>();
            if (!inEdges.ContainsKey(c.NodeId)) inEdges[c.NodeId] = new List<GraphEdge>();
        }

        private void ExecuteRemoveNode(WorldChange c)
        {
            if (nodes.TryGetValue(c.NodeId, out var node))
            {
                c.BackupNode = node.Clone(); // 备份用于还原

                // 移除标签索引
                foreach (var tag in node.Tags)
                {
                    if (tagIndex.TryGetValue(tag, out var ids)) ids.Remove(c.NodeId);
                }

                nodes.Remove(c.NodeId);

                // 注意：在完整逻辑中，移除节点需要断开它所有的出入边。这里假定脑层会同步派发 RemoveEdge。
            }
        }

        private void ExecuteAddEdge(WorldChange c)
        {
            var edge = new GraphEdge(c.NodeId, c.TargetId, c.Relation, c.Category)
            {
                Strength = c.FloatValue,
                CreatedAt = currentTime
            };

            // 默认继承参数设置（可根据 Category 决定）
            if (c.Category == "emotion")
            {
                edge.DecayRate = 0.05f; // 情绪默认衰减
                edge.ResidueRate = 0.3f; // 30% 因果残余
            }

            // 双向索引挂载
            if (!outEdges.ContainsKey(c.NodeId)) outEdges[c.NodeId] = new List<GraphEdge>();
            outEdges[c.NodeId].Add(edge);

            if (!inEdges.ContainsKey(c.TargetId)) inEdges[c.TargetId] = new List<GraphEdge>();
            inEdges[c.TargetId].Add(edge);
        }

        private void ExecuteRemoveEdge(WorldChange c)
        {
            if (outEdges.TryGetValue(c.NodeId, out var oList))
            {
                var edge = oList.Find(e => e.ToId == c.TargetId && e.Relation == c.Relation);
                if (edge != null)
                {
                    c.BackupEdge = edge.Clone(); // 备份
                    oList.Remove(edge);
                }
            }
            if (inEdges.TryGetValue(c.TargetId, out var iList))
            {
                var edge = iList.Find(e => e.FromId == c.NodeId && e.Relation == c.Relation);
                if (edge != null) iList.Remove(edge);
            }
        }

        private void ExecuteModifyNumericProp(WorldChange c)
        {
            if (nodes.TryGetValue(c.NodeId, out var node))
            {
                c.OldFloatValue = node.GetNumericProp(c.Key, 0f);
                node.SetNumericProp(c.Key, c.FloatValue);
                // 免疫系统·先天屏障：numeric 空间坐标 ↔ Position 自动对齐（防 View/距离门双真相）
                MirrorNumericAxisToPosition(node, c.Key, c.FloatValue);
            }
        }

        private void ExecuteModifyStringProp(WorldChange c)
        {
            if (nodes.TryGetValue(c.NodeId, out var node))
            {
                c.OldStringValue = node.GetStringProp(c.Key, "");
                node.SetStringProp(c.Key, c.StringValue);
            }
        }

        private void ExecuteModifyPosition(WorldChange c)
        {
            if (nodes.TryGetValue(c.NodeId, out var node))
            {
                c.OldPositionValue = node.Position;
                node.Position = c.PositionValue;
                // 对称镜像：Position → numeric x/y/z
                MirrorPositionToNumeric(node, c.PositionValue);
            }
        }

        private static void MirrorNumericAxisToPosition(GraphNode node, string key, float value)
        {
            if (string.IsNullOrEmpty(key) || node == null) return;
            var p = node.Position;
            if (string.Equals(key, "x", StringComparison.Ordinal))
                p.x = value;
            else if (string.Equals(key, "y", StringComparison.Ordinal))
                p.y = value;
            else if (string.Equals(key, "z", StringComparison.Ordinal))
                p.z = value;
            else
                return;
            node.Position = p;
        }

        private static void MirrorPositionToNumeric(GraphNode node, Vector3 position)
        {
            if (node == null) return;
            node.SetNumericProp("x", position.x);
            node.SetNumericProp("y", position.y);
            node.SetNumericProp("z", position.z);
        }

        private void ExecuteAddTag(WorldChange c)
        {
            if (nodes.TryGetValue(c.NodeId, out var node))
            {
                node.AddTag(c.Key);
                // 同步维护标签索引
                if (!tagIndex.ContainsKey(c.Key)) tagIndex[c.Key] = new HashSet<string>();
                tagIndex[c.Key].Add(c.NodeId);
            }
        }

        private void ExecuteRemoveTag(WorldChange c)
        {
            if (nodes.TryGetValue(c.NodeId, out var node))
            {
                node.RemoveTag(c.Key);
                // 同步维护标签索引
                if (tagIndex.TryGetValue(c.Key, out var ids))
                {
                    ids.Remove(c.NodeId);
                }
            }
        }

        #endregion

        #region == 历史回溯与撤销接口 (因果回溯支持) ==

        public void RollbackToTime(GameTime targetTime)
        {
            // 倒序撤销修改
            for (int i = changeLog.Count - 1; i >= 0; i--)
            {
                var change = changeLog[i];
                if (change.Timestamp <= targetTime) break;

                UndoChange(change);
                changeLog.RemoveAt(i);
            }
            currentTime = targetTime;
        }

        private void UndoChange(WorldChange c)
        {
            switch (c.Type)
            {
                case ChangeType.AddNode:
                    nodes.Remove(c.NodeId);
                    outEdges.Remove(c.NodeId);
                    inEdges.Remove(c.NodeId);
                    break;
                case ChangeType.RemoveNode:
                    if (c.BackupNode != null)
                    {
                        nodes[c.NodeId] = c.BackupNode;
                        foreach (var tag in c.BackupNode.Tags)
                        {
                            if (!tagIndex.ContainsKey(tag)) tagIndex[tag] = new HashSet<string>();
                            tagIndex[tag].Add(c.NodeId);
                        }
                    }
                    break;
                case ChangeType.AddEdge:
                    if (outEdges.TryGetValue(c.NodeId, out var oList))
                        oList.RemoveAll(e => e.ToId == c.TargetId && e.Relation == c.Relation);
                    if (inEdges.TryGetValue(c.TargetId, out var iList))
                        iList.RemoveAll(e => e.FromId == c.NodeId && e.Relation == c.Relation);
                    break;
                case ChangeType.RemoveEdge:
                    if (c.BackupEdge != null)
                    {
                        if (!outEdges.ContainsKey(c.NodeId)) outEdges[c.NodeId] = new List<GraphEdge>();
                        outEdges[c.NodeId].Add(c.BackupEdge);

                        if (!inEdges.ContainsKey(c.TargetId)) inEdges[c.TargetId] = new List<GraphEdge>();
                        inEdges[c.TargetId].Add(c.BackupEdge);
                    }
                    break;
                case ChangeType.ModifyNumericProp:
                    if (nodes.TryGetValue(c.NodeId, out var nodeNum))
                    {
                        nodeNum.SetNumericProp(c.Key, c.OldFloatValue);
                        MirrorNumericAxisToPosition(nodeNum, c.Key, c.OldFloatValue);
                    }
                    break;
                case ChangeType.ModifyStringProp:
                    if (nodes.TryGetValue(c.NodeId, out var nodeStr))
                        nodeStr.SetStringProp(c.Key, c.OldStringValue);
                    break;
                case ChangeType.ModifyPosition:
                    if (nodes.TryGetValue(c.NodeId, out var nodePos))
                    {
                        nodePos.Position = c.OldPositionValue;
                        MirrorPositionToNumeric(nodePos, c.OldPositionValue);
                    }
                    break;
                case ChangeType.AddTag:
                    // 撤销“加标签”= “删标签”
                    if (nodes.TryGetValue(c.NodeId, out var nodeUndoAddTag))
                    {
                        nodeUndoAddTag.RemoveTag(c.Key);
                        if (tagIndex.TryGetValue(c.Key, out var idsA)) idsA.Remove(c.NodeId);
                    }
                    break;
                case ChangeType.RemoveTag:
                    // 撤销“删标签”= “加标签”
                    if (nodes.TryGetValue(c.NodeId, out var nodeUndoRmTag))
                    {
                        nodeUndoRmTag.AddTag(c.Key);
                        if (!tagIndex.ContainsKey(c.Key)) tagIndex[c.Key] = new HashSet<string>();
                        tagIndex[c.Key].Add(c.NodeId);
                    }
                    break;
            }
        }

        #endregion

        #region == 时间流逝情绪衰减 (Tick) ==

        public void TickDecay(float deltaDecayAmount = 0.05f)
        {
            var edgesToRemove = new List<GraphEdge>();

            // 遍历所有出边，对 "emotion" 边进行衰减
            foreach (var kvp in outEdges)
            {
                foreach (var edge in kvp.Value)
                {
                    if (edge.Category == "emotion")
                    {
                        edge.Strength -= edge.DecayRate;
                        if (edge.Strength <= 0f)
                        {
                            edgesToRemove.Add(edge);
                        }
                    }
                }
            }

            // 安全清理已磨灭的情感线
            foreach (var edge in edgesToRemove)
            {
                ApplyChange(new WorldChange
                {
                    Type = ChangeType.RemoveEdge,
                    NodeId = edge.FromId,
                    TargetId = edge.ToId,
                    Relation = edge.Relation
                });
            }
        }

        #endregion

        #region == 存档与反序列化（拍平结构） ==

        [Serializable]
        public class FlatGraphData
        {
            public GameTime CurrentTime;
            public List<GraphNode> Nodes = new List<GraphNode>();
            public List<GraphEdge> Edges = new List<GraphEdge>();
        }

        public string SaveToJson()
        {
            var data = new FlatGraphData { CurrentTime = this.currentTime };

            // 保存节点
            foreach (var node in nodes.Values)
            {
                data.Nodes.Add(node);
            }

            // 保存所有的边（避免重复，只从出边表提取）
            foreach (var list in outEdges.Values)
            {
                data.Edges.AddRange(list);
            }

            return JsonUtility.ToJson(data, true);
        }

        public void LoadFromJson(string json)
        {
            Clear();
            if (string.IsNullOrEmpty(json)) return;

            var data = JsonUtility.FromJson<FlatGraphData>(json);
            this.currentTime = data.CurrentTime;

            // 1. 载入节点并重建标签索引
            foreach (var node in data.Nodes)
            {
                nodes[node.Id] = node;
                outEdges[node.Id] = new List<GraphEdge>();
                inEdges[node.Id] = new List<GraphEdge>();

                foreach (var tag in node.Tags)
                {
                    if (!tagIndex.ContainsKey(tag)) tagIndex[tag] = new HashSet<string>();
                    tagIndex[tag].Add(node.Id);
                }
            }

            // 2. 载入边并重建双向索引
            foreach (var edge in data.Edges)
            {
                if (outEdges.ContainsKey(edge.FromId)) outEdges[edge.FromId].Add(edge);
                if (inEdges.ContainsKey(edge.ToId)) inEdges[edge.ToId].Add(edge);
            }
        }

        #endregion

        #region == V2.0 下行帧末脏块拉取同步接口 ==

        public SyncPackage GetLatestPackage()
        {
            if (!isDirty && dirtyEntities.Count == 0)
            {
                return null;
            }

            int currentFrame = Time.frameCount;

            // 寻找玩家
            Vector3 playerPos = Vector3.zero;
            GraphNode playerNode = GetNode("player");
            bool hasPlayer = playerNode != null;
            if (hasPlayer)
            {
                playerPos = playerNode.Position;
            }

            int totalNPCs = nodes.Count;
            float radiusFull = totalNPCs > 500 ? 20f : 30f;
            int farInterval = totalNPCs > 500 ? 15 : 10;

            SyncPackage pkg = SyncPackagePool.GetPackage();

            // 复制队列进行遍历，避免迭代时修改集合
            pendingSyncList.Clear();
            pendingSyncList.AddRange(dirtyEntities);

            int packedCount = 0;
            foreach (var entityId in pendingSyncList)
            {
                if (packedCount >= 200)
                {
                    break; // 单包负载限制 200
                }

                GraphNode node = GetNode(entityId);
                if (node == null)
                {
                    // 实体已被销毁/删除。分发销毁快照
                    var snap = SyncPackagePool.GetSnapshot();
                    snap.EntityId = entityId;
                    snap.HP = -1f; // 约定 -1f 代表销毁
                    pkg.Entities.Add(snap);

                    dirtyEntities.Remove(entityId);
                    packedCount++;
                    continue;
                }

                // 只有 NodeType 为 Character, Object 或 Item 的节点我们需要进行视图同步
                if (node.NodeType != "Character" && node.NodeType != "Object" && node.NodeType != "Item")
                {
                    // 其它纯逻辑节点只更新 Version，无需同步到窗层画面
                    dirtyEntities.Remove(entityId);
                    continue;
                }

                float dist = hasPlayer ? Vector3.Distance(playerPos, node.Position) : 0f;
                bool shouldSync = false;
                bool positionOnly = false;

                if (!hasPlayer || dist < radiusFull)
                {
                    shouldSync = true;
                }
                else if (dist >= radiusFull && dist <= 80f)
                {
                    shouldSync = (currentFrame % 2 == 0);
                }
                else // dist > 80f
                {
                    shouldSync = (currentFrame % farInterval == 0);
                    positionOnly = true;
                }

                if (shouldSync)
                {
                    var snap = SyncPackagePool.GetSnapshot();
                    snap.EntityId = node.Id;
                    snap.Position = node.Position;
                    snap.Version = node.Version;
                    snap.PositionOnly = positionOnly;

                    // 同步基础结构属性
                    snap.NodeType = node.NodeType;
                    snap.PrefabId = node.GetStringProp("prefab_id", "");
                    snap.PrefabPath = node.GetStringProp("prefab_path", "");

                    if (!positionOnly)
                    {
                        snap.State = node.GetStringProp("state", "");
                        snap.Name = node.GetStringProp("name", "");

                        if (node.HasNumericProp("hp"))
                        {
                            snap.HP = node.GetNumericProp("hp");
                            snap.HasHP = true;
                        }
                        else
                        {
                            snap.HP = 0f;
                            snap.HasHP = false;
                        }

                        if (node.HasNumericProp("stamina"))
                        {
                            snap.Stamina = node.GetNumericProp("stamina");
                            snap.HasStamina = true;
                        }
                        else
                        {
                            snap.Stamina = 0f;
                            snap.HasStamina = false;
                        }

                        foreach (var tag in node.Tags)
                        {
                            snap.Tags.Add(tag);
                        }
                    }

                    pkg.Entities.Add(snap);

                    dirtyEntities.Remove(entityId);
                    packedCount++;
                }
            }

            if (dirtyEntities.Count == 0)
            {
                isDirty = false;
            }

            if (pkg.Entities.Count == 0)
            {
                SyncPackagePool.ReleasePackage(pkg);
                return null;
            }

            return pkg;
        }

        public SyncPackage GetSnapshot()
        {
            return GetLatestPackage();
        }

        #endregion
    }
}
