using System;
using System.Collections.Generic;
using UnityEngine;
using Guishan.Shared;

namespace Guishan.Brain
{
    public class EventHub : MonoBehaviour
    {
        private static EventHub instance;
        public static EventHub Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = FindFirstObjectByType<EventHub>();
                    if (instance == null)
                    {
                        GameObject go = new GameObject("EventHub");
                        instance = go.AddComponent<EventHub>();
                        DontDestroyOnLoad(go);
                    }
                }
                return instance;
            }
        }

        // 监听字典：事件类型 -> 回调委托列表
        private Dictionary<string, Action<GameEvent>> listeners = new Dictionary<string, Action<GameEvent>>();

        // 事件暂存队列与单帧安全阀值，防止因果回环产生死循环挂起游戏
        private Queue<GameEvent> eventQueue = new Queue<GameEvent>();
        private const int MaxEventsPerFrame = 100;

        private void Awake()
        {
            if (instance == null)
            {
                instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else if (instance != this)
            {
                Destroy(gameObject);
            }
        }

        // 订阅事件
        public void Subscribe(string eventType, Action<GameEvent> callback)
        {
            if (string.IsNullOrEmpty(eventType) || callback == null) return;

            if (!listeners.ContainsKey(eventType))
            {
                listeners[eventType] = null;
            }
            listeners[eventType] += callback;
        }

        // 取消订阅
        public void Unsubscribe(string eventType, Action<GameEvent> callback)
        {
            if (string.IsNullOrEmpty(eventType) || callback == null) return;

            if (listeners.ContainsKey(eventType))
            {
                listeners[eventType] -= callback;
                if (listeners[eventType] == null)
                {
                    listeners.Remove(eventType);
                }
            }
        }

        // 分发事件改为塞入队列，在 Update 帧末统一处理，杜绝死锁与栈溢出
        public void Dispatch(GameEvent evt)
        {
            if (evt == null || string.IsNullOrEmpty(evt.EventType)) return;
            eventQueue.Enqueue(evt);
        }

        // 每帧统一消化队列中的事件
        private void Update()
        {
            int processedCount = 0;

            while (eventQueue.Count > 0)
            {
                // 安全保护：如果单帧处理事件超过阈值，判定为循环死锁，强行中断
                if (processedCount >= MaxEventsPerFrame)
                {
                    Debug.LogError($"[EventHub] 单帧事件处理数突破上限 ({MaxEventsPerFrame})！疑似发生因果链死循环。强行清空队列以防卡死。剩余事件数: {eventQueue.Count}");
                    eventQueue.Clear();
                    break;
                }

                GameEvent evt = eventQueue.Dequeue();
                ProcessEventImmediate(evt);
                processedCount++;
            }
        }

        // 实际的分发逻辑
        private void ProcessEventImmediate(GameEvent evt)
        {
            // 派发给特定类型订阅者
            if (listeners.TryGetValue(evt.EventType, out var action))
            {
                try
                {
                    action?.Invoke(evt);
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[EventHub] 派发事件 {evt.EventType} 时发生异常: {ex.Message}\n{ex.StackTrace}");
                }
            }

            // 支持全局广播监听（类型为 "*"）
            if (listeners.TryGetValue("*", out var globalAction))
            {
                try
                {
                    globalAction?.Invoke(evt);
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[EventHub] 派发全局事件 {evt.EventType} 时发生异常: {ex.Message}");
                }
            }
        }
    }
}
