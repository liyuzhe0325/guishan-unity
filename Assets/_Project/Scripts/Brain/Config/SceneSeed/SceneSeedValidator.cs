using System;
using System.Collections.Generic;
using UnityEngine;
using Newtonsoft.Json.Linq;
using Guishan.View.PrefabBinding;

namespace Guishan.Brain.SceneSeed
{
    // =============================================================================
    // 模块定位：脑 / 规则① 实体声明海关（M2 Design Surface 守门）
    // 职责：种子 JSON 白名单/类型/tag/prop 校验；失败出 ValidationReport，Loader 据此拒载。
    // 关联：SceneSeedLoader → SceneSeedValidator →（通过才）写 WorldGraph。
    // 扩展：新策划字段先进 Design_Config_Registry + 白名单；测夹具 tag 也要过校验。
    // 红线：禁止发明 can_* / 非合同字段；校验失败不得半清图（Loader 边界见 SceneSeedLoader 头）。
    // 文档：Design_Config_Registry.md · entity_rules.md · brain-rule-entry-directory §1 ①
    // =============================================================================
    public static class SceneSeedValidator
    {
        public static ValidationReport Validate(string json, out SceneSeedAsset parsedAsset)
        {
            var report = new ValidationReport();
            parsedAsset = null;

            if (string.IsNullOrEmpty(json))
            {
                report.AddError("V-00", "JSON is null or empty.");
                return report;
            }

            try
            {
                var token = JToken.Parse(json);
                CheckForbiddenProperties(token, report);
                CheckMissingZInJson(token, report);
                ValidateJsonTypes(token, report);
            }
            catch (Exception ex)
            {
                report.AddError("V-00", $"JSON parsing exception: {ex.Message}");
                return report;
            }

            try
            {
                parsedAsset = Newtonsoft.Json.JsonConvert.DeserializeObject<SceneSeedAsset>(json);
            }
            catch (Exception ex)
            {
                report.AddError("V-00", $"JSON deserialization exception: {ex.Message}");
                return report;
            }

            if (parsedAsset == null)
            {
                report.AddError("V-00", "Parsed SceneSeedAsset is null.");
                return report;
            }

            parsedAsset.Normalize();
            ValidateAsset(parsedAsset, report);
            return report;
        }

        public static ValidationReport Validate(SceneSeedAsset asset)
        {
            var report = new ValidationReport();
            if (asset == null)
            {
                report.AddError("V-00", "SceneSeedAsset is null.");
                return report;
            }
            asset.Normalize();
            ValidateAsset(asset, report);
            return report;
        }

        private static void CheckForbiddenProperties(JToken token, ValidationReport report)
        {
            if (token == null) return;
            if (token is JObject obj)
            {
                foreach (var prop in obj.Properties())
                {
                    string name = prop.Name.ToLower();
                    if (name.Contains("payload") || name.Contains("relationmutation") || name.Contains("csharp_code") || name == "code")
                    {
                        report.AddError("V-00", $"Forbidden field '{prop.Name}' detected in JSON.");
                    }
                    CheckForbiddenProperties(prop.Value, report);
                }
            }
            else if (token is JArray arr)
            {
                foreach (var item in arr)
                {
                    CheckForbiddenProperties(item, report);
                }
            }
        }

        private static void CheckMissingZInJson(JToken token, ValidationReport report)
        {
            if (token == null) return;
            var nodes = token["nodes"];
            if (nodes is JArray array)
            {
                foreach (var item in array)
                {
                    var pos = item["position"];
                    if (pos != null && pos is JObject posObj)
                    {
                        if (posObj["z"] == null)
                        {
                            string nodeId = item["node_id"]?.ToString() ?? "unknown";
                            report.AddWarning("V-07", $"Node '{nodeId}' position is missing 'z'. Defaulting to 0.");
                        }
                    }
                }
            }
        }

        public static Dictionary<string, ExpandedNode> ExpandNodes(SceneSeedAsset asset)
        {
            var registry = BuildDefaultRegistry(asset);
            return ExpandNodes(asset, registry);
        }

        public static Dictionary<string, ExpandedNode> ExpandNodes(SceneSeedAsset asset, IDesignConfigRegistry registry)
        {
            var expanded = new Dictionary<string, ExpandedNode>(StringComparer.OrdinalIgnoreCase);
            if (asset == null || asset.nodes == null || registry == null) return expanded;

            foreach (var node in asset.nodes)
            {
                if (string.IsNullOrEmpty(node.node_id)) continue;
                var enode = registry.Templates.Merge(node.template_id, node);
                expanded[enode.node_id] = enode;
            }

            return expanded;
        }

        public static Dictionary<string, ExpandedNode> ExpandNodes(SceneSeedAsset asset, ITemplateRegistry registry)
        {
            if (asset == null) return new Dictionary<string, ExpandedNode>(StringComparer.OrdinalIgnoreCase);

            var tagWhitelist = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "tag_pickable", "tag_consumable", "tag_bed", "tag_tool", "tag_usable",
                "tag_attackable", "tag_talkable", "tag_container", "tag_location", "tag_resource",
                "tag_food", "tag_weapon", "tag_furniture", "tag_key", "tag_fire", "tag_medicine",
                "tag_structure", "tag_equippable", "character", "tag_metal_product"
            };

            var propDefs = new List<PropDefinition>
            {
                new PropDefinition { Key = "hp", Kind = PropKind.Numeric, AllowedNodeTypes = new List<string> { "Character", "Object" }, NumericMin = 0f, NumericMax = 200f },
                new PropDefinition { Key = "comfort", Kind = PropKind.Numeric, AllowedNodeTypes = new List<string> { "Object", "Location" }, NumericMin = 0f, NumericMax = 100f },
                new PropDefinition { Key = "durability", Kind = PropKind.Numeric, AllowedNodeTypes = new List<string> { "Object" }, NumericMin = 0f, NumericMax = 100f },
                new PropDefinition { Key = "max_durability", Kind = PropKind.Numeric, AllowedNodeTypes = new List<string> { "Object" }, NumericMin = 0f, NumericMax = 500f },
                new PropDefinition { Key = "amount", Kind = PropKind.Numeric, AllowedNodeTypes = new List<string> { "Object" }, NumericMin = 0f, NumericMax = 999f },
                new PropDefinition { Key = "hunger", Kind = PropKind.Numeric, AllowedNodeTypes = new List<string> { "Character" }, NumericMin = 0f, NumericMax = 100f },
                new PropDefinition { Key = "name", Kind = PropKind.String, AllowedNodeTypes = new List<string> { "Character", "Object", "Location" } },
                new PropDefinition { Key = "prefab_path", Kind = PropKind.String, AllowedNodeTypes = new List<string> { "Character", "Object", "Location" } },
                new PropDefinition { Key = "equipped_item", Kind = PropKind.String, AllowedNodeTypes = new List<string> { "Character" } },
                new PropDefinition { Key = "carry_capacity", Kind = PropKind.Numeric, AllowedNodeTypes = new List<string> { "Character" }, NumericMin = 0f, NumericMax = 99f },
                new PropDefinition { Key = "stamina", Kind = PropKind.Numeric, AllowedNodeTypes = new List<string> { "Character" }, NumericMin = 0f, NumericMax = 100f },
                new PropDefinition { Key = "wetness", Kind = PropKind.Numeric, AllowedNodeTypes = new List<string> { "Character" }, NumericMin = 0f, NumericMax = 100f },
                new PropDefinition { Key = "npc_type", Kind = PropKind.String, AllowedNodeTypes = new List<string> { "Character" } },
                new PropDefinition { Key = "loc_id", Kind = PropKind.String, AllowedNodeTypes = new List<string> { "Character", "Object" } },
                new PropDefinition { Key = "x", Kind = PropKind.Numeric, AllowedNodeTypes = new List<string> { "All" } },
                new PropDefinition { Key = "y", Kind = PropKind.Numeric, AllowedNodeTypes = new List<string> { "All" } },
                new PropDefinition { Key = "z", Kind = PropKind.Numeric, AllowedNodeTypes = new List<string> { "All" } },
                new PropDefinition { Key = "nutrition", Kind = PropKind.Numeric, AllowedNodeTypes = new List<string> { "Object", "Item" } }
            };

            var tagsReg = new TagRegistry(tagWhitelist);
            var schemaReg = new SchemaRegistry(propDefs);
            var wrappedTemplates = new WrappedTemplateRegistry(registry);

            var designRegistry = new DesignConfigRegistry(tagsReg, schemaReg, wrappedTemplates);
            return ExpandNodes(asset, designRegistry);
        }

        private class WrappedTemplateRegistry : IDesignTemplateRegistry
        {
            private readonly ITemplateRegistry _oldRegistry;

            public WrappedTemplateRegistry(ITemplateRegistry oldRegistry)
            {
                _oldRegistry = oldRegistry;
            }

            public TemplateBase Get(string templateId)
            {
                if (_oldRegistry == null) return null;
                _oldRegistry.TryGetTemplate(templateId, out var template);
                return template;
            }

            public ExpandedNode Merge(string templateId, SceneSeedNode node)
            {
                if (node == null) return null;
                var template = Get(templateId);
                var singleList = template != null ? new List<TemplateBase> { template } : new List<TemplateBase>();
                var tempRegistry = new TemplateRegistry(singleList);
                return tempRegistry.Merge(templateId, node);
            }
        }

        private static void ValidateAsset(SceneSeedAsset asset, ValidationReport report)
        {
            var registry = BuildDefaultRegistry(asset);
            ValidateAsset(asset, registry, report);
        }

        private static void ValidateAsset(SceneSeedAsset asset, IDesignConfigRegistry registry, ValidationReport report)
        {
            if (string.IsNullOrEmpty(asset.schema_version))
            {
                report.AddError("V-00", "Top-level 'schema_version' is missing or empty.");
            }
            if (string.IsNullOrEmpty(asset.scene_id))
            {
                report.AddError("V-00", "Top-level 'scene_id' is missing or empty.");
            }

            var nodeIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // Validate templates in the asset itself
            var templates = new List<TemplateBase>();
            if (asset.object_templates != null) templates.AddRange(asset.object_templates);
            if (asset.character_templates != null) templates.AddRange(asset.character_templates);
            if (asset.location_templates != null) templates.AddRange(asset.location_templates);
            if (asset.structure_templates != null) templates.AddRange(asset.structure_templates);

            foreach (var template in templates)
            {
                if (template == null) continue;
                string tNodeType = "Object";
                if (template is CharacterTemplate) tNodeType = "Character";
                else if (template is LocationTemplate) tNodeType = "Location";
                else if (template is StructureTemplate) tNodeType = "Structure";

                if (template.tags != null)
                {
                    foreach (var tag in template.tags)
                    {
                        if (registry.Tags.IsForbidden(tag))
                        {
                            report.AddError("V-23", $"Template '{template.template_id}' contains forbidden ability tag '{tag}'.");
                        }
                        else if (!registry.Tags.IsValidTag(tag))
                        {
                            report.AddError("V-11", $"Template '{template.template_id}' contains unregistered tag '{tag}'.");
                        }
                    }
                }
                if (template.numeric_props != null)
                {
                    foreach (var key in template.numeric_props.Keys)
                    {
                        if (!registry.Schema.IsApplicable(key, tNodeType, PropKind.Numeric))
                        {
                            report.AddError("V-24", $"Template '{template.template_id}' contains illegal property '{key}'.");
                        }
                    }
                }
                if (template.string_props != null)
                {
                    foreach (var key in template.string_props.Keys)
                    {
                        if (!registry.Schema.IsApplicable(key, tNodeType, PropKind.String))
                        {
                            report.AddError("V-24", $"Template '{template.template_id}' contains illegal property '{key}'.");
                        }
                    }
                }
            }

            // V-01 node_id 全局唯一 & V-21 & V-22 & V-24
            if (asset.nodes != null)
            {
                foreach (var node in asset.nodes)
                {
                    if (string.IsNullOrEmpty(node.node_id))
                    {
                        report.AddError("V-01", "Node contains empty node_id.");
                        continue;
                    }

                    if (!nodeIds.Add(node.node_id))
                    {
                        report.AddError("V-01", $"node_id '{node.node_id}' is not unique globally.");
                    }

                    if (!string.IsNullOrEmpty(node.template_id))
                    {
                        var template = registry.Templates.Get(node.template_id);
                        if (template == null)
                        {
                            report.AddError("V-21", $"Node '{node.node_id}' specifies unregistered template_id '{node.template_id}'.");
                        }
                        else
                        {
                            // V-22 template type matches node type exactly (only Structure maps to Structure or Object)
                            if (!string.IsNullOrEmpty(node.node_type))
                            {
                                bool typeMatches = false;
                                if (template is CharacterTemplate && string.Equals(node.node_type, "Character", StringComparison.OrdinalIgnoreCase))
                                {
                                    typeMatches = true;
                                }
                                else if (template is LocationTemplate && string.Equals(node.node_type, "Location", StringComparison.OrdinalIgnoreCase))
                                {
                                    typeMatches = true;
                                }
                                else if (template is StructureTemplate &&
                                    (string.Equals(node.node_type, "Structure", StringComparison.OrdinalIgnoreCase) ||
                                     string.Equals(node.node_type, "Object", StringComparison.OrdinalIgnoreCase)))
                                {
                                    typeMatches = true;
                                }
                                else if (template is ObjectTemplate && string.Equals(node.node_type, "Object", StringComparison.OrdinalIgnoreCase))
                                {
                                    typeMatches = true;
                                }

                                if (!typeMatches)
                                {
                                    report.AddError("V-22", $"Node '{node.node_id}' type '{node.node_type}' mismatches with template type.");
                                }
                            }
                        }
                    }

                    // V-24: Property schema key applicability (IsApplicable)
                    string resolvedNodeType = node.node_type;
                    if (string.IsNullOrEmpty(resolvedNodeType) && !string.IsNullOrEmpty(node.template_id))
                    {
                        var tpl = registry.Templates.Get(node.template_id);
                        if (tpl != null)
                        {
                            if (tpl is CharacterTemplate) resolvedNodeType = "Character";
                            else if (tpl is LocationTemplate) resolvedNodeType = "Location";
                            else if (tpl is StructureTemplate) resolvedNodeType = "Structure";
                            else if (tpl is ObjectTemplate) resolvedNodeType = "Object";
                        }
                    }
                    if (string.IsNullOrEmpty(resolvedNodeType))
                    {
                        resolvedNodeType = "Object"; // Default fallback
                    }

                    if (node.numeric_props != null)
                    {
                        foreach (var key in node.numeric_props.Keys)
                        {
                            if (!registry.Schema.IsApplicable(key, resolvedNodeType, PropKind.Numeric))
                            {
                                report.AddError("V-24", $"Node '{node.node_id}' contains illegal property '{key}' for type '{resolvedNodeType}'.");
                            }
                        }
                    }
                    if (node.string_props != null)
                    {
                        foreach (var key in node.string_props.Keys)
                        {
                            if (!registry.Schema.IsApplicable(key, resolvedNodeType, PropKind.String))
                            {
                                report.AddError("V-24", $"Node '{node.node_id}' contains illegal property '{key}' for type '{resolvedNodeType}'.");
                            }
                        }
                    }
                    if (node.overrides != null)
                    {
                        if (node.overrides.numeric_props != null)
                        {
                            foreach (var key in node.overrides.numeric_props.Keys)
                            {
                                if (!registry.Schema.IsApplicable(key, resolvedNodeType, PropKind.Numeric))
                                {
                                    report.AddError("V-24", $"Node '{node.node_id}' overrides contain illegal property '{key}' for type '{resolvedNodeType}'.");
                                }
                            }
                        }
                        if (node.overrides.string_props != null)
                        {
                            foreach (var key in node.overrides.string_props.Keys)
                            {
                                if (!registry.Schema.IsApplicable(key, resolvedNodeType, PropKind.String))
                                {
                                    report.AddError("V-24", $"Node '{node.node_id}' overrides contain illegal property '{key}' for type '{resolvedNodeType}'.");
                                }
                            }
                        }
                    }
                }
            }

            // V-02 Edge 的 from/to 必须存在于 nodes
            if (asset.edges != null)
            {
                foreach (var edge in asset.edges)
                {
                    if (string.IsNullOrEmpty(edge.from) || !nodeIds.Contains(edge.from))
                    {
                        report.AddError("V-02", $"Edge source '{edge.from}' does not exist in nodes.");
                    }
                    if (string.IsNullOrEmpty(edge.to) || !nodeIds.Contains(edge.to))
                    {
                        report.AddError("V-02", $"Edge target '{edge.to}' does not exist in nodes.");
                    }
                }
            }

            // Perform expansion using the registry's Template Registry Merge
            var expandedNodes = new Dictionary<string, ExpandedNode>(StringComparer.OrdinalIgnoreCase);
            if (asset.nodes != null)
            {
                foreach (var node in asset.nodes)
                {
                    if (string.IsNullOrEmpty(node.node_id)) continue;
                    var enode = registry.Templates.Merge(node.template_id, node);
                    expandedNodes[enode.node_id] = enode;
                }
            }

            var allowedTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "Structure", "Location", "Object", "Item", "Character", "Resource", "Config"
            };
            var allowedStates = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "available", "held", "equipped", "consumed", "broken", "locked", "open", "closed", "occupied", "burning", "depleted"
            };

            foreach (var enode in expandedNodes.Values)
            {
                // V-03 node_type 必须在允许枚举内 (Structure mapped to Object + tag_structure)
                if (string.IsNullOrEmpty(enode.node_type) || !allowedTypes.Contains(enode.node_type))
                {
                    report.AddError("V-03", $"Node '{enode.node_id}' has invalid node_type '{enode.node_type}'.");
                }

                // Tags processing (V-10 & V-11)
                foreach (var tag in enode.tags)
                {
                    if (registry.Tags.IsForbidden(tag))
                    {
                        report.AddError("V-10", $"Node '{enode.node_id}' contains forbidden ability tag '{tag}'.");
                    }
                    else if (!registry.Tags.IsValidTag(tag))
                    {
                        report.AddError("V-11", $"Node '{enode.node_id}' contains unregistered tag '{tag}'.");
                    }

                    // V-17 tag_sleepable 已废弃
                    if (string.Equals(tag, "tag_sleepable", StringComparison.OrdinalIgnoreCase))
                    {
                        report.AddWarning("V-17", $"Node '{enode.node_id}' has deprecated tag 'tag_sleepable'. Use 'tag_bed'.");
                    }
                }

                // V-08 prefab_id 解析规则（Config = 纯数据节点，不要求 prefab）
                bool hasPrefab = !string.IsNullOrEmpty(enode.prefab_id);
                bool isConfigNode = string.Equals(enode.node_type, "Config", StringComparison.OrdinalIgnoreCase);
                if (!isConfigNode &&
                    (string.Equals(enode.node_type, "Structure", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(enode.node_type, "Object", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(enode.node_type, "Item", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(enode.node_type, "Character", StringComparison.OrdinalIgnoreCase)))
                {
                    if (!hasPrefab)
                    {
                        report.AddError("V-08", $"Node '{enode.node_id}' of type '{enode.node_type}' is missing 'prefab_id'.");
                    }
                }
                else if (string.Equals(enode.node_type, "Location", StringComparison.OrdinalIgnoreCase))
                {
                    if (!hasPrefab)
                    {
                        report.AddWarning("V-08", $"Location node '{enode.node_id}' is missing 'prefab_id'.");
                    }
                }

                if (hasPrefab && !isConfigNode)
                {
                    if (!PrefabRegistry.TryResolve(enode.prefab_id, out _))
                    {
                        report.AddError("V-08", $"Node '{enode.node_id}' specifies unregistered prefab_id '{enode.prefab_id}'.");
                    }
                }

                // V-09 Character 必须有 numeric_props.hp 且 > 0
                if (string.Equals(enode.node_type, "Character", StringComparison.OrdinalIgnoreCase))
                {
                    if (!enode.numeric_props.TryGetValue("hp", out float hpVal))
                    {
                        report.AddError("V-09", $"Character '{enode.node_id}' is missing 'hp' property.");
                    }
                    else if (hpVal <= 0f)
                    {
                        report.AddError("V-09", $"Character '{enode.node_id}' has hp <= 0 ({hpVal}).");
                    }
                }

                // V-10 Character 必须有 located_in 边或 string_props.loc_id
                if (string.Equals(enode.node_type, "Character", StringComparison.OrdinalIgnoreCase))
                {
                    bool hasLocEdge = false;
                    if (asset.edges != null)
                    {
                        foreach (var edge in asset.edges)
                        {
                            if (string.Equals(edge.from, enode.node_id, StringComparison.OrdinalIgnoreCase) &&
                                string.Equals(edge.relation, "located_in", StringComparison.OrdinalIgnoreCase))
                            {
                                hasLocEdge = true;
                                break;
                            }
                        }
                    }
                    bool hasLocProp = enode.string_props.TryGetValue("loc_id", out string locId) && !string.IsNullOrEmpty(locId);
                    if (!hasLocEdge && !hasLocProp)
                    {
                        report.AddError("V-10", $"Character '{enode.node_id}' is missing located_in edge or loc_id string property.");
                    }
                }

                // V-11 tag_food / tag_consumable 必须有 nutrition
                if (enode.tags.Contains("tag_food") || enode.tags.Contains("tag_consumable"))
                {
                    if (!enode.numeric_props.ContainsKey("nutrition"))
                    {
                        report.AddError("V-11", $"Node '{enode.node_id}' has food/consumable tag but is missing 'nutrition' property.");
                    }
                }

                // V-12 tag_bed 必须有 comfort
                if (enode.tags.Contains("tag_bed"))
                {
                    if (!enode.numeric_props.ContainsKey("comfort"))
                    {
                        report.AddError("V-12", $"Node '{enode.node_id}' has tag_bed but is missing 'comfort' property.");
                    }
                }

                // V-13 同一节点不能同时 held_by 和 located_in (检查 edge 与 string_props)
                bool hasHeld = false;
                bool hasLocated = false;
                if (asset.edges != null)
                {
                    foreach (var edge in asset.edges)
                    {
                        if (string.Equals(edge.from, enode.node_id, StringComparison.OrdinalIgnoreCase))
                        {
                            if (string.Equals(edge.relation, "held_by", StringComparison.OrdinalIgnoreCase)) hasHeld = true;
                            if (string.Equals(edge.relation, "located_in", StringComparison.OrdinalIgnoreCase)) hasLocated = true;
                        }
                    }
                }
                if (enode.string_props.TryGetValue("held_by", out string heldVal) && !string.IsNullOrEmpty(heldVal)) hasHeld = true;
                if (enode.string_props.TryGetValue("loc_id", out string locVal) && !string.IsNullOrEmpty(locVal)) hasLocated = true;

                if (hasHeld && hasLocated)
                {
                    report.AddError("V-13", $"Node '{enode.node_id}' cannot have both held_by and located_in states.");
                }

                // V-15 state 值必须在状态枚举内
                if (enode.string_props.TryGetValue("state", out string stateVal))
                {
                    if (!allowedStates.Contains(stateVal))
                    {
                        report.AddError("V-15", $"Node '{enode.node_id}' has invalid state '{stateVal}'.");
                    }
                }

                // V-18 Structure 不得有 tag_pickable / tag_consumable
                if (string.Equals(enode.node_type, "Structure", StringComparison.OrdinalIgnoreCase))
                {
                    if (enode.tags.Contains("tag_pickable"))
                    {
                        report.AddError("V-18", $"Structure '{enode.node_id}' cannot have 'tag_pickable' tag.");
                    }
                    if (enode.tags.Contains("tag_consumable"))
                    {
                        report.AddError("V-18", $"Structure '{enode.node_id}' cannot have 'tag_consumable' tag.");
                    }
                }

                // V-14/V-25/V-26: Schema Registry Validation
                // Required property validation (V-25)
                if (registry.Schema is SchemaRegistry schemaReg)
                {
                    foreach (var req in schemaReg.GetRequiredFields(enode.node_type, PropKind.Numeric))
                    {
                        if (!enode.numeric_props.ContainsKey(req.Key))
                        {
                            report.AddError("V-25", $"Node '{enode.node_id}' is missing required numeric property '{req.Key}' for type '{enode.node_type}'.");
                        }
                    }
                    foreach (var req in schemaReg.GetRequiredFields(enode.node_type, PropKind.String))
                    {
                        if (!enode.string_props.ContainsKey(req.Key))
                        {
                            report.AddError("V-25", $"Node '{enode.node_id}' is missing required string property '{req.Key}' for type '{enode.node_type}'.");
                        }
                    }
                }

                // Property bounds validation (V-26)
                foreach (var kvp in enode.numeric_props)
                {
                    var def = registry.Schema.GetNumericDef(kvp.Key);
                    if (def != null)
                    {
                        if (kvp.Value < def.NumericMin || kvp.Value > def.NumericMax)
                        {
                            report.AddError("V-26", $"Node '{enode.node_id}' property '{kvp.Key}' value {kvp.Value} exceeds bounds [{def.NumericMin}, {def.NumericMax}].");
                        }
                    }
                }
            }

            // V-14 每个 Structure 必须有 contains 边指向 Location
            if (asset.nodes != null)
            {
                foreach (var node in asset.nodes)
                {
                    if (string.Equals(node.node_type, "Structure", StringComparison.OrdinalIgnoreCase))
                    {
                        bool hasContainsLoc = false;
                        if (asset.edges != null)
                        {
                            foreach (var edge in asset.edges)
                            {
                                if (string.Equals(edge.from, node.node_id, StringComparison.OrdinalIgnoreCase) &&
                                    string.Equals(edge.relation, "contains", StringComparison.OrdinalIgnoreCase))
                                {
                                    if (expandedNodes.TryGetValue(edge.to, out var target))
                                    {
                                        if (string.Equals(target.node_type, "Location", StringComparison.OrdinalIgnoreCase))
                                        {
                                            hasContainsLoc = true;
                                            break;
                                        }
                                    }
                                }
                            }
                        }
                        if (!hasContainsLoc)
                        {
                            report.AddError("V-14", $"Structure '{node.node_id}' is missing a 'contains' edge to a Location.");
                        }
                    }
                }
            }

            // V-16 held_by / occupied_by / reserved_by 初始边存在时 Warning
            // V-19 connected_to 只能连接 Location -> Location
            // V-20 located_in 的目标必须是 Location
            if (asset.edges != null)
            {
                foreach (var edge in asset.edges)
                {
                    string rel = edge.relation?.ToLower();
                    if (rel == "held_by" || rel == "occupied_by" || rel == "reserved_by")
                    {
                        report.AddWarning("V-16", $"Edge '{edge.relation}' is an initial possession edge, which is deprecated in P0.");
                    }

                    if (string.Equals(edge.relation, "connected_to", StringComparison.OrdinalIgnoreCase))
                    {
                        if (expandedNodes.TryGetValue(edge.from, out var fNode) && expandedNodes.TryGetValue(edge.to, out var tNode))
                        {
                            if (!string.Equals(fNode.node_type, "Location", StringComparison.OrdinalIgnoreCase) ||
                                !string.Equals(tNode.node_type, "Location", StringComparison.OrdinalIgnoreCase))
                            {
                                report.AddError("V-19", $"Edge 'connected_to' from '{edge.from}' to '{edge.to}' must connect Location to Location.");
                            }
                        }
                    }

                    if (string.Equals(edge.relation, "located_in", StringComparison.OrdinalIgnoreCase))
                    {
                        if (expandedNodes.TryGetValue(edge.to, out var tNode))
                        {
                            if (!string.Equals(tNode.node_type, "Location", StringComparison.OrdinalIgnoreCase))
                            {
                                report.AddError("V-20", $"Edge 'located_in' points to '{edge.to}', which is not a Location.");
                            }
                        }
                    }
                }
            }
        }

        public static ValidationReport Validate(string json, IDesignConfigRegistry registry, out SceneSeedAsset parsedAsset)
        {
            var report = new ValidationReport();
            parsedAsset = null;
            if (string.IsNullOrEmpty(json))
            {
                report.AddError("V-00", "JSON is null or empty.");
                return report;
            }

            try
            {
                var token = JToken.Parse(json);
                CheckForbiddenProperties(token, report);
                CheckMissingZInJson(token, report);
                ValidateJsonTypes(token, report);
            }
            catch (Exception ex)
            {
                report.AddError("V-00", $"JSON parsing exception: {ex.Message}");
                return report;
            }

            try
            {
                parsedAsset = Newtonsoft.Json.JsonConvert.DeserializeObject<SceneSeedAsset>(json);
            }
            catch (Exception ex)
            {
                report.AddError("V-00", $"JSON deserialization exception: {ex.Message}");
                return report;
            }

            if (parsedAsset == null)
            {
                report.AddError("V-00", "Parsed SceneSeedAsset is null.");
                return report;
            }

            parsedAsset.Normalize();
            ValidateAsset(parsedAsset, registry, report);
            return report;
        }

        public static ValidationReport Validate(SceneSeedAsset asset, IDesignConfigRegistry registry)
        {
            var report = new ValidationReport();
            if (asset == null)
            {
                report.AddError("V-00", "SceneSeedAsset is null.");
                return report;
            }
            asset.Normalize();
            ValidateAsset(asset, registry, report);
            return report;
        }

        public static IDesignConfigRegistry BuildDefaultRegistry(SceneSeedAsset asset)
        {
            // M2：唯一白名单副本在 PlayBaselineDesignConfig；此处仅委托。
            return PlayBaselineDesignConfig.Create(asset);
        }

        private static void ValidateJsonTypes(JToken token, ValidationReport report)
        {
            if (token == null) return;
            var nodes = token["nodes"];
            if (nodes is JArray nodeArray)
            {
                foreach (var node in nodeArray)
                {
                    ValidatePropsToken(node["numeric_props"], "numeric_props", JTokenType.Float, JTokenType.Integer, report);
                    ValidatePropsToken(node["num_props"], "num_props", JTokenType.Float, JTokenType.Integer, report);
                    ValidatePropsToken(node["string_props"], "string_props", JTokenType.String, JTokenType.Null, report);
                    ValidatePropsToken(node["str_props"], "str_props", JTokenType.String, JTokenType.Null, report);

                    var overrides = node["overrides"];
                    if (overrides != null)
                    {
                        ValidatePropsToken(overrides["numeric_props"], "overrides.numeric_props", JTokenType.Float, JTokenType.Integer, report);
                        ValidatePropsToken(overrides["num_props"], "overrides.num_props", JTokenType.Float, JTokenType.Integer, report);
                        ValidatePropsToken(overrides["string_props"], "overrides.string_props", JTokenType.String, JTokenType.Null, report);
                        ValidatePropsToken(overrides["str_props"], "overrides.str_props", JTokenType.String, JTokenType.Null, report);
                    }
                }
            }

            var templates = new[] { "object_templates", "character_templates", "location_templates", "structure_templates" };
            foreach (var tName in templates)
            {
                var tList = token[tName];
                if (tList is JArray tArray)
                {
                    foreach (var t in tArray)
                    {
                        ValidatePropsToken(t["numeric_props"], $"{tName}.numeric_props", JTokenType.Float, JTokenType.Integer, report);
                        ValidatePropsToken(t["num_props"], $"{tName}.num_props", JTokenType.Float, JTokenType.Integer, report);
                        ValidatePropsToken(t["string_props"], $"{tName}.string_props", JTokenType.String, JTokenType.Null, report);
                        ValidatePropsToken(t["str_props"], $"{tName}.str_props", JTokenType.String, JTokenType.Null, report);
                    }
                }
            }
        }

        private static void ValidatePropsToken(JToken propsToken, string path, JTokenType expectedType1, JTokenType expectedType2, ValidationReport report)
        {
            if (propsToken == null || !(propsToken is JObject obj)) return;
            foreach (var prop in obj.Properties())
            {
                var val = prop.Value;
                if (val.Type != JTokenType.Null && val.Type != expectedType1 && val.Type != expectedType2)
                {
                    if (expectedType1 == JTokenType.Float && (val.Type == JTokenType.Float || val.Type == JTokenType.Integer))
                    {
                        continue;
                    }
                    if (expectedType1 == JTokenType.String && val.Type == JTokenType.String)
                    {
                        continue;
                    }
                    report.AddError("V-24", $"Property value of '{path}.{prop.Name}' has invalid type: expected {expectedType1}, got {val.Type}.");
                }
            }
        }
    }
}
