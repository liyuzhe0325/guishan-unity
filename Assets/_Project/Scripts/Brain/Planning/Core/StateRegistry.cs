using System.Collections.Generic;

namespace Guishan.Brain.Planning.Core
{
    /// <summary>
    /// 全局二进制状态位注册表 (无分配)
    /// 将 string 类型的状态键值映射为 0~63 的位索引，支持 ulong 二进制掩码表达与极速位运算
    /// </summary>
    public static class StateRegistry
    {
        private static readonly Dictionary<string, int> stateToBitIndex = new Dictionary<string, int>();
        private static readonly object lockObj = new object();
        private static int nextBitIndex = 0;

        public static int GetBitIndex(string stateName)
        {
            if (string.IsNullOrEmpty(stateName)) return -1;

            lock (lockObj)
            {
                if (stateToBitIndex.TryGetValue(stateName, out int index))
                {
                    return index;
                }

                if (nextBitIndex >= 64)
                {
                    UnityEngine.Debug.LogError("[StateRegistry] 二进制状态索引溢出！最多支持 64 个不同状态状态。");
                    return -1;
                }

                int newIndex = nextBitIndex++;
                stateToBitIndex[stateName] = newIndex;
                return newIndex;
            }
        }

        /// <summary>
        /// 将 Dictionary 表达的条件转化为二进制状态掩码 (ValueMask 与 SetMask)
        /// SetMask 标识哪些位有定义，ValueMask 标识这些位的值是 1 还是 0
        /// </summary>
        public static void GetMasks(Dictionary<string, bool> states, out ulong valueMask, out ulong setMask)
        {
            valueMask = 0;
            setMask = 0;
            if (states == null) return;

            foreach (var kvp in states)
            {
                int bitIndex = GetBitIndex(kvp.Key);
                if (bitIndex >= 0)
                {
                    ulong bit = 1UL << bitIndex;
                    setMask |= bit;
                    if (kvp.Value)
                    {
                        valueMask |= bit;
                    }
                }
            }
        }

        public static void Clear()
        {
            lock (lockObj)
            {
                stateToBitIndex.Clear();
                nextBitIndex = 0;
            }
        }
    }
}
