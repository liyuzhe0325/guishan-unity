using System;
using UnityEngine;
using Guishan.Shared;

namespace Guishan.Box
{
    public enum ChangeType
    {
        AddNode,
        RemoveNode,
        AddEdge,
        RemoveEdge,
        ModifyNumericProp,
        ModifyStringProp,
        ModifyPosition,
        AddTag,
        RemoveTag
    }

    [Serializable]
    public class WorldChange
    {
        public ChangeType Type;
        public string NodeId;
        public string TargetId;
        public string Relation;
        public string Category;
        public string Key;
        public float FloatValue;
        public string StringValue;
        public Vector3 PositionValue;
        public GameTime Timestamp;

        public float OldFloatValue;
        public string OldStringValue;
        public Vector3 OldPositionValue;
        public GraphNode BackupNode;
        public GraphEdge BackupEdge;

        public string SourceId
        {
            get => NodeId;
            set => NodeId = value;
        }

        public string NodeType
        {
            get => StringValue;
            set => StringValue = value;
        }

        public string EdgeCategory
        {
            get => Category;
            set => Category = value;
        }

        public string Tag
        {
            get => Key;
            set => Key = value;
        }
    }
}
