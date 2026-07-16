using System;
using System.Collections.Generic;
using Guishan.Shared;

namespace Guishan.Box
{
    [Serializable]
    public class GraphEdge
    {
        public string FromId;
        public string ToId;
        public string Relation;
        public string Category;
        public float Strength;
        public float DecayRate;
        public float ResidueRate;
        public float PropagateMultiplier;
        public int VisibilityLevel;
        public GameTime CreatedAt;
        public Dictionary<string, string> MetaData;

        public string SourceId
        {
            get => FromId;
            set => FromId = value;
        }

        public string TargetId
        {
            get => ToId;
            set => ToId = value;
        }

        public float Weight
        {
            get => Strength;
            set => Strength = value;
        }

        public GraphEdge()
        {
            MetaData = new Dictionary<string, string>();
            Strength = 1.0f;
            DecayRate = 0.0f;
            ResidueRate = 0.0f;
            PropagateMultiplier = 1.0f;
            VisibilityLevel = 0;
            CreatedAt = default;
        }

        public GraphEdge(string fromId, string toId, string relation, string category) : this()
        {
            FromId = fromId;
            ToId = toId;
            Relation = relation;
            Category = category;
        }

        public GraphEdge Clone()
        {
            return new GraphEdge(FromId, ToId, Relation, Category)
            {
                Strength = Strength,
                DecayRate = DecayRate,
                ResidueRate = ResidueRate,
                PropagateMultiplier = PropagateMultiplier,
                VisibilityLevel = VisibilityLevel,
                CreatedAt = CreatedAt,
                MetaData = new Dictionary<string, string>(MetaData)
            };
        }
    }
}
