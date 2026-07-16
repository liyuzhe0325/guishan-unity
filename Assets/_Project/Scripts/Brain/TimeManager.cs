using System;
using System.Collections.Generic;
using UnityEngine;
using Guishan.Shared;
using Guishan.Box;
using Guishan.Brain.Heartbeat;

namespace Guishan.Brain
{
    /// <summary>
    /// Time and flow-scale data holder.
    /// </summary>
    public struct ScaleSource
    {
        public string Source;
        public float Scale;

        public ScaleSource(string source, float scale)
        {
            Source = source;
            Scale = scale;
        }
    }

    /// <summary>
    /// Guishan time sequence and heartbeat center.
    /// Manages game-era time progression, flow scaling, and L0-L4 tick dispatch.
    /// Keeps the legacy ITimeObserver broadcast path for compatibility.
    /// </summary>
    public class TimeManager : MonoBehaviour
    {
        private static TimeManager instance;
        public static TimeManager Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = FindFirstObjectByType<TimeManager>();
                    if (instance == null)
                    {
                        GameObject go = new GameObject("TimeManager");
                        instance = go.AddComponent<TimeManager>();
                        DontDestroyOnLoad(go);
                    }
                }
                return instance;
            }
        }

        [Header("Time And Flow Control")]
        public float SecondsPerKe = 5.0f; // 5 real seconds = 1 game ke by default.
        public bool IsPaused = false;

        private float globalScale = 1.0f;
        private readonly List<ScaleSource> scaleStack = new List<ScaleSource>();

        private GameTime currentTime;
        public GameTime CurrentTime => currentTime;

        // Legacy observer list.
        private readonly List<ITimeObserver> observers = new List<ITimeObserver>();

        // Tiered heartbeat receivers, L0-L4.
        private readonly List<IHeartbeatReceiver>[] receiverBuckets = new List<IHeartbeatReceiver>[5];

        // Real-time accumulators per tick level.
        private readonly float[] accumulators = new float[5];

        // Tick intervals in real seconds. L4 is driven by game epoch transitions.
        private readonly float[] intervals = new float[5]
        {
            0.1f,  // L0: Realtime (0.1s)
            1.0f,  // L1: Fast (1.0s)
            5.0f,  // L2: Standard (5.0s)
            30.0f, // L3: Slow (30.0s)
            0f     // L4: Epoch
        };

        // Fractional game-ke accumulator.
        private float keAccumulator = 0f;

        private void Awake()
        {
            if (instance == null)
            {
                instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else if (instance != this)
            {
                enabled = false;
                Destroy(gameObject);
                return;
            }

            EnsureInitialized();
            for (int i = 0; i < accumulators.Length; i++)
            {
                accumulators[i] = 0f;
            }
        }

        private void EnsureInitialized()
        {
            for (int i = 0; i < receiverBuckets.Length; i++)
            {
                if (receiverBuckets[i] == null)
                {
                    receiverBuckets[i] = new List<IHeartbeatReceiver>();
                }
            }

            if (currentTime == null)
            {
                currentTime = new GameTime(1, 0, 0);
            }
        }

        private bool TryGetBucketIndex(TickLevel level, out int bucketIdx)
        {
            bucketIdx = (int)level;
            return bucketIdx >= 0 && bucketIdx < receiverBuckets.Length;
        }

        private void Update()
        {
            if (instance != this)
            {
                enabled = false;
                return;
            }

            DriveEngine(Time.unscaledDeltaTime);
        }

        /// <summary>
        /// Drives the time engine from Unity or tests. Pass unscaledDelta for deterministic stepping.
        /// </summary>
        public void DriveEngine(float unscaledDelta)
        {
            if (instance != this)
            {
                return;
            }

            EnsureInitialized();

            // 1. L0 realtime ticks are not affected by pause or flow scale.
            UpdateRealtimeTick(unscaledDelta);

            if (IsPaused) return;

            // 2. Resolve the effective time scale.
            float effectiveScale = GetEffectiveScale();

            // 3. Accumulate game time in ke units.
            float gameDeltaKe = (unscaledDelta * effectiveScale) / SecondsPerKe;
            keAccumulator += gameDeltaKe;

            // 5. Advance world time once at least one full ke has accumulated.
            // RS-007：先推进并同步图时间，再让 Standard 分相拍读到新时辰（避免同帧 Bridge 仍看旧图时）。
            if (keAccumulator >= 1.0f)
            {
                int kesToAdvance = (int)keAccumulator;
                keAccumulator -= kesToAdvance;
                AdvanceTime(kesToAdvance);
            }

            // 4. Advance logical L1-L3 ticks using scaled game time.
            float gameDeltaTimeSeconds = unscaledDelta * effectiveScale;
            UpdateLogicalTicks(gameDeltaTimeSeconds);
        }

        #region == ScaleController ==

        public float GetEffectiveScale()
        {
            if (IsPaused) return 0f;
            if (scaleStack.Count > 0)
            {
                return scaleStack[scaleStack.Count - 1].Scale;
            }
            return globalScale;
        }

        public void SetGlobalScale(float scale)
        {
            globalScale = Mathf.Max(0f, scale);
            Debug.Log($"[TimeManager] Global scale changed: {globalScale}x");
        }

        public void PushForceScale(string source, float scale)
        {
            if (string.IsNullOrEmpty(source)) return;

            // Replace an existing scale lock from the same source.
            scaleStack.RemoveAll(s => s.Source == source);
            scaleStack.Add(new ScaleSource(source, scale));

            Debug.Log($"[TimeManager] Push force scale: [{source}] -> {scale}x, effective scale {GetEffectiveScale()}x");
        }

        public void PopForceScale(string source)
        {
            if (string.IsNullOrEmpty(source)) return;

            int removed = scaleStack.RemoveAll(s => s.Source == source);
            if (removed > 0)
            {
                Debug.Log($"[TimeManager] Pop force scale: [{source}], effective scale {GetEffectiveScale()}x");
            }
        }

        #endregion

        #region == TickScheduler ==

        public void RegisterHeartbeat(IHeartbeatReceiver receiver)
        {
            if (receiver == null) return;
            EnsureInitialized();

            TickLevel level = receiver.GetDesiredLevel();
            if (!TryGetBucketIndex(level, out int bucketIdx)) return;

            if (!receiverBuckets[bucketIdx].Contains(receiver))
            {
                receiverBuckets[bucketIdx].Add(receiver);
                Debug.Log($"[TimeManager] Registered heartbeat receiver: {receiver.GetType().Name} -> {level}");
            }
        }

        public void UnregisterHeartbeat(IHeartbeatReceiver receiver)
        {
            if (receiver == null) return;
            EnsureInitialized();

            TickLevel level = receiver.GetDesiredLevel();
            if (!TryGetBucketIndex(level, out int bucketIdx)) return;

            if (receiverBuckets[bucketIdx].Contains(receiver))
            {
                receiverBuckets[bucketIdx].Remove(receiver);
                Debug.Log($"[TimeManager] Unregistered heartbeat receiver: {receiver.GetType().Name} -> {level}");
            }
        }

        /// <summary>
        /// Read-only C4 query: whether a receiver is already registered in its heartbeat bucket.
        /// </summary>
        public bool IsHeartbeatRegistered(IHeartbeatReceiver receiver)
        {
            if (receiver == null) return false;
            EnsureInitialized();

            TickLevel level = receiver.GetDesiredLevel();
            if (!TryGetBucketIndex(level, out int bucketIdx)) return false;

            return receiverBuckets[bucketIdx].Contains(receiver);
        }

        private void UpdateRealtimeTick(float delta)
        {
            EnsureInitialized();
            accumulators[0] += delta;
            while (accumulators[0] >= intervals[0])
            {
                accumulators[0] -= intervals[0];
                TriggerPulse(TickLevel.Realtime);
            }
        }

        private void UpdateLogicalTicks(float gameDeltaSeconds)
        {
            EnsureInitialized();
            // Advance L1, L2, and L3 logical clocks.
            for (int i = 1; i <= 3; i++)
            {
                accumulators[i] += gameDeltaSeconds;
                float interval = intervals[i];
                while (accumulators[i] >= interval)
                {
                    accumulators[i] -= interval;
                    TriggerPulse((TickLevel)i);
                }
            }
        }

        private void TriggerPulse(TickLevel level)
        {
            EnsureInitialized();
            if (!TryGetBucketIndex(level, out int bucketIdx)) return;

            var list = receiverBuckets[bucketIdx];
            long currentSeconds = GetCurrentGameTimeSeconds();

            for (int i = 0; i < list.Count; i++)
            {
                var rx = list[i];
                if (rx != null && rx.IsReady)
                {
                    try
                    {
                        rx.OnPulse(level, currentSeconds);
                    }
                    catch (Exception ex)
                    {
                        Debug.LogError($"[TimeManager] Heartbeat broadcast {level} -> {rx.GetType().Name} failed: {ex.Message}\n{ex.StackTrace}");
                    }
                }
            }

            // Commit buffered world changes after the tick pulse.
            WorldChangeBatch.Commit(WorldGraphLocator.Active);
        }

        public long GetCurrentGameTimeSeconds()
        {
            if (currentTime == null) return 0;
            // 1 game ke = 15 minutes = 900 seconds.
            return (long)currentTime.ToTotalKe() * 900;
        }

        #endregion

        #region == Legacy ITimeObserver ==

        // Register a legacy observer.
        public void RegisterObserver(ITimeObserver obs)
        {
            if (obs != null && !observers.Contains(obs))
            {
                observers.Add(obs);
            }
        }

        // Unregister a legacy observer.
        public void UnregisterObserver(ITimeObserver obs)
        {
            if (obs != null && observers.Contains(obs))
            {
                observers.Remove(obs);
            }
        }

        // Advance time one ke at a time so shichen and day boundaries are emitted precisely.
        public void AdvanceTime(int keCount)
        {
            EnsureInitialized();

            for (int step = 0; step < keCount; step++)
            {
                GameTime oldTime = currentTime;
                currentTime = currentTime.AddKe(1);
                SyncActiveGraphTime(); // RS-007：图时间与 TimeManager 同跳，供 PhaseRuleBridge 判时辰

                // 1. Notify legacy observers.
                for (int i = 0; i < observers.Count; i++)
                {
                    observers[i].OnKeTick(currentTime);
                }

                // 2. Dispatch shichen boundary events.
                if (currentTime.Shichen != oldTime.Shichen || currentTime.Day != oldTime.Day)
                {
                    for (int i = 0; i < observers.Count; i++)
                    {
                        observers[i].OnShichenTick(currentTime);
                    }

                    EventHub.Instance.Dispatch(new GameEvent("time_tick_shichen", "system", "world"));
                    ForceFlushEventHub();

                    // 3. Detect one-hour epoch transitions within the shichen.
                    // 1 shichen = 2 hours. Crossing the half-shichen boundary means an hour elapsed.
                    bool oldInFirstHalf = oldTime.Ke < 4;
                    bool newInFirstHalf = currentTime.Ke < 4;
                    if (oldInFirstHalf != newInFirstHalf || currentTime.Shichen != oldTime.Shichen || currentTime.Day != oldTime.Day)
                    {
                        TriggerPulse(TickLevel.Epoch);
                    }

                    // MetaBrain archives graph changes for the current shichen.
                    if (MetaBrain.Instance != null && WorldGraphLocator.HasActive)
                    {
                        MetaBrain.Instance.FinalizeShichenSteps(WorldGraphLocator.Active, currentTime);
                    }
                }

                // 3. Dispatch day boundary events.
                if (currentTime.Day != oldTime.Day)
                {
                    EventHub.Instance.Dispatch(new GameEvent("time_tick_day", "system", "world"));
                    ForceFlushEventHub();
                }
            }
        }

        private void ForceFlushEventHub()
        {
            var updateMethod = typeof(EventHub).GetMethod("Update", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            updateMethod?.Invoke(EventHub.Instance, null);
        }

        // Skip a batch of game time.
        public void SkipTime(int keCount)
        {
            EnsureInitialized();

            GameTime oldTime = currentTime;
            currentTime = currentTime.AddKe(keCount);
            keAccumulator = 0f;
            SyncActiveGraphTime();

            // Notify legacy observers through the batch settlement path.
            for (int i = 0; i < observers.Count; i++)
            {
                observers[i].OnTimeSkipped(oldTime, currentTime);
            }

            // Dispatch the skip event so offline settlement can run.
            GameEvent skipEvent = new GameEvent("time_skipped", "system", "world", keCount);
            skipEvent.SetParam("oldTime", oldTime);
            skipEvent.SetParam("newTime", currentTime);
            EventHub.Instance.Dispatch(skipEvent);

            ForceFlushEventHub();

            // Force one epoch settlement.
            TriggerPulse(TickLevel.Epoch);
        }

        // Causal rollback.
        public void RollbackTime(GameTime targetTime)
        {
            EnsureInitialized();

            currentTime = targetTime;
            keAccumulator = 0f;
            SyncActiveGraphTime();
            for (int i = 0; i < observers.Count; i++)
            {
                observers[i].OnTimeRollback(targetTime);
            }
        }

        /// <summary>
        /// RS-007 / SEC：生产路径 PhaseRuleBridge 读 WorldGraph 时间判时辰；必须与 TimeManager 同跳。
        /// </summary>
        private static void SyncActiveGraphTime()
        {
            if (!WorldGraphLocator.HasActive) return;
            var graph = WorldGraphLocator.Active;
            if (graph == null) return;
            graph.SetCurrentTime(Instance.currentTime);
        }

        #endregion
    }

    /// <summary>
    /// Buffered world-change batch committed by the heartbeat center after each tick pulse.
    /// </summary>
    public static class WorldChangeBatch
    {
        private static readonly Queue<WorldChange> pendingChanges = new Queue<WorldChange>();

        public static void Add(WorldChange change)
        {
            lock (pendingChanges)
            {
                pendingChanges.Enqueue(change);
            }
        }

        public static void Commit(WorldGraph graph)
        {
            if (graph == null) return;
            lock (pendingChanges)
            {
                while (pendingChanges.Count > 0)
                {
                    WorldChange change = pendingChanges.Dequeue();
                    graph.ApplyChange(change);
                }
            }
        }
    }
}
