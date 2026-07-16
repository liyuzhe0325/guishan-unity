using System;
using System.Collections.Generic;

namespace Guishan.Brain.SceneSeed
{
    public enum PropKind
    {
        Numeric,
        String
    }

    [Serializable]
    public class PropDefinition
    {
        public string Key;
        public PropKind Kind;
        public List<string> AllowedNodeTypes = new List<string>();
        public bool IsRequired;
        public float defaultNumericValue;
        public string defaultStringValue;
        public float NumericMin = float.MinValue;
        public float NumericMax = float.MaxValue;

        public object DefaultValue
        {
            get
            {
                if (Kind == PropKind.Numeric) return defaultNumericValue;
                return defaultStringValue;
            }
        }
    }
}
