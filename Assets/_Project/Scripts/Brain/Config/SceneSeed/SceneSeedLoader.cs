using System;
using System.Collections.Generic;
using Guishan.Box;
using Guishan.Brain.Config;
using Guishan.Shared;
using Guishan.View.PrefabBinding;
using UnityEngine;

namespace Guishan.Brain.SceneSeed
{
    public class LoadResult
    {
        public bool Success;
        public int NodesWritten;
        public int EdgesWritten;
        public ValidationReport Report;
    }

    // =============================================================================
    // 模块定位：脑 / SceneSeed 装填入口（DEC-066）
    // 职责：校验种子 JSON/Asset → 全量替换或批准路径写入 WorldGraph；失败须保旧图（不半清）。
    // 关联：Play 种子 / Baseline → SceneSeedLoader → WorldGraph；Validator 在同目录。
    // 扩展：场景内容改种子与模板，不硬编码进 Bootstrap；模板权威走 Hybrid Map/Materialize。
    // 红线：Load 失败不得留下半清图；禁止发明非合同字段；飞轮 JSON 不是正式运行时。
    // 文档：docs/reference（SceneSeed / Design_Config）· CURRENT_TASK M1 闭包记录
    // =============================================================================
    public static class SceneSeedLoader
    {
        public static bool FullReplaceLoad(WorldGraph graph, string json, out LoadResult loadResult)
        {
            if (graph == null)
            {
                loadResult = new LoadResult { Success = false, Report = new ValidationReport() };
                loadResult.Report.AddError("L-00", "Target graph is null.");
                return false;
            }
            try
            {
                var asset = Newtonsoft.Json.JsonConvert.DeserializeObject<SceneSeedAsset>(json);
                var registry = ResolveRegistry(asset);
                return FullReplaceLoad(graph, json, registry, out loadResult);
            }
            catch (Exception ex)
            {
                loadResult = new LoadResult { Success = false, Report = new ValidationReport() };
                loadResult.Report.AddError("V-00", $"JSON deserialization exception: {ex.Message}");
                return false;
            }
        }

        public static bool FullReplaceLoad(WorldGraph graph, SceneSeedAsset asset, out LoadResult loadResult)
        {
            var registry = ResolveRegistry(asset);
            return FullReplaceLoad(graph, asset, registry, out loadResult);
        }

        /// <summary>
        /// Prefer explicitly loaded M2 customs; always re-compose seed inline templates.
        /// </summary>
        public static IDesignConfigRegistry ResolveRegistry(SceneSeedAsset asset)
        {
            if (ConfigRegistry.TryGetLoadedDesignConfig(out var loaded))
            {
                return PlayBaselineDesignConfig.ComposeWithAssetTemplates(loaded, asset);
            }

            return PlayBaselineDesignConfig.Create(asset);
        }

        public static bool FullReplaceLoad(WorldGraph graph, string json, IDesignConfigRegistry registry, out LoadResult loadResult)
        {
            if (graph == null)
            {
                loadResult = new LoadResult { Success = false, Report = new ValidationReport() };
                loadResult.Report.AddError("L-00", "Target graph is null.");
                return false;
            }

            var report = SceneSeedValidator.Validate(json, registry, out var asset);
            if (!report.is_valid || asset == null)
            {
                loadResult = new LoadResult { Success = false, NodesWritten = 0, EdgesWritten = 0, Report = report };
                return false;
            }

            return LoadInternal(graph, asset, registry, report, out loadResult);
        }

        public static bool FullReplaceLoad(WorldGraph graph, SceneSeedAsset asset, IDesignConfigRegistry registry, out LoadResult loadResult)
        {
            if (graph == null)
            {
                loadResult = new LoadResult { Success = false, Report = new ValidationReport() };
                loadResult.Report.AddError("L-00", "Target graph is null.");
                return false;
            }

            var report = SceneSeedValidator.Validate(asset, registry);
            if (!report.is_valid)
            {
                loadResult = new LoadResult { Success = false, NodesWritten = 0, EdgesWritten = 0, Report = report };
                return false;
            }

            return LoadInternal(graph, asset, registry, report, out loadResult);
        }

        public static bool Load(WorldGraph graph, string json, out LoadResult loadResult)
        {
            return FullReplaceLoad(graph, json, out loadResult);
        }

        public static bool Load(WorldGraph graph, SceneSeedAsset asset, out LoadResult loadResult)
        {
            return FullReplaceLoad(graph, asset, out loadResult);
        }

        private static bool LoadInternal(WorldGraph graph, SceneSeedAsset asset, IDesignConfigRegistry registry, ValidationReport report, out LoadResult loadResult)
        {
            loadResult = new LoadResult
            {
                Success = false,
                NodesWritten = 0,
                EdgesWritten = 0,
                Report = report
            };

            // 1. Expand nodes to get combined overrides/template properties (without mutating original asset)
            // Perform expansion using registry.Templates.Merge
            var expandedNodes = new Dictionary<string, ExpandedNode>(StringComparer.OrdinalIgnoreCase);
            if (asset.nodes != null)
            {
                foreach (var node in asset.nodes)
                {
                    if (string.IsNullOrEmpty(node.node_id)) continue;
                    var enode = registry.Templates.Merge(node.template_id, node);
                    expandedNodes[enode.node_id] = enode;
                }
            }

            // V-18: Assert no node of type "Structure" remains in the expanded node list
            // (Since TemplateRegistry.Merge converts "Structure" to "Object", this should be zero, but we double-check)
            foreach (var enode in expandedNodes.Values)
            {
                if (string.Equals(enode.node_type, "Structure", StringComparison.OrdinalIgnoreCase))
                {
                    report.AddError("V-18", $"Expanded node '{enode.node_id}' still has forbidden runtime type 'Structure'.");
                    return false;
                }
            }

            // Eng-Clean CR-022-B：写入前回滚快照；中途异常恢复旧图
            var priorNodes = new System.Collections.Generic.List<GraphNode>();
            foreach (var n in graph.GetAllNodes())
            {
                priorNodes.Add(n.Clone());
            }
            var priorEdges = new System.Collections.Generic.List<GraphEdge>();
            foreach (var n in priorNodes)
            {
                foreach (var e in graph.GetOutEdges(n.Id))
                {
                    priorEdges.Add(e.Clone());
                }
            }
            var priorTime = graph.GetCurrentTime();

            try
            {
            // 2. Clear target graph (only after validation and expansion succeeds!)
            graph.Clear();

            // Setup default time
            graph.SetCurrentTime(new GameTime(1, 0, 0));

            // Step 1: AddNode
            foreach (var enode in expandedNodes.Values)
            {
                string targetType = enode.node_type;
                graph.ApplyChange(new WorldChange
                {
                    Type = ChangeType.AddNode,
                    NodeId = enode.node_id,
                    StringValue = targetType
                });
                loadResult.NodesWritten++;
            }

            // Step 2: ModifyPosition
            foreach (var enode in expandedNodes.Values)
            {
                graph.ApplyChange(new WorldChange
                {
                    Type = ChangeType.ModifyPosition,
                    NodeId = enode.node_id,
                    PositionValue = enode.position
                });
            }

            // Step 3: AddTag
            foreach (var enode in expandedNodes.Values)
            {
                foreach (var tag in enode.tags)
                {
                    graph.ApplyChange(new WorldChange
                    {
                        Type = ChangeType.AddTag,
                        NodeId = enode.node_id,
                        Key = tag
                    });
                }
            }

            // Step 4: ModifyNumericProp
            foreach (var enode in expandedNodes.Values)
            {
                foreach (var kvp in enode.numeric_props)
                {
                    graph.ApplyChange(new WorldChange
                    {
                        Type = ChangeType.ModifyNumericProp,
                        NodeId = enode.node_id,
                        Key = kvp.Key,
                        FloatValue = kvp.Value
                    });
                }
            }

            // Step 5: ModifyStringProp
            foreach (var enode in expandedNodes.Values)
            {
                foreach (var kvp in enode.string_props)
                {
                    graph.ApplyChange(new WorldChange
                    {
                        Type = ChangeType.ModifyStringProp,
                        NodeId = enode.node_id,
                        Key = kvp.Key,
                        StringValue = kvp.Value
                    });
                }

                // If prefab_id exists, resolve and write as string prop prefab_path
                if (!string.IsNullOrEmpty(enode.prefab_id))
                {
                    if (PrefabRegistry.TryResolve(enode.prefab_id, out var prefabPath))
                    {
                        graph.ApplyChange(new WorldChange
                        {
                            Type = ChangeType.ModifyStringProp,
                            NodeId = enode.node_id,
                            Key = "prefab_path",
                            StringValue = prefabPath
                        });
                    }
                }
            }

            // Step 6: AddEdge
            if (asset.edges != null)
            {
                foreach (var edge in asset.edges)
                {
                    float strength = edge.weight > 0f ? edge.weight : 1.0f; // Default edge strength
                    graph.ApplyChange(new WorldChange
                    {
                        Type = ChangeType.AddEdge,
                        NodeId = edge.from,
                        TargetId = edge.to,
                        Relation = edge.relation,
                        Category = edge.category ?? "relation",
                        FloatValue = strength
                    });
                    loadResult.EdgesWritten++;
                }
            }

            loadResult.Success = true;
            return true;
            }
            catch (System.Exception ex)
            {
                RestoreGraphSnapshot(graph, priorNodes, priorEdges, priorTime);
                report.AddError("CR-022-B", $"Seed write failed mid-load; restored prior graph. {ex.Message}");
                loadResult.Success = false;
                return false;
            }
        }

        private static void RestoreGraphSnapshot(
            WorldGraph graph,
            System.Collections.Generic.List<GraphNode> priorNodes,
            System.Collections.Generic.List<GraphEdge> priorEdges,
            GameTime priorTime)
        {
            graph.Clear();
            graph.SetCurrentTime(priorTime);
            foreach (var node in priorNodes)
            {
                graph.ApplyChange(new WorldChange
                {
                    Type = ChangeType.AddNode,
                    NodeId = node.Id,
                    StringValue = node.NodeType,
                    PositionValue = node.Position
                });
                foreach (var tag in node.Tags)
                {
                    graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = node.Id, Key = tag });
                }
                foreach (var kvp in node.NumericProps)
                {
                    graph.ApplyChange(new WorldChange
                    {
                        Type = ChangeType.ModifyNumericProp,
                        NodeId = node.Id,
                        Key = kvp.Key,
                        FloatValue = kvp.Value
                    });
                }
                foreach (var kvp in node.StringProps)
                {
                    graph.ApplyChange(new WorldChange
                    {
                        Type = ChangeType.ModifyStringProp,
                        NodeId = node.Id,
                        Key = kvp.Key,
                        StringValue = kvp.Value
                    });
                }
            }
            foreach (var edge in priorEdges)
            {
                graph.ApplyChange(new WorldChange
                {
                    Type = ChangeType.AddEdge,
                    NodeId = edge.FromId,
                    TargetId = edge.ToId,
                    Relation = edge.Relation,
                    Category = edge.Category,
                    FloatValue = edge.Strength
                });
            }
        }
    }
}
