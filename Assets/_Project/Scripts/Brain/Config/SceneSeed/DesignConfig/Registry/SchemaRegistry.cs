using System;
using System.Collections.Generic;

namespace Guishan.Brain.SceneSeed
{
    public class SchemaRegistry : ISchemaRegistry
    {
        private readonly Dictionary<string, PropDefinition> _numericDefs = new Dictionary<string, PropDefinition>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, PropDefinition> _stringDefs = new Dictionary<string, PropDefinition>(StringComparer.OrdinalIgnoreCase);

        public SchemaRegistry(IEnumerable<PropDefinition> definitions)
        {
            if (definitions != null)
            {
                foreach (var def in definitions)
                {
                    if (def == null || string.IsNullOrEmpty(def.Key)) continue;

                    if (def.Kind == PropKind.Numeric)
                    {
                        _numericDefs[def.Key] = def;
                    }
                    else
                    {
                        _stringDefs[def.Key] = def;
                    }
                }
            }
        }

        public PropDefinition GetNumericDef(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            _numericDefs.TryGetValue(key, out var def);
            return def;
        }

        public PropDefinition GetStringDef(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            _stringDefs.TryGetValue(key, out var def);
            return def;
        }

        public bool IsApplicable(string key, string nodeType, PropKind kind)
        {
            if (string.IsNullOrEmpty(key)) return false;

            PropDefinition def = (kind == PropKind.Numeric) ? GetNumericDef(key) : GetStringDef(key);
            if (def == null) return false;

            if (def.AllowedNodeTypes == null || def.AllowedNodeTypes.Count == 0)
            {
                return true;
            }

            foreach (var type in def.AllowedNodeTypes)
            {
                if (string.Equals(type, "All", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(type, nodeType, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        public object GetDefaultValue(string key, PropKind kind)
        {
            PropDefinition def = (kind == PropKind.Numeric) ? GetNumericDef(key) : GetStringDef(key);
            if (def != null) return def.DefaultValue;

            return (kind == PropKind.Numeric) ? (object)0f : (object)string.Empty;
        }

        public bool IsRequired(string key, PropKind kind, string nodeType)
        {
            if (string.IsNullOrEmpty(key)) return false;

            PropDefinition def = (kind == PropKind.Numeric) ? GetNumericDef(key) : GetStringDef(key);
            if (def == null) return false;

            if (IsApplicable(key, nodeType, kind))
            {
                return def.IsRequired;
            }

            return false;
        }

        // Helper to query all required keys for a node type
        public IEnumerable<PropDefinition> GetRequiredFields(string nodeType, PropKind kind)
        {
            var dict = (kind == PropKind.Numeric) ? _numericDefs : _stringDefs;
            foreach (var def in dict.Values)
            {
                if (def.IsRequired && IsApplicable(def.Key, nodeType, kind))
                {
                    yield return def;
                }
            }
        }
    }
}
