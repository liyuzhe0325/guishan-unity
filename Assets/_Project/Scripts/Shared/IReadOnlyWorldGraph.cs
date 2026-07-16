using System.Collections.Generic;
using Guishan.Box;

namespace Guishan.Shared
{
    public interface IReadOnlyWorldGraph
    {
        // 核心时间查询
        GameTime GetCurrentTime();

        // 节点检索
        GraphNode GetNode(string id);
        bool NodeExists(string id);

        // O(1) 关系检索
        List<GraphEdge> GetOutEdges(string nodeId, string relationFilter = null);
        List<GraphEdge> GetInEdges(string nodeId, string relationFilter = null);

        // 条件快速检索
        List<GraphNode> QueryNodesByTag(string tag);
        bool HasEdge(string fromId, string toId, string relation);
        float GetEdgeStrength(string fromId, string toId, string relation);
    }
}
