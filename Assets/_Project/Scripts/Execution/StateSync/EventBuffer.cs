using System;
using UnityEngine;

namespace Guishan.Execution.StateSync
{
    /// <summary>
    /// 单生产者单消费者 (SPSC) 固定大小高效无锁环形队列
    /// 提供 L1/L2 缓冲，支持在事件挤压 80% 时自动丢弃非关键事件（Move）防阻塞
    /// </summary>
    public class EventBuffer
    {
        private const int Capacity = 1024;
        private readonly NPCBehaviorEvent[] queue = new NPCBehaviorEvent[Capacity];

        private int writePos = 0;
        private int readPos = 0;

        public int Count
        {
            get
            {
                int count = writePos - readPos;
                if (count < 0) count += Capacity;
                return count;
            }
        }

        public bool TryEnqueue(NPCBehaviorEvent ev)
        {
            int nextWrite = (writePos + 1) % Capacity;
            if (nextWrite == readPos)
            {
                Debug.LogWarning("[EventBuffer] 事件缓冲区已满！丢弃事件。");
                return false; // 队列满
            }

            // 🌟 性能丢弃策略：当队列使用量超过 80% 时，非关键移动事件自动丢弃，优先保留重大心智事件
            if (Count >= (int)(Capacity * 0.8f))
            {
                if (ev.Type == NPCEventType.Move)
                {
                    // 移动事件直接静默丢弃
                    return true;
                }
                else
                {
                    Debug.LogWarning($"[EventBuffer] 缓冲区积压超 80%，丢弃 Move 但保留关键动作: {ev.Type}");
                }
            }

            queue[writePos] = ev;
            writePos = nextWrite;
            return true;
        }

        public bool TryDequeue(out NPCBehaviorEvent ev)
        {
            ev = default;
            if (readPos == writePos)
            {
                return false; // 队列空
            }

            ev = queue[readPos];
            readPos = (readPos + 1) % Capacity;
            return true;
        }

        public void Clear()
        {
            readPos = 0;
            writePos = 0;
            Array.Clear(queue, 0, Capacity);
        }
    }
}
