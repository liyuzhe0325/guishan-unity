using System;
using System.Collections.Generic;
using UnityEngine;

namespace Guishan.Brain.SceneSeed
{
    public class ExpandedNode
    {
        public string node_id;
        public string node_type;
        public Vector3 position;
        public HashSet<string> tags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, float> numeric_props = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, string> string_props = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public string prefab_id;
        public string SourceTemplateId; // for debugging only, not persisted to graph
    }
}
