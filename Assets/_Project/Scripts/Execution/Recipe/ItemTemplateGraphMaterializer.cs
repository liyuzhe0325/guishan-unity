using System;
using System.Collections.Generic;
using UnityEngine;
using Guishan.Box;
using Guishan.Brain.HybridEngine;

namespace Guishan.Execution.Recipe
{
    /// <summary>
    /// C3/C8：把 ItemTemplate（+ DesignConfig formal 合流）写成 WorldGraph 节点（进箱证伪）。
    /// 禁止以 CreateEntity + ActiveEntities.Add 冒充本 API 完成。
    /// </summary>
    public static class ItemTemplateGraphMaterializer
    {
        public static bool TryMaterializeItemTemplateToGraph(
            string templateId,
            string nodeId,
            WorldGraph graph,
            Vector3? position,
            out string failReason)
        {
            failReason = "";

            TemplateAuthorityMap.EnsureInitialized();

            if (graph == null)
            {
                failReason = "graph_missing";
                return false;
            }

            if (string.IsNullOrEmpty(templateId))
            {
                failReason = "template_id_missing";
                return false;
            }

            if (string.IsNullOrEmpty(nodeId))
            {
                failReason = "node_id_missing";
                return false;
            }

            if (!TemplateAuthorityMap.CanMaterialize(templateId))
            {
                failReason = "not_in_materialize_whitelist";
                return false;
            }

            if (!TemplateDesignMergeResolver.TryBuildMergedSpec(templateId, out MergedMaterializeSpec spec, out failReason))
                return false;

            if (graph.GetNode(nodeId) != null)
            {
                failReason = "node_already_exists";
                return false;
            }

            graph.ApplyChange(new WorldChange
            {
                Type = ChangeType.AddNode,
                NodeId = nodeId,
                StringValue = "Object",
                Category = "object"
            });

            graph.ApplyChange(new WorldChange
            {
                Type = ChangeType.ModifyStringProp,
                NodeId = nodeId,
                Key = "template_id",
                StringValue = templateId
            });

            foreach (string tag in spec.Tags)
            {
                graph.ApplyChange(new WorldChange
                {
                    Type = ChangeType.AddTag,
                    NodeId = nodeId,
                    Key = tag
                });
            }

            foreach (KeyValuePair<string, float> kvp in spec.NumericProps)
            {
                graph.ApplyChange(new WorldChange
                {
                    Type = ChangeType.ModifyNumericProp,
                    NodeId = nodeId,
                    Key = kvp.Key,
                    FloatValue = kvp.Value
                });
            }

            foreach (KeyValuePair<string, string> kvp in spec.StringProps)
            {
                graph.ApplyChange(new WorldChange
                {
                    Type = ChangeType.ModifyStringProp,
                    NodeId = nodeId,
                    Key = kvp.Key,
                    StringValue = kvp.Value
                });
            }

            if (position.HasValue)
            {
                Vector3 pos = position.Value;
                graph.ApplyChange(new WorldChange
                {
                    Type = ChangeType.ModifyPosition,
                    NodeId = nodeId,
                    PositionValue = pos
                });
                graph.ApplyChange(new WorldChange
                {
                    Type = ChangeType.ModifyNumericProp,
                    NodeId = nodeId,
                    Key = "x",
                    FloatValue = pos.x
                });
                graph.ApplyChange(new WorldChange
                {
                    Type = ChangeType.ModifyNumericProp,
                    NodeId = nodeId,
                    Key = "y",
                    FloatValue = pos.y
                });
                graph.ApplyChange(new WorldChange
                {
                    Type = ChangeType.ModifyNumericProp,
                    NodeId = nodeId,
                    Key = "z",
                    FloatValue = pos.z
                });
            }

            Debug.Log(
                $"[template.authority] materialize SUCCESS template_id={templateId} node_id={nodeId} authority={TemplateAuthorityMap.Resolve(templateId)} formal={spec.UsesFormalDesign}");
            return true;
        }
    }
}
