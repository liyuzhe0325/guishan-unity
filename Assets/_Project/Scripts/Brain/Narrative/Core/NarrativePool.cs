using System.Collections.Generic;

namespace Guishan.Brain.Narrative.Core
{
    public class ActivationSignal
    {
        public string BeatId;
        public int Priority;
        public string TriggerSource; // "time", "player", "npc", "world"
        public string ActivationReason;

        public void Clear()
        {
            BeatId = null;
            Priority = 0;
            TriggerSource = null;
            ActivationReason = null;
        }
    }

    public struct ChangeLogStruct
    {
        public string LogType; // "time", "player_pos", "memory"
        public string EntityId;
        public float FloatValue;
        public string StringValue;
    }

    /// <summary>
    /// 叙事节拍器专用零 GC 静态回收池
    /// </summary>
    public static class NarrativePool
    {
        private static readonly Stack<ActivationSignal> signalPool = new Stack<ActivationSignal>();
        private static readonly List<ActivationSignal> activeSignals = new List<ActivationSignal>();
        private static readonly object lockObj = new object();

        public static ActivationSignal GetSignal()
        {
            ActivationSignal sig = null;
            lock (lockObj)
            {
                if (signalPool.Count > 0)
                {
                    sig = signalPool.Pop();
                }
                else
                {
                    sig = new ActivationSignal();
                }
                activeSignals.Add(sig);
            }
            return sig;
        }

        public static void ReleaseAll()
        {
            lock (lockObj)
            {
                foreach (var sig in activeSignals)
                {
                    sig.Clear();
                    signalPool.Push(sig);
                }
                activeSignals.Clear();
            }
        }
    }
}
