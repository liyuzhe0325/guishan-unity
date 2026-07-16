using System.Diagnostics;
using Guishan.Box;

namespace Guishan.Execution.StateSync
{
    /// <summary>
    /// 事件流消费者
    /// 每帧在 Update 中批量从 EventBuffer 出队消费，并带有 2ms 帧预算超时保护
    /// </summary>
    public class EventConsumer
    {
        private const int MaxEventsPerFrame = 20;
        private const double FrameBudgetMs = 2.0; // 2毫秒时间预算

        private readonly EventBuffer eventBuffer;
        private readonly StateProjector stateProjector;
        private readonly Stopwatch stopwatch = new Stopwatch();

        public EventConsumer(EventBuffer buffer, StateProjector projector)
        {
            this.eventBuffer = buffer;
            this.stateProjector = projector;
        }

        /// <summary>
        /// 每帧在 Unity Update 中轮询消费，确保不超过帧预算且单帧最大消费 20 个
        /// </summary>
        public void UpdateConsume(WorldGraph graph)
        {
            if (eventBuffer == null || stateProjector == null || graph == null) return;

            stopwatch.Reset();
            stopwatch.Start();

            int consumedCount = 0;
            while (consumedCount < MaxEventsPerFrame)
            {
                // 1. 预算超时监测
                if (stopwatch.Elapsed.TotalMilliseconds >= FrameBudgetMs)
                {
                    UnityEngine.Debug.LogWarning($"[EventConsumer] 帧预算超时 ({stopwatch.Elapsed.TotalMilliseconds:F2}ms)！挂起当前帧消费。");
                    break;
                }

                // 2. 从环形队列出队
                if (!eventBuffer.TryDequeue(out NPCBehaviorEvent ev))
                {
                    break; // 队列空，消费完毕
                }

                // 3. 应用到状态投影仪中
                stateProjector.ApplyEventToCache(graph, ev);
                consumedCount++;
            }

            stopwatch.Stop();
        }
    }
}
