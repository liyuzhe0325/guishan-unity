using System.Collections.Generic;

namespace Guishan.Brain.Narrative.Core
{
    /// <summary>
    /// 全局氛围倾向对照表 (引导层注入的氛围倾向缓存，支持 Lazy 懒更新以控制决策层开销)
    /// </summary>
    public static class GlobalTiltTable
    {
        private static readonly Dictionary<string, float> tiltMap = new Dictionary<string, float>();
        private static bool isDirty = false;

        public static bool IsDirty
        {
            get => isDirty;
            set => isDirty = value;
        }

        public static void SetTilt(string key, float value)
        {
            tiltMap[key] = value;
            isDirty = true;
        }

        public static float GetTilt(string key, float defaultValue = 0f)
        {
            return tiltMap.TryGetValue(key, out float val) ? val : defaultValue;
        }

        public static void RemoveTilt(string key)
        {
            if (tiltMap.Remove(key))
            {
                isDirty = true;
            }
        }

        public static void Clear()
        {
            tiltMap.Clear();
            isDirty = true;
        }
    }
}
