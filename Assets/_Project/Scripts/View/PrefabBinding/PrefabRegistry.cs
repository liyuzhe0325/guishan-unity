using System;
using System.Collections.Generic;

namespace Guishan.View.PrefabBinding
{
    public static class PrefabRegistry
    {
        private static readonly Dictionary<string, string> registry = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public static void Register(string prefabId, string unityPrefabPath)
        {
            if (string.IsNullOrEmpty(prefabId)) return;
            registry[prefabId] = unityPrefabPath;
        }

        public static bool Contains(string prefabId)
        {
            if (string.IsNullOrEmpty(prefabId)) return false;
            return registry.ContainsKey(prefabId);
        }

        public static bool TryResolve(string prefabId, out string path)
        {
            path = null;
            if (string.IsNullOrEmpty(prefabId)) return false;
            return registry.TryGetValue(prefabId, out path);
        }

        public static void Clear()
        {
            registry.Clear();
        }
    }
}
