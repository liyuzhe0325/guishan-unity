using System;
using System.Collections.Generic;

namespace Guishan.Brain.SceneSeed
{
    /// <summary>
    /// M2 named customs pack for PlayBaseline (DEC-067).
    /// Tags/schema are the design whitelist; templates come from the seed asset when present.
    /// </summary>
    public static class PlayBaselineDesignConfig
    {
        public static readonly string PackId = "PlayBaselineDesignConfig";

        public static IDesignConfigRegistry Create(SceneSeedAsset asset)
        {
            var tagsReg = new TagRegistry(CreateTagWhitelist());
            var schemaReg = new SchemaRegistry(CreatePropDefinitions());
            var templatesReg = new TemplateRegistry(CollectTemplates(asset));
            return new DesignConfigRegistry(tagsReg, schemaReg, templatesReg);
        }

        /// <summary>
        /// Rebuild registry using an already-loaded tags/schema customs core + seed templates.
        /// </summary>
        public static IDesignConfigRegistry ComposeWithAssetTemplates(
            IDesignConfigRegistry customsCore,
            SceneSeedAsset asset)
        {
            if (customsCore == null)
            {
                return Create(asset);
            }

            var templates = CollectTemplates(asset);
            if (templates.Count == 0)
            {
                return customsCore;
            }

            return new DesignConfigRegistry(
                customsCore.Tags,
                customsCore.Schema,
                new TemplateRegistry(templates));
        }

        public static IReadOnlyList<string> CreateTagWhitelist()
        {
            return new List<string>
            {
                "tag_pickable", "tag_consumable", "tag_bed", "tag_tool", "tag_usable",
                "tag_attackable", "tag_talkable", "tag_container", "tag_location", "tag_resource",
                "tag_food", "tag_weapon", "tag_furniture", "tag_key", "tag_fire", "tag_medicine",
                "tag_structure", "tag_equippable", "character", "tag_metal_product"
            };
        }

        public static List<PropDefinition> CreatePropDefinitions()
        {
            return new List<PropDefinition>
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
                new PropDefinition { Key = "nutrition", Kind = PropKind.Numeric, AllowedNodeTypes = new List<string> { "Object", "Item" } },
                // M6 S2 · world_rules_config (Config node)
                new PropDefinition { Key = "default_hunger_rate", Kind = PropKind.Numeric, AllowedNodeTypes = new List<string> { "Config" }, NumericMin = 0f, NumericMax = 100f },
                new PropDefinition { Key = "default_stamina_rate", Kind = PropKind.Numeric, AllowedNodeTypes = new List<string> { "Config" }, NumericMin = -100f, NumericMax = 100f },
                new PropDefinition { Key = "default_fatigue_rate", Kind = PropKind.Numeric, AllowedNodeTypes = new List<string> { "Config" }, NumericMin = -100f, NumericMax = 100f },
                new PropDefinition { Key = "sleeping_hunger_multiplier", Kind = PropKind.Numeric, AllowedNodeTypes = new List<string> { "Config" }, NumericMin = -10f, NumericMax = 10f },
                new PropDefinition { Key = "sleeping_stamina_multiplier", Kind = PropKind.Numeric, AllowedNodeTypes = new List<string> { "Config" }, NumericMin = -10f, NumericMax = 10f },
                new PropDefinition { Key = "sleeping_fatigue_multiplier", Kind = PropKind.Numeric, AllowedNodeTypes = new List<string> { "Config" }, NumericMin = -10f, NumericMax = 10f },
                new PropDefinition { Key = "starve_damage_rate", Kind = PropKind.Numeric, AllowedNodeTypes = new List<string> { "Config" }, NumericMin = 0f, NumericMax = 100f },
                new PropDefinition { Key = "sleep_hp_protection_line", Kind = PropKind.Numeric, AllowedNodeTypes = new List<string> { "Config" }, NumericMin = 0f, NumericMax = 100f }
            };
        }

        private static List<TemplateBase> CollectTemplates(SceneSeedAsset asset)
        {
            var templates = new List<TemplateBase>();
            if (asset != null)
            {
                if (asset.object_templates != null) templates.AddRange(asset.object_templates);
                if (asset.character_templates != null) templates.AddRange(asset.character_templates);
                if (asset.location_templates != null) templates.AddRange(asset.location_templates);
                if (asset.structure_templates != null) templates.AddRange(asset.structure_templates);
            }

            foreach (ObjectTemplate builtin in CreateBuiltinFormalObjectTemplates())
            {
                bool exists = false;
                for (int i = 0; i < templates.Count; i++)
                {
                    if (string.Equals(templates[i].template_id, builtin.template_id, StringComparison.OrdinalIgnoreCase))
                    {
                        exists = true;
                        break;
                    }
                }

                if (!exists)
                    templates.Add(builtin);
            }

            return templates;
        }

        /// <summary>C8：≥1 组 Hybrid ItemTemplate 与 DesignConfig 同 id 正式合流（PlayBaseline 内置）。</summary>
        public static List<ObjectTemplate> CreateBuiltinFormalObjectTemplates()
        {
            return new List<ObjectTemplate>
            {
                new ObjectTemplate
                {
                    template_id = "iron_ingot",
                    tags = new List<string> { "tag_metal_product", "tag_pickable" },
                    numeric_props = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase)
                    {
                        { "hp", 100f },
                        { "durability", 80f }
                    },
                    string_props = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                    {
                        { "name", "Iron Ingot" }
                    }
                }
            };
        }
    }
}
