using System;
using System.Collections.Generic;
using UnityEngine;
using Guishan.Box;

namespace Guishan.Execution
{
    public class TransactionBuffer
    {
        private readonly string _actorId;
        private readonly WorldGraph _graph;
        private readonly List<WorldChange> _pendingResultChanges = new List<WorldChange>();

        public IReadOnlyList<WorldChange> PendingResultChanges => _pendingResultChanges;

        public TransactionBuffer(string actorId, WorldGraph graph)
        {
            _actorId = actorId;
            _graph = graph;
        }

        private void ApplyChangeAndRecord(WorldChange change)
        {
            if (change == null) return;
            bool applied = _graph.TryApplyChange(change);
            // Point 4: TransactionBuffer 每次 ApplyChange 后必须累加对应 ExecutionTrace.RecordWorldChange()
            if (applied && ActionScheduler.Instance.ActiveProcesses.TryGetValue(_actorId, out var process))
            {
                process.Trace.RecordWorldChange();
            }
        }

        public void AddProcessChange(WorldChange change)
        {
            if (change == null) return;
            // C-01: 执行层动作写入走 ActionScheduler / TransactionBuffer
            ApplyChangeAndRecord(change);
        }

        public void AddResultChange(WorldChange change)
        {
            if (change == null) return;
            _pendingResultChanges.Add(change);
        }

        public void FinalizeProcess(bool success)
        {
            if (success)
            {
                // C-09: 结果性 WorldChange 只能由 ActionScheduler 在 FinalizeProcess(success=true) 时统一提交
                foreach (var change in _pendingResultChanges)
                {
                    ApplyChangeAndRecord(change);
                }
            }
            // C-11: OnComplete(false) 必须丢弃结果性写入
            _pendingResultChanges.Clear();
        }

        public void CleanupReservation(string targetId, string key)
        {
            if (string.IsNullOrEmpty(targetId) || string.IsNullOrEmpty(key)) return;

            var node = _graph.GetNode(targetId);
            if (node == null) return;

            // C-12: 释放 reserved_by / occupied_by 时必须确认当前持有者匹配 actor_id
            if (node.HasStringProp(key) && node.GetStringProp(key) == _actorId)
            {
                var change = new WorldChange
                {
                    Type = ChangeType.ModifyStringProp,
                    NodeId = targetId,
                    Key = key,
                    StringValue = "" // 清空预约锁
                };
                // 清理性写入，直接 ApplyChange 且累加计数
                ApplyChangeAndRecord(change);
            }
            else
            {
                Debug.LogWarning($"[ReservationMismatch] Attempted to release '{key}' on node '{targetId}', but current reservation does not match actor '{_actorId}'.");
            }
        }
    }
}
