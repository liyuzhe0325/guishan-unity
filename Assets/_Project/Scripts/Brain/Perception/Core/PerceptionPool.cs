using System.Collections.Generic;
using Guishan.Box;

namespace Guishan.Brain.Perception
{
    /// <summary>
    /// 静态无装箱高效感知/信号对象池
    /// 用于消除运行期高频内存分配，优化 Unity 垃圾回收 (GC) 开销
    /// </summary>
    public static class PerceptionPool
    {
        private static readonly Stack<PerceptionResult> resultPool = new Stack<PerceptionResult>();
        private static readonly Stack<GameSignal> signalPool = new Stack<GameSignal>();

        public static PerceptionResult GetResult()
        {
            lock (resultPool)
            {
                if (resultPool.Count > 0)
                {
                    var res = resultPool.Pop();
                    res.Clear();
                    return res;
                }
            }
            return new PerceptionResult();
        }

        public static PerceptionSnapshot GetSnapshot(string npcId = "")
        {
            WorldGraph graph = WorldGraphLocator.Active;
            return graph != null ? new PerceptionSnapshot(graph, npcId) : null;
        }

        public static void Release(PerceptionResult res)
        {
            if (res == null) return;
            lock (resultPool)
            {
                // 防止重复入池
                if (!resultPool.Contains(res))
                {
                    res.Clear();
                    resultPool.Push(res);
                }
            }
        }

        public static GameSignal GetSignal()
        {
            lock (signalPool)
            {
                if (signalPool.Count > 0)
                {
                    var sig = signalPool.Pop();
                    sig.Clear();
                    return sig;
                }
            }
            return new GameSignal();
        }

        public static void Release(GameSignal sig)
        {
            if (sig == null) return;
            lock (signalPool)
            {
                if (!signalPool.Contains(sig))
                {
                    sig.Clear();
                    signalPool.Push(sig);
                }
            }
        }
    }
}
