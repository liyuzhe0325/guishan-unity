using System.Collections.Generic;
using Guishan.Box;
using Guishan.Brain.Trace.Core;

namespace Guishan.Brain.Trace.Manager
{
    /// <summary>
    /// 同位素追踪核心管理器 (管理活跃意图标记、GOAP分裂级联与主客观认知分裂)
    /// </summary>
    public class TraceManager
    {
        private static TraceManager instance;
        public static TraceManager Instance => instance ?? (instance = new TraceManager());

        private readonly Dictionary<string, List<IsotopeMarker>> activeMarkers = new Dictionary<string, List<IsotopeMarker>>();
        private ulong nextMarkerId = 1000UL;
        private readonly object lockObj = new object();

        private TraceManager() {}

        public void Clear()
        {
            lock (lockObj)
            {
                activeMarkers.Clear();
                nextMarkerId = 1000UL;
            }
        }

        public List<IsotopeMarker> GetActiveMarkers(string npcId)
        {
            lock (lockObj)
            {
                if (activeMarkers.TryGetValue(npcId, out var list))
                {
                    // 返回一个全新值拷贝列表，防止引用修改影响快照数据
                    return new List<IsotopeMarker>(list);
                }
                return new List<IsotopeMarker>();
            }
        }

        /// <summary>
        /// 1. 诞生：在决策层生成高维动机时播种首个主标记
        /// </summary>
        public IsotopeMarker RegisterNewMotive(string npcId, string goalId, string explanation, float time)
        {
            lock (lockObj)
            {
                ulong markerId = nextMarkerId++;
                var marker = new IsotopeMarker(markerId, 0UL, 0, time, "goal", explanation);

                if (!activeMarkers.ContainsKey(npcId))
                {
                    activeMarkers[npcId] = new List<IsotopeMarker>();
                }
                activeMarkers[npcId].Add(marker);

                UnityEngine.Debug.Log($"[TraceManager] 播种首个意图同位素标记: M-{markerId} (Goal: {goalId}) 对 NPC {npcId}");
                return marker;
            }
        }

        /// <summary>
        /// 2. 分裂：在规划层被 GOAP 分层拆解为各个原子子步骤时分裂出分支标记
        /// </summary>
        public IsotopeMarker RegisterBranch(string npcId, ulong parentId, int branchIndex, string actionId, float time)
        {
            lock (lockObj)
            {
                ulong markerId = nextMarkerId++;
                var marker = new IsotopeMarker(markerId, parentId, branchIndex, time, "action", $"拆解动作步骤: {actionId}");

                if (!activeMarkers.ContainsKey(npcId))
                {
                    activeMarkers[npcId] = new List<IsotopeMarker>();
                }
                activeMarkers[npcId].Add(marker);

                UnityEngine.Debug.Log($"[TraceManager] 同位素标记分裂: M-{parentId} 级联生成分支子标记 M-{markerId} (Index:{branchIndex}, Action:{actionId})");
                return marker;
            }
        }

        /// <summary>
        /// 3. 变异：反馈层发生认知扭曲时，注入正反客观物理事实与主观心智变异对比数据
        /// </summary>
        public void MarkContamination(string npcId, ulong markerId, string objective, string subjective)
        {
            lock (lockObj)
            {
                if (activeMarkers.TryGetValue(npcId, out var list))
                {
                    for (int i = 0; i < list.Count; i++)
                    {
                        var m = list[i];
                        if (m.MarkerId == markerId)
                        {
                            m.IsContaminated = true;
                            m.ObjectiveDetail = objective;
                            m.SubjectiveDetail = subjective;
                            list[i] = m; // 结构体覆盖

                            UnityEngine.Debug.LogWarning($"[TraceManager] 意图同位素标记 M-{markerId} 遭遇心魔认知污染！正反分裂：物理客观【{objective}】 vs 心智主观【{subjective}】");
                            break;
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 4. 沉淀：动作或目标彻底完成后，合并并沉淀为图数据库事件节点
        /// </summary>
        public void CompleteMarker(string npcId, ulong markerId, WorldGraph graph)
        {
            lock (lockObj)
            {
                if (activeMarkers.TryGetValue(npcId, out var list))
                {
                    int index = list.FindIndex(m => m.MarkerId == markerId);
                    if (index >= 0)
                    {
                        var marker = list[index];
                        list.RemoveAt(index);

                        // 🌟 沉淀为图节点：在 WorldGraph 中加入该历史事件，使得记忆层能检索，完成闭环！
                        string eventId = $"evt_marker_{marker.MarkerId}";
                        graph.ApplyChange(new WorldChange
                        {
                            Type = ChangeType.AddNode,
                            NodeId = eventId,
                            NodeType = "Event",
                            Category = "isotope_history"
                        });
                        graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = eventId, Key = "owner_npc_id", StringValue = npcId });
                        graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = eventId, Key = "timestamp", FloatValue = marker.OriginTime });
                        graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = eventId, Key = "description", StringValue = marker.SourceExplanation });
                        graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = eventId, Key = "is_contaminated", FloatValue = marker.IsContaminated ? 1f : 0f });

                        if (marker.IsContaminated)
                        {
                            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = eventId, Key = "objective_detail", StringValue = marker.ObjectiveDetail });
                            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = eventId, Key = "subjective_detail", StringValue = marker.SubjectiveDetail });
                        }

                        UnityEngine.Debug.Log($"[TraceManager] 标记 M-{markerId} 彻底执行完毕，顺利沉淀归档入图数据库，事件ID: {eventId}");
                    }
                }
            }
        }
    }
}
