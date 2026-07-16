using System.Collections.Generic;

namespace Guishan.Brain.Trace.Core
{
    /// <summary>
    /// 时序快照与追踪回收池 (静态零堆分配开销)
    /// </summary>
    public static class TracePool
    {
        private static readonly Stack<MindSnapshot> snapshotPool = new Stack<MindSnapshot>();
        private static readonly List<MindSnapshot> activeSnapshots = new List<MindSnapshot>();
        private static readonly object lockObj = new object();

        public static MindSnapshot GetSnapshot()
        {
            MindSnapshot snap = null;
            lock (lockObj)
            {
                if (snapshotPool.Count > 0)
                {
                    snap = snapshotPool.Pop();
                }
                else
                {
                    snap = new MindSnapshot();
                }
                activeSnapshots.Add(snap);
            }
            return snap;
        }

        public static void ReleaseAll()
        {
            lock (lockObj)
            {
                foreach (var snap in activeSnapshots)
                {
                    snap.Clear();
                    snapshotPool.Push(snap);
                }
                activeSnapshots.Clear();
            }
        }
    }
}
