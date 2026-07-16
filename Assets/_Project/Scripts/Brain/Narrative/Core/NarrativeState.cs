using System;
using System.Collections.Generic;

namespace Guishan.Brain.Narrative.Core
{
    [Serializable]
    public class ActiveBeatState
    {
        public string BeatId;
        public int Priority;
        public float StartTime;
        public int CurrentPhaseIndex = 0;
        public float ElapsedInPhase = 0f;
        public string Status = "executing"; // "executing", "paused"
    }

    [Serializable]
    public class QueueEntry
    {
        public string BeatId;
        public int Priority;
        public float EnqueueTime;
        public string WaitReason;

        public QueueEntry(string beatId, int priority, float enqueueTime, string reason = "")
        {
            this.BeatId = beatId;
            this.Priority = priority;
            this.EnqueueTime = enqueueTime;
            this.WaitReason = reason;
        }
    }

    [Serializable]
    public class TriggerHistory
    {
        public readonly Dictionary<string, int> TriggeredCounts = new Dictionary<string, int>();
        public readonly Dictionary<string, float> LastTriggerTimes = new Dictionary<string, float>();
        public readonly Dictionary<string, HashSet<int>> TriggeredEpochs = new Dictionary<string, HashSet<int>>();

        public bool IsTriggered(string beatId)
        {
            return TriggeredCounts.TryGetValue(beatId, out int count) && count > 0;
        }

        public bool IsTriggeredInEpoch(string beatId, int epoch)
        {
            return TriggeredEpochs.TryGetValue(beatId, out var epochs) && epochs.Contains(epoch);
        }

        public void RecordTrigger(string beatId, float time, int epoch)
        {
            if (!TriggeredCounts.ContainsKey(beatId)) TriggeredCounts[beatId] = 0;
            TriggeredCounts[beatId]++;

            LastTriggerTimes[beatId] = time;

            if (!TriggeredEpochs.ContainsKey(beatId)) TriggeredEpochs[beatId] = new HashSet<int>();
            TriggeredEpochs[beatId].Add(epoch);
        }
    }

    /// <summary>
    /// 唯一运行时可序列化状态数据容器 (实现纯心脑数据解耦，支持存档/轮回重置)
    /// </summary>
    [Serializable]
    public class NarrativeState
    {
        public float CurrentTime = 0f;
        public int Epoch = 1;

        // 活跃中的节拍
        public List<ActiveBeatState> ActiveBeats = new List<ActiveBeatState>();

        // 双队列
        public List<QueueEntry> PendingQueue = new List<QueueEntry>(); // 条件未满足
        public List<QueueEntry> ReadyQueue = new List<QueueEntry>();   // 条件已满足，按优先级排序

        // 防重触发历史
        public TriggerHistory History = new TriggerHistory();

        public void ClearRuntimeQueues()
        {
            ActiveBeats.Clear();
            PendingQueue.Clear();
            ReadyQueue.Clear();
        }
    }
}
