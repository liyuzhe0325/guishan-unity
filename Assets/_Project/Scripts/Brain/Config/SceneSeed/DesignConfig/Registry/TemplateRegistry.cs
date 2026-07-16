using System;
using System.Collections.Generic;
using UnityEngine;

namespace Guishan.Brain.SceneSeed
{
    public class TemplateRegistry : IDesignTemplateRegistry
    {
        private readonly Dictionary<string, TemplateBase> _templates = new Dictionary<string, TemplateBase>(StringComparer.OrdinalIgnoreCase);

        public TemplateRegistry(IEnumerable<TemplateBase> templates)
        {
            if (templates != null)
            {
                foreach (var t in templates)
                {
                    if (t != null && !string.IsNullOrEmpty(t.template_id))
                    {
                        _templates[t.template_id] = t;
                    }
                }
            }
        }

        public TemplateBase Get(string templateId)
        {
            if (string.IsNullOrEmpty(templateId)) return null;
            _templates.TryGetValue(templateId, out var template);
            return template;
        }

        public ExpandedNode Merge(string templateId, SceneSeedNode node)
        {
            if (node == null) return null;

            TemplateBase template = Get(templateId);

            // Resolve node type
            string nodeType = node.node_type;
            if (string.IsNullOrEmpty(nodeType) && template != null)
            {
                if (template is CharacterTemplate) nodeType = "Character";
                else if (template is LocationTemplate) nodeType = "Location";
                else if (template is StructureTemplate) nodeType = "Structure";
                else if (template is ObjectTemplate) nodeType = "Object";
            }

            var enode = new ExpandedNode
            {
                node_id = node.node_id,
                node_type = nodeType,
                prefab_id = node.prefab_id,
                SourceTemplateId = templateId
            };

            // Position Merging Order: Template -> Node -> Overrides -> defaults (0f)
            float? resolvedX = null;
            float? resolvedY = null;
            float? resolvedZ = null;

            // 1. Inherit from template
            if (template != null)
            {
                enode.prefab_id = template.prefab_id;
                if (template.tags != null)
                {
                    foreach (var tag in template.tags) enode.tags.Add(tag);
                }
                if (template.numeric_props != null)
                {
                    foreach (var kvp in template.numeric_props) enode.numeric_props[kvp.Key] = kvp.Value;
                }
                if (template.string_props != null)
                {
                    foreach (var kvp in template.string_props)
                    {
                        if (string.Equals(kvp.Key, "template_id", StringComparison.OrdinalIgnoreCase)) continue;
                        enode.string_props[kvp.Key] = kvp.Value;
                    }
                }
                if (template.position != null)
                {
                    resolvedX = template.position.x;
                    resolvedY = template.position.y;
                    resolvedZ = template.position.z;
                }
            }

            // 2. Override with node's own direct fields
            if (!string.IsNullOrEmpty(node.prefab_id))
            {
                enode.prefab_id = node.prefab_id;
            }
            if (node.tags != null)
            {
                foreach (var tag in node.tags) enode.tags.Add(tag);
            }
            if (node.numeric_props != null)
            {
                foreach (var kvp in node.numeric_props) enode.numeric_props[kvp.Key] = kvp.Value;
            }
            if (node.string_props != null)
            {
                foreach (var kvp in node.string_props)
                {
                    if (string.Equals(kvp.Key, "template_id", StringComparison.OrdinalIgnoreCase)) continue;
                    enode.string_props[kvp.Key] = kvp.Value;
                }
            }
            if (node.position != null)
            {
                resolvedX = node.position.x;
                resolvedY = node.position.y;
                if (node.position.z.HasValue)
                {
                    resolvedZ = node.position.z.Value;
                }
            }

            // 3. Apply overrides block
            if (node.overrides != null)
            {
                if (node.overrides.add_tags != null)
                {
                    foreach (var tag in node.overrides.add_tags) enode.tags.Add(tag);
                }
                if (node.overrides.remove_tags != null)
                {
                    foreach (var tag in node.overrides.remove_tags) enode.tags.Remove(tag);
                }
                if (node.overrides.numeric_props != null)
                {
                    foreach (var kvp in node.overrides.numeric_props) enode.numeric_props[kvp.Key] = kvp.Value;
                }
                if (node.overrides.string_props != null)
                {
                    foreach (var kvp in node.overrides.string_props)
                    {
                        if (string.Equals(kvp.Key, "template_id", StringComparison.OrdinalIgnoreCase)) continue;
                        enode.string_props[kvp.Key] = kvp.Value;
                    }
                }
                if (node.overrides.numeric_props != null)
                {
                    if (node.overrides.numeric_props.TryGetValue("x", out float ox)) resolvedX = ox;
                    if (node.overrides.numeric_props.TryGetValue("y", out float oy)) resolvedY = oy;
                    if (node.overrides.numeric_props.TryGetValue("z", out float oz)) resolvedZ = oz;
                }
            }

            // Synchronize coordinates and ensure x/y/z defaults to 0f
            enode.position.x = resolvedX ?? 0f;
            enode.position.y = resolvedY ?? 0f;
            enode.position.z = resolvedZ ?? 0f;

            // Structure authoring conversion: mapping structure type to Object + tag_structure
            if (string.Equals(enode.node_type, "Structure", StringComparison.OrdinalIgnoreCase))
            {
                enode.node_type = "Object";
                enode.tags.Add("tag_structure");
            }

            // Synchronize final coordinates to numeric properties
            enode.numeric_props["x"] = enode.position.x;
            enode.numeric_props["y"] = enode.position.y;
            enode.numeric_props["z"] = enode.position.z;

            return enode;
        }
    }
}
