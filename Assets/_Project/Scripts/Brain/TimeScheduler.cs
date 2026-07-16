using System;
using System.Collections.Generic;
using UnityEngine;
using Guishan.Shared;
using Guishan.Brain.Heartbeat;

namespace Guishan.Brain
{
    /// <summary>
    /// 延时未决事件调度器
    /// 升级为 IHeartbeatReceiver，在 Standard (L2) 节拍下进行未决事件的扫描和派发
    /// </summary>
    public class TimeScheduler : MonoBehaviour, ITimeObserver, IHeartbeatReceiver
    {
        private static TimeScheduler instance;
        public static TimeScheduler Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = FindFirstObjectByType<TimeScheduler>();
                    if (instance == null)
                    {
                        GameObject go = new GameObject("TimeScheduler");
                        instance = go.AddComponent<TimeScheduler>();
                        DontDestroyOnLoad(go);
                    }
                }
                return instance;
            }
        }

        // 优先级队列：触发时刻的 TotalKe -> 事件列表
        private SortedList<int, List<GameEvent>> eventQueue = new SortedList<int, List<GameEvent>>();

        private bool isReady = false;
        public bool IsReady => isReady;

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
                return;
            }

            isReady = true;
        }

        // 生命周期内向 TimeManager (HeartbeatCenter) 注册与注销自己
        private void OnEnable()
        {
            TimeManager.Instance.RegisterObserver(this);
            TimeManager.Instance.RegisterHeartbeat(this);
        }

        private void OnDisable()
        {
            if (TimeManager.Instance != null)
            {
                TimeManager.Instance.UnregisterObserver(this);
                TimeManager.Instance.UnregisterHeartbeat(this);
            }
        }

        #region == IHeartbeatReceiver 接口实现 ==

        public TickLevel GetDesiredLevel() => TickLevel.Standard; // 订阅 L2 (5.0s) 级节拍

        public void OnPulse(TickLevel currentLevel, long gameTimeSeconds)
        {
            // 在 Standard 节拍到达时，根据当前游戏时间触发延时事件
            Tick(TimeManager.Instance.CurrentTime);
        }

        #endregion

        #region == ITimeObserver 接口方法实现 ==

        public void OnKeTick(GameTime currentTime)
        {
            // 心跳驱动已接管，此处不再在 KeTick 触发事件扫描，防重复，留空
        }

        public void OnShichenTick(GameTime currentTime)
        {
            // 留空
        }

        public void OnTimeRollback(GameTime targetTime)
        {
            // 因果回溯发生时，自动裁切掉回溯点之后的未来延迟未决事件
            int targetKe = targetTime.ToTotalKe();
            var keysToRemove = new List<int>();

            foreach (var key in eventQueue.Keys)
            {
                if (key > targetKe)
                {
                    keysToRemove.Add(key);
                }
            }

            foreach (var key in keysToRemove)
            {
                eventQueue.Remove(key);
            }
            Debug.Log($"[TimeScheduler] 调度器回溯响应：已裁切清除 {targetTime} 之后的所有未来延迟未决事件。");
        }

        public void OnTimeSkipped(GameTime oldTime, GameTime newTime)
        {
            // 睡觉/跳过时间时，直接 Tick 到新时间，它会在这一帧内将期间所有错过的事件一次性投递分发
            Tick(newTime);
        }

        #endregion

        // 调度未来事件
        public void Schedule(GameTime scheduledTime, GameEvent evt)
        {
            if (evt == null) return;

            evt.Timestamp = scheduledTime;
            int triggerKe = scheduledTime.ToTotalKe();

            if (!eventQueue.ContainsKey(triggerKe))
            {
                eventQueue[triggerKe] = new List<GameEvent>();
            }

            eventQueue[triggerKe].Add(evt);

            Debug.Log($"[TimeScheduler] 成功调度延迟事件: {evt.EventType}，计划于第 {scheduledTime.Day} 天【{scheduledTime.Shichen}时】{scheduledTime.Ke}刻 触发。");
        }

        // 核心 Tick 轮询逻辑
        private void Tick(GameTime currentTime)
        {
            if (currentTime == null) return;

            int currentKe = currentTime.ToTotalKe();
            var keysToTrigger = new List<int>();

            // 1. 查找所有达到触发时间的事件键值
            foreach (var key in eventQueue.Keys)
            {
                if (key <= currentKe)
                {
                    keysToTrigger.Add(key);
                }
                else
                {
                    break;
                }
            }

            // 2. 依次取出事件，分发至 EventHub
            foreach (var key in keysToTrigger)
            {
                var events = eventQueue[key];
                eventQueue.Remove(key); // 从队列移除

                foreach (var evt in events)
                {
                    Debug.Log($"[TimeScheduler] 延迟事件到达触发时间，开始派发: {evt.EventType} (计划时间戳: {evt.Timestamp})");
                    EventHub.Instance.Dispatch(evt);
                }
            }
        }

        // 轮回重置，保留天道事件
        public void ResetForNewLoop()
        {
            var newQueue = new SortedList<int, List<GameEvent>>();

            foreach (var kvp in eventQueue)
            {
                var persistentEvents = kvp.Value.FindAll(evt => evt.GetParam("IsPersistentAcrossLoops", false));
                if (persistentEvents.Count > 0)
                {
                    newQueue[kvp.Key] = persistentEvents;
                }
            }

            eventQueue = newQueue;
            Debug.Log("[TimeScheduler] 轮回重置：已清空本轮日常事件，仅保留跨轮回天道事件。");
        }

        // 取消特定未决延迟事件
        public void CancelEvents(string eventType = null, string targetId = null)
        {
            foreach (var kvp in eventQueue.Values)
            {
                kvp.RemoveAll(evt =>
                    (eventType == null || evt.EventType == eventType) &&
                    (targetId == null || evt.TargetId == targetId)
                );
            }
        }

        public void ClearAll()
        {
            eventQueue.Clear();
        }
    }
}
