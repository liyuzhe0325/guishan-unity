using System;
using System.Collections.Generic;
using UnityEngine;
using Guishan.Shared;

namespace Guishan.Box
{
    [Serializable]
    public class GraphNode
    {
        public string Id;
        public string NodeType;
        public Vector3 Position;
        public GameTime CreatedAt;
        public ulong Version;
        public HashSet<string> Tags;
        public Dictionary<string, float> NumericProps;
        public Dictionary<string, string> StringProps;

        public GraphNode()
        {
            Tags = new HashSet<string>();
            NumericProps = new Dictionary<string, float>();
            StringProps = new Dictionary<string, string>();
            Position = Vector3.zero;
            CreatedAt = default;
        }

        public GraphNode(string id, string nodeType) : this()
        {
            Id = id;
            NodeType = nodeType;
        }

        public void AddTag(string tag) => Tags.Add(tag);
        public void RemoveTag(string tag) => Tags.Remove(tag);
        public bool HasTag(string tag) => Tags.Contains(tag);

        public float GetNumericProp(string key, float defaultValue = 0f)
        {
            return NumericProps.TryGetValue(key, out float value) ? value : defaultValue;
        }

        public void SetNumericProp(string key, float value)
        {
            NumericProps[key] = value;
        }

        public bool HasNumericProp(string key) => NumericProps.ContainsKey(key);
        public IEnumerable<string> GetAllNumericPropKeys() => NumericProps.Keys;

        public string GetStringProp(string key, string defaultValue = "")
        {
            return StringProps.TryGetValue(key, out string value) ? value : defaultValue;
        }

        public void SetStringProp(string key, string value)
        {
            StringProps[key] = value;
        }

        public bool HasStringProp(string key) => StringProps.ContainsKey(key);

        public GraphNode Clone()
        {
            return new GraphNode(Id, NodeType)
            {
                Position = Position,
                CreatedAt = CreatedAt,
                Version = Version,
                Tags = new HashSet<string>(Tags),
                NumericProps = new Dictionary<string, float>(NumericProps),
                StringProps = new Dictionary<string, string>(StringProps)
            };
        }
    }
}
