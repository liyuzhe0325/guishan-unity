using System.Collections.Generic;
using Guishan.Box;
using Guishan.Brain.Decision.Core;

namespace Guishan.Brain.Decision.Memory
{
    /// <summary>
    /// ② 记忆检索器 (无状态逻辑服务)
    /// 根据当前主导情境选择不同匹配检索策略并动态排序，装载合并相关回忆
    /// </summary>
    public static class MemoryRetriever
    {
        public static void RetrieveRelatedMemories(
            DecisionContext context,
            int primarySituation,
            List<GraphNode> outList)
        {
            outList.Clear();

            var graph = WorldGraphLocator.Active;
            if (graph == null) return;

            // 获取该 NPC 节点关联的所有记忆边关联节点
            var allMems = graph.QueryNodesByTag("memory");
            List<GraphNode> tempFiltered = new List<GraphNode>();

            foreach (var mem in allMems)
            {
                // 确保记忆归属该 NPC
                if (mem.GetStringProp("owner_npc_id", "none") == context.NpcId)
                {
                    tempFiltered.Add(mem);
                }
            }

            // 依据当前主导情境，应用不同的提权策略进行重排序
            if (primarySituation == SituationIndices.Threat)
            {
                // 🌟 威胁情境：强度优先 (Intensity Max First)
                tempFiltered.Sort((a, b) =>
                {
                    float intensityA = a.GetNumericProp("intensity");
                    float intensityB = b.GetNumericProp("intensity");
                    return intensityB.CompareTo(intensityA);
                });
            }
            else if (primarySituation == SituationIndices.Environment)
            {
                // 🌟 环境情境：地点匹配优先
                tempFiltered.Sort((a, b) =>
                {
                    string locA = a.GetStringProp("location_id", "none");
                    string locB = b.GetStringProp("location_id", "none");
                    bool matchA = (locA == context.LocationId);
                    bool matchB = (locB == context.LocationId);
                    return matchB.CompareTo(matchA);
                });
            }
            else if (primarySituation == SituationIndices.Social)
            {
                // 🌟 社交情境：新近度优先 (Newest First)
                tempFiltered.Sort((a, b) =>
                {
                    float timeA = a.GetNumericProp("timestamp");
                    float timeB = b.GetNumericProp("timestamp");
                    return timeB.CompareTo(timeA);
                });
            }

            // 装填前 N 个强记忆输出
            int maxCount = System.Math.Min(tempFiltered.Count, 5);
            for (int i = 0; i < maxCount; i++)
            {
                outList.Add(tempFiltered[i]);
            }
        }
    }
}
