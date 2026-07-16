using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using UnityEngine;

namespace Guishan.Brain.HybridEngine
{
    [Serializable]
    public class DepletionLootConfig
    {
        public string condition_path;    // 判定路径 (如 target.temperature)
        public string op;                // 算子 (如 >)
        public float compare_value;      // 比对值 (如 1500)
        public string spawn_template;    // 生成模板
        public int count = 1;            // 数量
    }

    [Serializable]
    public class ItemTemplate
    {
        public string template_id;
        public List<string> default_tags = new List<string>();
        public float base_hp = 100f;
        public float base_temperature = 20f;
        public float base_wetness = 0f;
        public List<string> custom_keys = new List<string>();
        public List<float> custom_values = new List<float>();
        public List<DepletionLootConfig> depletion_loot = new List<DepletionLootConfig>();
    }

    // 见 ACEngine 模块头（Hybrid · 物品模板注册表）
    public static class ItemTemplateRegistry
    {
        private static readonly ConcurrentDictionary<string, ItemTemplate> _templates = new ConcurrentDictionary<string, ItemTemplate>(StringComparer.OrdinalIgnoreCase);

        public static void Initialize()
        {
            LoadDefaultTemplates();
        }

        private static void LoadDefaultTemplates()
        {
            _templates.Clear();

            // 1. 注册铁剑 template_sword
            var sword = new ItemTemplate
            {
                template_id = "iron_sword",
                default_tags = new List<string> { "tag_weapon", "tag_metal" },
                base_hp = 120f,
                base_temperature = 20f,
                base_wetness = 0f,
                custom_keys = new List<string> { "attack_power" },
                custom_values = new List<float> { 15f }
            };
            _templates[sword.template_id] = sword;

            // 2. 注册铁矿脉 template_iron_ore
            var ore = new ItemTemplate
            {
                template_id = "iron_ore",
                default_tags = new List<string> { "tag_mineral" },
                base_hp = 50f,
                base_temperature = 20f,
                base_wetness = 0f,
                custom_keys = new List<string> { "iron_yield" },
                custom_values = new List<float> { 10f },
                depletion_loot = new List<DepletionLootConfig>
                {
                    new DepletionLootConfig
                    {
                        condition_path = "target.temperature",
                        op = ">",
                        compare_value = 1500f,
                        spawn_template = "iron_ingot", // 高温熔炼出铁锭
                        count = 1
                    }
                }
            };
            _templates[ore.template_id] = ore;

            // 3. 注册树木 template_tree
            var tree = new ItemTemplate
            {
                template_id = "oak_tree",
                default_tags = new List<string> { "tag_vegetation", "tag_flammable" },
                base_hp = 80f,
                base_temperature = 20f,
                base_wetness = 10f,
                custom_keys = new List<string> { "wood_yield" },
                custom_values = new List<float> { 5f }
            };
            _templates[tree.template_id] = tree;

            // 4. 注册铁锭 iron_ingot (用于高温熔铸)
            var ingot = new ItemTemplate
            {
                template_id = "iron_ingot",
                default_tags = new List<string> { "tag_metal_product" },
                base_hp = 100f,
                base_temperature = 20f,
                base_wetness = 0f
            };
            _templates[ingot.template_id] = ingot;

            // 5. 注册残渣 remains
            var rubble = new ItemTemplate
            {
                template_id = "rubble_remains",
                default_tags = new List<string> { "tag_waste" },
                base_hp = 10f,
                base_temperature = 20f,
                base_wetness = 0f
            };
            _templates[rubble.template_id] = rubble;
        }

        public static void Register(ItemTemplate template)
        {
            if (template == null || string.IsNullOrEmpty(template.template_id)) return;
            _templates[template.template_id] = template;
        }

        public static ItemTemplate Get(string templateId)
        {
            if (string.IsNullOrEmpty(templateId)) return null;
            _templates.TryGetValue(templateId, out var template);
            return template;
        }

        /// <summary>C3 权威映射覆盖校验用；不构成第二箱户口。</summary>
        public static IReadOnlyCollection<string> GetRegisteredTemplateIds()
        {
            if (_templates.Count == 0)
                LoadDefaultTemplates();
            return new List<string>(_templates.Keys);
        }

        public static HybridEntity CreateEntity(string templateId, string entityId = null)
        {
            var template = Get(templateId);
            if (template == null) return null;

            var entity = new HybridEntity
            {
                entity_id = string.IsNullOrEmpty(entityId) ? Guid.NewGuid().ToString() : entityId,
                hp = template.base_hp,
                temperature = template.base_temperature,
                wetness = template.base_wetness,
                spawn_timestamp = TimeManager.Instance != null ? (float)TimeManager.Instance.CurrentTime.ToTotalKe() : 0f
            };

            foreach (var tag in template.default_tags)
            {
                entity.tags.Add(tag);
            }

            for (int i = 0; i < template.custom_keys.Count; i++)
            {
                if (i < template.custom_values.Count)
                {
                    entity.custom[template.custom_keys[i]] = template.custom_values[i];
                }
            }

            return entity;
        }
    }
}
