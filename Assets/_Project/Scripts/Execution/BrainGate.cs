using System;
using System.Collections.Generic;
using UnityEngine;

namespace Guishan.Execution
{
    public static class BrainGate
    {
        private static readonly Dictionary<string, int> _gateCounters = new Dictionary<string, int>();
        private static bool _isResetting = false;

        public static bool IsResetting => _isResetting;

        public static bool IsLocked(string actorId)
        {
            if (string.IsNullOrEmpty(actorId)) return false;
            lock (_gateCounters)
            {
                return _gateCounters.TryGetValue(actorId, out int count) && count > 0;
            }
        }

        public static void Lock(string actorId)
        {
            if (string.IsNullOrEmpty(actorId)) return;
            lock (_gateCounters)
            {
                if (_gateCounters.TryGetValue(actorId, out int count))
                {
                    _gateCounters[actorId] = count + 1;
                }
                else
                {
                    _gateCounters[actorId] = 1;
                }
            }
        }

        public static void Unlock(string actorId)
        {
            if (string.IsNullOrEmpty(actorId)) return;
            lock (_gateCounters)
            {
                if (_gateCounters.TryGetValue(actorId, out int count) && count > 0)
                {
                    _gateCounters[actorId] = count - 1;
                }
                else
                {
                    // 防止重复 Unlock 导致负数，输出 [BrainGateCounter] warning
                    Debug.LogWarning($"[BrainGateCounter] Attempted to unlock actor '{actorId}' but lock counter was already 0.");
                }
            }
        }

        public static void Clear()
        {
            lock (_gateCounters)
            {
                _gateCounters.Clear();
                _isResetting = false;
            }
        }

        public static void BeginReset()
        {
            _isResetting = true;
        }

        public static void EndReset()
        {
            _isResetting = false;
        }
    }
}
