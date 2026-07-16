using UnityEngine;
using Guishan.Box;

namespace Guishan.Execution.StateSync
{
    // =============================================================================
    // 模块定位：脑 / 规则⑥ 轮回（执行过程机侧重置语义 · ≠ 七日世界轮回全文）
    // 职责：HandleEpochReset：清空 EventBuffer/Correction 历史，从 spawn_location 拉起点坐标归位。
    // 关联：StateProjector + TransactionBuffer 邻居；记忆蒸馏见 MemoryResidueConverter（⑥ 另一入口）。
    // 扩展：新轮回重置语义须区分「过程机队列清空」与「全图 Epoch 权威」；勿混谈两套重置词。
    // 红线：禁止用 Clear 全图代替正式存档/轮回玩法；写位仍经 StateProjector/批准写箱路径。
    // 文档：brain-rule-entry-directory §1 ⑥ · MemoryResidueConverter 模块头
    // =============================================================================
    public class EpochResetter
    {
        private readonly EventBuffer eventBuffer;
        private readonly CorrectionHandler correctionHandler;
        private readonly StateProjector stateProjector;

        public EpochResetter(EventBuffer buffer, CorrectionHandler correction, StateProjector projector)
        {
            this.eventBuffer = buffer;
            this.correctionHandler = correction;
            this.stateProjector = projector;
        }

        /// <summary>
        /// 触发轮回重置，NPC 瞬间归位并清空历史事件
        /// </summary>
        public Vector2 HandleEpochReset(WorldGraph graph, string npcId, int newEpochNumber)
        {
            Debug.Log($"[EpochResetter] 轮回重置启动！NPC {npcId} 强制清空状态缓存与队列。");

            // 1. 清空队列与偏差校正历史
            if (eventBuffer != null) eventBuffer.Clear();
            if (correctionHandler != null) correctionHandler.ClearHistory();

            // 2. 从图数据库中寻找该 NPC 的“轮回起点”坐标
            // 规范定义：寻找该 NPC 的 spawn_location 连边地块
            Vector2 spawnPoint = Vector2.zero;
            if (graph != null)
            {
                var spawnEdges = graph.GetOutEdges(npcId, "spawn_location");
                if (spawnEdges.Count > 0)
                {
                    GraphNode spawnLoc = graph.GetNode(spawnEdges[0].TargetId);
                    if (spawnLoc != null)
                    {
                        float sx = spawnLoc.GetNumericProp("x", 0f);
                        float sy = spawnLoc.GetNumericProp("y", 0f);
                        spawnPoint = new Vector2(sx, sy);
                    }
                }
            }

            // 3. 强制在图数据库中同步重设 NPC 物理坐标 (唯一允许反向硬覆盖 Transform 的时机)
            if (graph != null)
            {
                graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = npcId, Key = "x", FloatValue = spawnPoint.x });
                graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = npcId, Key = "y", FloatValue = spawnPoint.y });

                // 重设体力与污染度
                graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = npcId, Key = "stamina", FloatValue = 100f });
                graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = npcId, Key = "corruption", FloatValue = 0f });
            }

            // 4. 追加一条 SystemResetEvent 进事件流
            if (eventBuffer != null)
            {
                NPCBehaviorEvent resetEvent = new NPCBehaviorEvent
                {
                    EventId = $"evt_sys_reset_{npcId}_{UnityEngine.Random.Range(100, 999)}",
                    NpcId = npcId,
                    Timestamp = 0f,
                    Epoch = newEpochNumber,
                    Type = NPCEventType.Correction,
                    CorrectionReason = "teleport",
                    StartPos = Vector3.zero,
                    EndPos = new Vector3(spawnPoint.x, spawnPoint.y, 0f)
                };
                eventBuffer.TryEnqueue(resetEvent);
            }

            return spawnPoint;
        }
    }
}
