using System;
using System.Collections.Generic;
using UnityEngine;
using Guishan.Box;

namespace Guishan.Execution.StateSync
{
    public class NPCStateCache
    {
        public string NpcId { get; set; }
        public Vector2 Position { get; set; }
        public string CurrentAction { get; set; }
        public float Stamina { get; set; } = 100f;
        public float Corruption { get; set; } = 0f;
        public bool IsDirty { get; set; }
    }

    public class PositionSyncState
    {
        public Vector3 LastPosition { get; set; }
        public float LastSyncTime { get; set; }
    }

    public class StateProjector
    {
        // Static singleton instance for easy reference
        public static StateProjector Instance { get; } = new StateProjector();

        public static bool DisableThrottling { get; set; } = false;

        private readonly Dictionary<string, NPCStateCache> stateCache = new Dictionary<string, NPCStateCache>();
        private readonly Dictionary<string, PositionSyncState> _syncStates = new Dictionary<string, PositionSyncState>();

        // Throttling Constants (C-18: StateProjector 必须同时满足时间阈值 and 距离阈值才回写)
        private const float TimeThreshold = 0.2f;      // 0.2秒
        private const float DistanceThreshold = 0.5f;  // 0.5米

        public void Clear()
        {
            stateCache.Clear();
            _syncStates.Clear();
        }

        public NPCStateCache GetState(string npcId)
        {
            if (stateCache.TryGetValue(npcId, out var state))
            {
                return state;
            }
            return null;
        }

        // Eng-Clean CR-020：无活跃 TransactionBuffer 时禁止直写 ApplyChange
        private void WritePosition(string npcId, Vector3 position, WorldGraph graph, string source)
        {
            var buffer = ActionScheduler.Instance.GetTransactionBuffer(npcId);
            if (buffer == null)
            {
                Debug.LogWarning($"[StateProjector] Skip position write for '{npcId}' source '{source}': no active TransactionBuffer (CR-020).");
                return;
            }

            buffer.AddProcessChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = npcId, Key = "x", FloatValue = position.x });
            buffer.AddProcessChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = npcId, Key = "y", FloatValue = position.y });
            buffer.AddProcessChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = npcId, Key = "z", FloatValue = position.z });
            buffer.AddProcessChange(new WorldChange { Type = ChangeType.ModifyPosition, NodeId = npcId, PositionValue = position });
        }

        // C-19: 必须提供 ForceSnap
        // 验收新增：ForceSnap(actorId, Vector3 position) 必须立即写入 x/y/z。
        public void ForceSnap(string actorId, Vector3 position, WorldGraph graph)
        {
            if (string.IsNullOrEmpty(actorId) || graph == null) return;

            // 立即写入图数据库 x/y/z 字段 (C-17: StateProjector 只写入 x / y / z 字段，不写入任何逻辑状态字段)
            WritePosition(actorId, position, graph, "force_snap");

            // 更新缓存
            if (!stateCache.TryGetValue(actorId, out var cache))
            {
                cache = new NPCStateCache { NpcId = actorId };
                stateCache[actorId] = cache;
            }
            cache.Position = new Vector2(position.x, position.y);
            cache.IsDirty = false;

            // 更新节流状态
            if (!_syncStates.TryGetValue(actorId, out var syncState))
            {
                syncState = new PositionSyncState();
                _syncStates[actorId] = syncState;
            }
            syncState.LastPosition = position;
            syncState.LastSyncTime = Time.time;

            Debug.Log($"[StateProjector] ForceSnap triggered for {actorId} at position {position}.");
        }

        public void ApplyEventToCache(WorldGraph graph, NPCBehaviorEvent ev)
        {
            if (graph == null) return;

            if (!stateCache.TryGetValue(ev.NpcId, out var state))
            {
                state = new NPCStateCache { NpcId = ev.NpcId };
                GraphNode node = graph.GetNode(ev.NpcId);
                if (node != null)
                {
                    state.Position = new Vector2(node.GetNumericProp("x", 0f), node.GetNumericProp("y", 0f));
                    state.Stamina = node.GetNumericProp("stamina", 100f);
                    state.Corruption = node.GetNumericProp("corruption", 0f);
                }
                stateCache[ev.NpcId] = state;
            }

            switch (ev.Type)
            {
                case NPCEventType.Move:
                    state.Position = new Vector2(ev.EndPos.x, ev.EndPos.y);

                    Vector3 currentPos = ev.EndPos; // Point 3: 保留 z

                    if (!_syncStates.TryGetValue(ev.NpcId, out var syncState))
                    {
                        syncState = new PositionSyncState
                        {
                            LastPosition = ev.StartPos,
                            LastSyncTime = Time.time - TimeThreshold // 首次移动确保可以触发写入
                        };
                        _syncStates[ev.NpcId] = syncState;
                    }

                    // C-18: 同时满足时间阈值和距离阈值才回写
                    float timeElapsed = Time.time - syncState.LastSyncTime;
                    float distMoved = Vector3.Distance(syncState.LastPosition, currentPos);

                    if (DisableThrottling || (timeElapsed >= TimeThreshold && distMoved >= DistanceThreshold))
                    {
                        // 移动回写时 x/y/z 与 Unity Transform.position 对齐 (C-17: 只写 x/y/z，不写逻辑字段)
                        WritePosition(ev.NpcId, currentPos, graph, "state_projector_move");

                        syncState.LastPosition = currentPos;
                        syncState.LastSyncTime = Time.time;
                    }
                    break;

                case NPCEventType.ActionStart:
                    state.CurrentAction = ev.ActionId;
                    break;

                case NPCEventType.ActionEnd:
                    state.CurrentAction = "";
                    break;

                case NPCEventType.Correction:
                    // 偏差校正归位，强制覆盖
                    ForceSnap(ev.NpcId, ev.EndPos, graph);
                    break;

                case NPCEventType.VitalChange:
                    if (ev.VitalType == "stamina")
                    {
                        state.Stamina = ev.NewValue;
                    }
                    else if (ev.VitalType == "corruption")
                    {
                        state.Corruption = ev.NewValue;
                    }
                    break;
            }
        }

        public void UpdateBatchSync(WorldGraph graph, float currentSeconds)
        {
            // 空实现或只保留，以确保与 EpochResetter / Test 编译兼容
            // 所有坐标同步已经在 ApplyEventToCache 中完成了符合时间+距离阀值的精确即时回写，因此此处不需要做任何额外逻辑字段的回写
        }
    }
}
