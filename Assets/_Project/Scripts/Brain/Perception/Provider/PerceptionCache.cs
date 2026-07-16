using System.Collections.Generic;

namespace Guishan.Brain.Perception
{
    /// <summary>
    /// 感知层多级数据缓存
    /// 用于缓解高频图数据库遍历与树状条件评估开销
    /// </summary>
    public class PerceptionCache
    {
        private class CacheEntry
        {
            public PerceptionResult Result { get; set; }

            /// <summary>
            /// 缓存时的游戏总 Ke (刻度) 戳
            /// </summary>
            public float CachedKe { get; set; }

            /// <summary>
            /// 感知者缓存时的地块ID（用于移动失效判定）
            /// </summary>
            public string PerceiverLocationId { get; set; }
        }

        private static readonly Dictionary<string, CacheEntry> cache = new Dictionary<string, CacheEntry>();

        public static void Invalidate(string npcId)
        {
            if (cache.TryGetValue(npcId, out var entry))
            {
                PerceptionPool.Release(entry.Result);
                cache.Remove(npcId);
            }
        }

        /// <summary>
        /// 尝试从缓存中获取感知结果。
        /// 判定失效规则：NPC 移动了地块，或者缓存时间距离当前时间超过了 1 刻 (Ke)。
        /// </summary>
        public bool TryGet(string npcId, string currentLocationId, float currentKe, out PerceptionResult result)
        {
            result = null;
            if (cache.TryGetValue(npcId, out var entry))
            {
                // 1. 位置移动失效检测：感知者已不在之前的地块
                if (entry.PerceiverLocationId != currentLocationId)
                {
                    cache.Remove(npcId);
                    return false;
                }

                // 2. 时间失效检测：同一 Ke 内完全信任缓存
                if (currentKe - entry.CachedKe < 1.0f)
                {
                    result = entry.Result;
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// 写入缓存
        /// </summary>
        public void Set(string npcId, string locationId, float currentKe, PerceptionResult result)
        {
            if (cache.TryGetValue(npcId, out var entry))
            {
                PerceptionPool.Release(entry.Result);
            }
            cache[npcId] = new CacheEntry
            {
                Result = result,
                CachedKe = currentKe,
                PerceiverLocationId = locationId
            };
        }

        /// <summary>
        /// 强制清除缓存（如发生雷击天灾、时辰变化或天气骤变）
        /// </summary>
        public void Clear()
        {
            foreach (var entry in cache.Values)
            {
                PerceptionPool.Release(entry.Result);
            }
            cache.Clear();
        }
    }
}
