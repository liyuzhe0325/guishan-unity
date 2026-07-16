using System;
using System.Collections.Generic;
using Guishan.Brain.Config;
using Guishan.Brain.HybridEngine;
using Guishan.Brain.SceneSeed;
using UnityEngine;

namespace Guishan.Execution.Recipe
{
    /// <summary>
    /// C8：Hybrid ItemTemplate 与 DesignConfig formal template 合流（非第二户口）。
    /// </summary>
    public sealed class MergedMaterializeSpec
    {
        public string ItemTemplateId { get; set; }
        public string FormalTemplateId { get; set; }
        public bool UsesFormalDesign { get; set; }
        public List<string> Tags { get; } = new List<string>();
        public Dictionary<string, float> NumericProps { get; } =
            new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, string> StringProps { get; } =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public List<string> CustomKeys { get; } = new List<string>();
        public List<float> CustomValues { get; } = new List<float>();
    }

    public static class TemplateDesignMergeResolver
    {
        public static bool TryBuildMergedSpec(
            string itemTemplateId,
            out MergedMaterializeSpec spec,
            out string failReason)
        {
            spec = null;
            failReason = "";

            TemplateAuthorityMap.EnsureInitialized();

            if (string.IsNullOrEmpty(itemTemplateId))
            {
                failReason = "template_id_missing";
                return false;
            }

            ItemTemplate hybrid = ItemTemplateRegistry.Get(itemTemplateId);
            if (hybrid == null)
            {
                failReason = "template_missing";
                return false;
            }

            spec = new MergedMaterializeSpec
            {
                ItemTemplateId = itemTemplateId
            };

            AddTags(spec.Tags, hybrid.default_tags);
            spec.NumericProps["hp"] = hybrid.base_hp;
            spec.NumericProps["temperature"] = hybrid.base_temperature;
            spec.NumericProps["wetness"] = hybrid.base_wetness;

            if (hybrid.custom_keys != null && hybrid.custom_values != null)
            {
                int count = Math.Min(hybrid.custom_keys.Count, hybrid.custom_values.Count);
                for (int i = 0; i < count; i++)
                {
                    string key = hybrid.custom_keys[i];
                    if (string.IsNullOrEmpty(key))
                        continue;
                    spec.CustomKeys.Add(key);
                    spec.CustomValues.Add(hybrid.custom_values[i]);
                    spec.NumericProps[key] = hybrid.custom_values[i];
                }
            }

            TemplateAuthority authority = TemplateAuthorityMap.Resolve(itemTemplateId);
            if (authority != TemplateAuthority.FormalDesignOrSeed)
                return true;

            if (!TemplateAuthorityMap.TryGetEntry(itemTemplateId, out TemplateAuthorityEntry entry))
            {
                failReason = "authority_entry_missing";
                return false;
            }

            string formalId = string.IsNullOrEmpty(entry.FormalTemplateId)
                ? itemTemplateId
                : entry.FormalTemplateId;
            spec.FormalTemplateId = formalId;

            TemplateBase formal = ConfigRegistry.DesignConfig.Templates.Get(formalId);
            if (formal == null)
            {
                failReason = "formal_template_missing";
                return false;
            }

            spec.UsesFormalDesign = true;
            AddTags(spec.Tags, formal.tags);

            if (formal.numeric_props != null)
            {
                foreach (KeyValuePair<string, float> kvp in formal.numeric_props)
                    spec.NumericProps[kvp.Key] = kvp.Value;
            }

            if (formal.string_props != null)
            {
                foreach (KeyValuePair<string, string> kvp in formal.string_props)
                    spec.StringProps[kvp.Key] = kvp.Value;
            }

            Debug.Log(
                $"[template.merge] formal_design SUCCESS item_template_id={itemTemplateId} formal_template_id={formalId}");
            return true;
        }

        public static bool HasFormalDesignBinding(string itemTemplateId)
        {
            if (!TryBuildMergedSpec(itemTemplateId, out MergedMaterializeSpec spec, out _))
                return false;
            return spec.UsesFormalDesign;
        }

        private static void AddTags(List<string> target, List<string> source)
        {
            if (source == null)
                return;

            for (int i = 0; i < source.Count; i++)
            {
                string tag = source[i];
                if (string.IsNullOrEmpty(tag) || target.Contains(tag))
                    continue;
                target.Add(tag);
            }
        }
    }
}
