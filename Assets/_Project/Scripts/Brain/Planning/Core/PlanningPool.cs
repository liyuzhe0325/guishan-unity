using System.Collections.Generic;

namespace Guishan.Brain.Planning.Core
{
    public class GOAPSearchNode
    {
        public GOAPSearchNode Parent;
        public string ActionId;

        // 二进制表达的本阶段所需满足的状态掩码
        public ulong ValueMask;
        public ulong SetMask;

        public float G;
        public float H;
        public float F => G + H;
        public int Depth;

        public void Clear()
        {
            Parent = null;
            ActionId = null;
            ValueMask = 0;
            SetMask = 0;
            G = 0;
            H = 0;
            Depth = 0;
        }
    }

    /// <summary>
    /// GOAP A* 搜索节点回收池 (静态泛型零分配)
    /// </summary>
    public static class PlanningPool
    {
        private static readonly Stack<GOAPSearchNode> nodePool = new Stack<GOAPSearchNode>();
        private static readonly List<GOAPSearchNode> activeNodes = new List<GOAPSearchNode>();
        private static readonly object lockObj = new object();

        public static GOAPSearchNode GetNode()
        {
            GOAPSearchNode node = null;
            lock (lockObj)
            {
                if (nodePool.Count > 0)
                {
                    node = nodePool.Pop();
                }
                else
                {
                    node = new GOAPSearchNode();
                }
                activeNodes.Add(node);
            }
            return node;
        }

        /// <summary>
        /// 一键回收当前 A* 推导产生的所有搜索节点
        /// </summary>
        public static void ReleaseAll()
        {
            lock (lockObj)
            {
                foreach (var node in activeNodes)
                {
                    node.Clear();
                    nodePool.Push(node);
                }
                activeNodes.Clear();
            }
        }
    }
}
