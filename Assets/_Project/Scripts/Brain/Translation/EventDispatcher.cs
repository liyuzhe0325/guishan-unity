using System;
using System.Collections.Generic;
using UnityEngine;
using Guishan.Shared;

namespace Guishan.Brain.Translation
{
    // 见 SemanticTranslationManager 模块头（④ 语义事件派发）
    public class EventDispatcher : MonoBehaviour
    {
        private static EventDispatcher instance;
        public static EventDispatcher Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = FindFirstObjectByType<EventDispatcher>();
                    if (instance == null)
                    {
                        GameObject go = new GameObject("EventDispatcher");
                        instance = go.AddComponent<EventDispatcher>();
                        DontDestroyOnLoad(go);
                    }
                }
                return instance;
            }
        }

        private class PendingEvent
        {
            public GameEvent Event;
            public int RemainingFrames;
            public float DispatchTime;
            public bool IsDelayed;
        }

        private readonly List<PendingEvent> pendingEvents = new List<PendingEvent>();

        // 缓存上一个派发的事件，用于通用去重判定
        private string lastEventType;
        private string lastActorId;
        private string lastTargetId;
        private float lastDispatchTime;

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

        public void Dispatch(GameEvent ev, string mode = "immediate", float delaySeconds = 0f)
        {
            if (ev == null) return;

            // 1. 同位素标记注入
            if (!ev.Parameters.ContainsKey("marker_id"))
            {
                string markerId = Guid.NewGuid().ToString();
                ev.SetParam("marker_id", markerId);
                ev.SetParam("origin", "input_translation");
            }

            // 2. 通用去重法则
            float conf = ev.GetParam("confidence", 1.0f);
            if (ev.EventType == lastEventType &&
                ev.ActorId == lastActorId &&
                ev.TargetId == lastTargetId &&
                Time.time - lastDispatchTime < 0.5f &&
                conf < 0.2f)
            {
                // 重复操作且置信度过低，静默丢弃
                return;
            }

            // 3. 根据派发模式分别加入队列
            if (mode == "delayed" && delaySeconds > 0f)
            {
                pendingEvents.Add(new PendingEvent
                {
                    Event = ev,
                    IsDelayed = true,
                    DispatchTime = Time.time + delaySeconds
                });
            }
            else
            {
                // 4. 事件合并去重策略评估
                int mergeFrames = GetMergeFrames(ev.EventType);
                if (mergeFrames > 0)
                {
                    // 尝试合并
                    if (TryMergeEvent(ev))
                    {
                        return; // 成功合并，不需要新增 pending 节点
                    }

                    pendingEvents.Add(new PendingEvent
                    {
                        Event = ev,
                        IsDelayed = false,
                        RemainingFrames = mergeFrames
                    });
                }
                else
                {
                    // 立即投递
                    ExecuteDispatch(ev);
                }
            }
        }

        private void Update()
        {
            // 消化 Pending 队列
            for (int i = pendingEvents.Count - 1; i >= 0; i--)
            {
                var pending = pendingEvents[i];
                bool ready = false;

                if (pending.IsDelayed)
                {
                    ready = Time.time >= pending.DispatchTime;
                }
                else
                {
                    pending.RemainingFrames--;
                    ready = pending.RemainingFrames <= 0;
                }

                if (ready)
                {
                    ExecuteDispatch(pending.Event);
                    pendingEvents.RemoveAt(i);
                }
            }
        }

        private void ExecuteDispatch(GameEvent ev)
        {
            // 调用 EventHub 单例进行最终分发
            if (EventHub.Instance != null)
            {
                EventHub.Instance.Dispatch(ev);

                // 刷新去重缓存
                lastEventType = ev.EventType;
                lastActorId = ev.ActorId;
                lastTargetId = ev.TargetId;
                lastDispatchTime = Time.time;
            }
            else
            {
                Debug.LogWarning($"[EventDispatcher] Cannot dispatch event: EventHub instance missing.");
            }
        }

        private int GetMergeFrames(string eventType)
        {
            switch (eventType)
            {
                case "Attack": return 5;     // 5帧合并
                case "MoveTo": return 15;    // 15帧位置覆盖合并
                case "MouseMove": return 10; // 10帧位置覆盖合并
                default: return 0;
            }
        }

        private bool TryMergeEvent(GameEvent newEv)
        {
            foreach (var pending in pendingEvents)
            {
                if (pending.IsDelayed) continue;

                if (pending.Event.EventType == newEv.EventType && pending.Event.ActorId == newEv.ActorId)
                {
                    if (newEv.EventType == "MoveTo" || newEv.EventType == "MouseMove")
                    {
                        // 覆盖位置参数，实现合并
                        pending.Event.SetParam("position", newEv.GetParam("position", Vector3.zero));
                        pending.RemainingFrames = GetMergeFrames(newEv.EventType); // 重置等待时间
                        return true;
                    }
                    else if (newEv.EventType == "Attack")
                    {
                        // 攻击仅保留一个，抛弃后面高频点击的
                        pending.RemainingFrames = GetMergeFrames(newEv.EventType);
                        return true;
                    }
                }
            }
            return false;
        }

        public void Reset()
        {
            pendingEvents.Clear();
            lastEventType = null;
            lastActorId = null;
            lastTargetId = null;
            lastDispatchTime = 0f;
        }
    }
}
