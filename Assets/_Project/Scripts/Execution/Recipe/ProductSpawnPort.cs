using System;
using UnityEngine;
using Guishan.Box;

namespace Guishan.Execution.Recipe
{
    /// <summary>
    /// C9：产品出生/掉落进箱正门。Spawner.ActiveEntities 不是产品 SSOT。
    /// </summary>
    public static class ProductSpawnPort
    {
        public static bool TrySpawnToGraph(
            string templateId,
            string nodeId,
            Vector3? position,
            WorldGraph graph,
            out string failReason)
        {
            failReason = "";
            Debug.Log($"[spawn.graph] START template_id={templateId} node_id={nodeId}");

            if (graph == null)
            {
                failReason = "graph_missing";
                LogFail(templateId, nodeId, failReason);
                return false;
            }

            if (string.IsNullOrEmpty(templateId))
            {
                failReason = "template_id_missing";
                LogFail(templateId, nodeId, failReason);
                return false;
            }

            if (string.IsNullOrEmpty(nodeId))
            {
                failReason = "node_id_missing";
                LogFail(templateId, nodeId, failReason);
                return false;
            }

            TemplateAuthorityMap.EnsureInitialized();
            if (!TemplateAuthorityMap.CanMaterialize(templateId))
            {
                failReason = "not_in_materialize_whitelist";
                LogFail(templateId, nodeId, failReason);
                return false;
            }

            if (!ItemTemplateGraphMaterializer.TryMaterializeItemTemplateToGraph(
                    templateId, nodeId, graph, position, out failReason))
            {
                LogFail(templateId, nodeId, failReason);
                return false;
            }

            Debug.Log($"[spawn.graph] SUCCESS template_id={templateId} node_id={nodeId} authority={TemplateAuthorityMap.Resolve(templateId)}");
            return true;
        }

        public static bool TrySpawnToActiveGraph(
            string templateId,
            string nodeId,
            Vector3? position,
            out string failReason)
        {
            if (!WorldGraphLocator.HasActive)
            {
                failReason = "graph_not_bound";
                LogFail(templateId, nodeId, failReason);
                return false;
            }

            return TrySpawnToGraph(templateId, nodeId, position, WorldGraphLocator.Active, out failReason);
        }

        public static string AllocateNodeId(string templateId)
        {
            string safe = string.IsNullOrEmpty(templateId) ? "item" : templateId;
            return $"spawn_{safe}_{Guid.NewGuid():N}";
        }

        private static void LogFail(string templateId, string nodeId, string failReason)
        {
            Debug.LogWarning($"[spawn.graph] FAIL template_id={templateId} node_id={nodeId} reason={failReason}");
        }
    }
}
