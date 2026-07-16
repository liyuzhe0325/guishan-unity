using System;
using System.Collections.Generic;
using UnityEngine;

namespace Guishan.Execution
{
    public class HealthMonitor
    {
        private static HealthMonitor _instance;
        public static HealthMonitor Instance => _instance ?? (_instance = new HealthMonitor());

        private class ProcessMonitorState
        {
            public int TimeoutCount;
            public float LastTimeoutTime;
        }

        private readonly Dictionary<string, ProcessMonitorState> _states = new Dictionary<string, ProcessMonitorState>();

        private HealthMonitor() {}

        public void Tick()
        {
            var activeProcesses = ActionScheduler.Instance.ActiveProcesses;

            // 拷贝活跃进程的 key 列表，以便于安全迭代和清理监控状态
            var activeIds = new List<string>(activeProcesses.Keys);

            // 清理已经不在运行状态的监控记录
            var monitoredIds = new List<string>(_states.Keys);
            foreach (var id in monitoredIds)
            {
                if (!activeProcesses.ContainsKey(id))
                {
                    _states.Remove(id);
                }
            }

            foreach (var actorId in activeIds)
            {
                var process = activeProcesses[actorId];

                // C-26: HealthMonitor 跳过 IsTimeSensitive=false 的动作
                if (!process.IsTimeSensitive) continue;

                if (!_states.TryGetValue(process.TraceId, out var state))
                {
                    state = new ProcessMonitorState
                    {
                        TimeoutCount = 0,
                        LastTimeoutTime = 0f
                    };
                    _states[process.TraceId] = state;
                }

                // Point 5: HealthMonitor 改用 process 累计运行时长/TotalTickCount
                float elapsedRealTime = process.AccumulatedTime;
                int elapsedFrames = process.TotalTickCount;

                // 检查超时阈值 (10秒 或 600帧)
                if (elapsedRealTime > 10.0f || elapsedFrames > 600)
                {
                    // 检测在 process 的 5 秒累计时长内连续触发 3 次的情况
                    if (state.LastTimeoutTime > 0f && (elapsedRealTime - state.LastTimeoutTime <= 5.0f))
                    {
                        state.TimeoutCount++;
                    }
                    else
                    {
                        state.TimeoutCount = 1;
                    }

                    state.LastTimeoutTime = elapsedRealTime;

                    if (state.TimeoutCount >= 3)
                    {
                        // Zombie process 标记，强制移除
                        Debug.LogError($"[ExecutionTimeout] Zombie process detected! Actor: {process.ActorId}, Action: {process.ActionId}, Trace: {process.TraceId}. Force finalizing and clearing.");
                        ActionScheduler.Instance.FinalizeProcess(process, false, "zombie_force_removed");
                    }
                    else
                    {
                        // [ExecutionTimeout] 警告日志带可检索前缀
                        Debug.LogWarning($"[ExecutionTimeout] Process {process.ActionId} ({process.TraceId}) exceeded limits (duration: {elapsedRealTime:F2}s, frames: {elapsedFrames}). Triggering timeout interrupt.");

                        var reason = new InterruptReason("execution_timeout", "HealthMonitor", InterruptReason.L1);
                        InterruptManager.Interrupt(process, reason);
                    }
                }
            }
        }

        public void Clear()
        {
            _states.Clear();
        }
    }
}
