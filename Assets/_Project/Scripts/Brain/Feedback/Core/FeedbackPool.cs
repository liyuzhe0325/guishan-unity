using System.Collections.Generic;

namespace Guishan.Brain.Feedback.Core
{
    /// <summary>
    /// 反馈层专用静态对象池
    /// 用于 Fact 和 Result 的无分配重置回收，确保主线程运行时零 GC 开销
    /// </summary>
    public static class FeedbackPool
    {
        private static readonly Stack<FeedbackFact> factPool = new Stack<FeedbackFact>();
        private static readonly Stack<FeedbackResult> resultPool = new Stack<FeedbackResult>();
        private static readonly object lockObj = new object();

        public static FeedbackFact GetFact()
        {
            lock (lockObj)
            {
                if (factPool.Count > 0)
                {
                    return factPool.Pop();
                }
            }
            return new FeedbackFact();
        }

        public static void ReleaseFact(FeedbackFact fact)
        {
            if (fact == null) return;
            fact.Clear();
            lock (lockObj)
            {
                factPool.Push(fact);
            }
        }

        public static FeedbackResult GetResult()
        {
            lock (lockObj)
            {
                if (resultPool.Count > 0)
                {
                    return resultPool.Pop();
                }
            }
            return new FeedbackResult();
        }

        public static void ReleaseResult(FeedbackResult result)
        {
            if (result == null) return;
            result.Clear();
            lock (lockObj)
            {
                resultPool.Push(result);
            }
        }
    }
}
