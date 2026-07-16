using System;
using System.Collections.Generic;
using UnityEngine;

namespace Guishan.Brain.SceneSeed
{
    [Serializable]
    public class SceneSeedPosition
    {
        public float x;
        public float y;
        public float? z;

        public SceneSeedPosition()
        {
            x = 0f;
            y = 0f;
            z = null;
        }

        public SceneSeedPosition(float x, float y, float z)
        {
            this.x = x;
            this.y = y;
            this.z = z;
        }

        public Vector3 ToVector3()
        {
            return new Vector3(x, y, z ?? 0f);
        }
    }

    [Serializable]
    public class TemplateBase
    {
        public string template_id;
        public List<string> tags = new List<string>();
        public Dictionary<string, float> numeric_props = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, string> string_props = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, float> num_props = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, string> str_props = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public string prefab_id;
        public SceneSeedPosition position;

        public void Normalize()
        {
            if (numeric_props == null) numeric_props = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
            if (num_props != null)
            {
                foreach (var kvp in num_props)
                {
                    if (!numeric_props.ContainsKey(kvp.Key))
                        numeric_props[kvp.Key] = kvp.Value;
                }
            }

            if (string_props == null) string_props = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (str_props != null)
            {
                foreach (var kvp in str_props)
                {
                    if (!string_props.ContainsKey(kvp.Key))
                        string_props[kvp.Key] = kvp.Value;
                }
            }
        }
    }

    [Serializable]
    public class ObjectTemplate : TemplateBase {}

    [Serializable]
    public class CharacterTemplate : TemplateBase {}

    [Serializable]
    public class LocationTemplate : TemplateBase {}

    [Serializable]
    public class StructureTemplate : TemplateBase {}

    [Serializable]
    public class SceneSeedOverride
    {
        public List<string> add_tags = new List<string>();
        public List<string> remove_tags = new List<string>();
        public Dictionary<string, float> numeric_props = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, string> string_props = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, float> num_props = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, string> str_props = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public void Normalize()
        {
            if (numeric_props == null) numeric_props = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
            if (num_props != null)
            {
                foreach (var kvp in num_props)
                {
                    if (!numeric_props.ContainsKey(kvp.Key))
                        numeric_props[kvp.Key] = kvp.Value;
                }
            }

            if (string_props == null) string_props = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (str_props != null)
            {
                foreach (var kvp in str_props)
                {
                    if (!string_props.ContainsKey(kvp.Key))
                        string_props[kvp.Key] = kvp.Value;
                }
            }
        }
    }

    [Serializable]
    public class SceneSeedNode
    {
        public string node_id;
        public string node_type;
        public string template_id;
        public List<string> tags = new List<string>();
        public Dictionary<string, float> numeric_props = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, string> string_props = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, float> num_props = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, string> str_props = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public SceneSeedPosition position;
        public SceneSeedOverride overrides;
        public string prefab_id;

        // 兼容 id 属性
        public string id
        {
            get => node_id;
            set => node_id = value;
        }

        public void Normalize()
        {
            if (string.IsNullOrEmpty(node_id) && !string.IsNullOrEmpty(id))
            {
                node_id = id;
            }

            if (numeric_props == null) numeric_props = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
            if (num_props != null)
            {
                foreach (var kvp in num_props)
                {
                    if (!numeric_props.ContainsKey(kvp.Key))
                        numeric_props[kvp.Key] = kvp.Value;
                }
            }

            if (string_props == null) string_props = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (str_props != null)
            {
                foreach (var kvp in str_props)
                {
                    if (!string_props.ContainsKey(kvp.Key))
                        string_props[kvp.Key] = kvp.Value;
                }
            }

            if (overrides != null)
            {
                overrides.Normalize();
            }
        }
    }

    [Serializable]
    public class SceneSeedEdge
    {
        public string from;
        public string to;
        public string relation;
        public string category;
        public float weight;
        public float strength;
        public bool directed;
    }

    [Serializable]
    public class SpawnPointData
    {
        public string spawn_point_id;
        public SceneSeedPosition position;
        public string target_node_id;
    }

    [Serializable]
    public class PrefabBindingData
    {
        public string prefab_id;
        public string prefab_path;
    }

    [Serializable]
    public class InteractionRecipe
    {
        public string recipe_id;
        public string name;
        public List<string> required_tags = new List<string>();
        public Dictionary<string, float> required_props = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        public List<string> inputs = new List<string>();
        public List<string> outputs = new List<string>();
        public float base_duration;
    }

    [Serializable]
    public class SceneSeedAsset
    {
        public string schema_version;
        public string scene_id;
        public int seed_value;
        public Dictionary<string, string> metadata = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public List<string> validation_rules = new List<string>();

        // 兼容字段
        public string scenario_name;
        public int duration_shichens;

        public List<SceneSeedNode> nodes = new List<SceneSeedNode>();
        public List<SceneSeedEdge> edges = new List<SceneSeedEdge>();
        public List<SpawnPointData> spawn_points = new List<SpawnPointData>();
        public List<PrefabBindingData> prefab_bindings = new List<PrefabBindingData>();

        public List<ObjectTemplate> object_templates = new List<ObjectTemplate>();
        public List<CharacterTemplate> character_templates = new List<CharacterTemplate>();
        public List<LocationTemplate> location_templates = new List<LocationTemplate>();
        public List<StructureTemplate> structure_templates = new List<StructureTemplate>();

        public List<InteractionRecipe> interaction_recipes = new List<InteractionRecipe>();

        public void Normalize()
        {
            if (string.IsNullOrEmpty(scene_id) && !string.IsNullOrEmpty(scenario_name))
            {
                scene_id = scenario_name;
            }
            if (metadata == null)
            {
                metadata = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            }
            if (validation_rules == null)
            {
                validation_rules = new List<string>();
            }

            if (nodes != null)
            {
                foreach (var node in nodes)
                {
                    if (node != null) node.Normalize();
                }
            }
            if (object_templates != null)
            {
                foreach (var t in object_templates)
                {
                    if (t != null) t.Normalize();
                }
            }
            if (character_templates != null)
            {
                foreach (var t in character_templates)
                {
                    if (t != null) t.Normalize();
                }
            }
            if (location_templates != null)
            {
                foreach (var t in location_templates)
                {
                    if (t != null) t.Normalize();
                }
            }
            if (structure_templates != null)
            {
                foreach (var t in structure_templates)
                {
                    if (t != null) t.Normalize();
                }
            }
        }
    }

    [Serializable]
    public class ValidationIssue
    {
        public string code;
        public string message;
        public bool is_error;
    }

    [Serializable]
    public class ValidationReport
    {
        public bool is_valid = true;
        public List<ValidationIssue> issues = new List<ValidationIssue>();

        public void AddError(string code, string message)
        {
            issues.Add(new ValidationIssue { code = code, message = message, is_error = true });
            is_valid = false;
        }

        public void AddWarning(string code, string message)
        {
            issues.Add(new ValidationIssue { code = code, message = message, is_error = false });
        }
    }
}
