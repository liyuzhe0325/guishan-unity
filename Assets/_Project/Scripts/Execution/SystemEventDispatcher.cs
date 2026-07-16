using System;
using UnityEngine;
using Guishan.Box;
using Guishan.Shared;

namespace Guishan.Execution
{
    public static class SystemEventDispatcher
    {
        public static event Action<GameEvent> OnSystemEventDispatched;

        // C-23: 路径 C 系统事件必须通过 SystemEventDispatcher.ApplySystemChange
        // C-24: 路径 C 写入必须带 source，并可被日志或事件追踪
        public static void ApplySystemChange(string source, WorldChange change, WorldGraph graph)
        {
            if (string.IsNullOrWhiteSpace(source))
            {
                Debug.LogWarning("[SystemEventDispatcher] Rejecting system change because source is null, empty, or whitespace!");
                return;
            }
            if (change == null || graph == null) return;

            // 1. 物理层真实写入箱层图数据库
            graph.ApplyChange(change);

            // 2. 审计日志输出，便于飞轮或调试器追踪 (C-25: 保留区分系统外力与 NPC 动作写入的数据入口)
            string logMsg = $"[SystemEvent][Source:{source}] ChangeType: {change.Type}, NodeId: {change.NodeId}, " +
                             $"Key: {change.Key}, FloatValue: {change.FloatValue}, StringValue: {change.StringValue}";
            Debug.Log(logMsg);

            // 3. 构建 GameEvent (满足 DTO 不变性兼容实现)
            try
            {
                var sysEvent = new GameEvent("SystemChange", change.NodeId ?? "", change.TargetId ?? "")
                {
                    Value = change.FloatValue
                };

                sysEvent.SetParam("source", source);
                sysEvent.SetParam("change_type", change.Type.ToString());
                if (!string.IsNullOrEmpty(change.Key))
                {
                    sysEvent.SetParam("key", change.Key);
                }
                if (!string.IsNullOrEmpty(change.StringValue))
                {
                    sysEvent.SetParam("string_value", change.StringValue);
                }

                // 4. 事件总线分发
                OnSystemEventDispatched?.Invoke(sysEvent);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SystemEventDispatcher] Failed to dispatch GameEvent: {ex}");
            }
        }
    }
}
