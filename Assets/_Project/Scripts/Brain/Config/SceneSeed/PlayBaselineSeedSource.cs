using System;
using System.IO;
using UnityEngine;

namespace Guishan.Brain.SceneSeed
{
    public static class PlayBaselineSeedSource
    {
        private const string RelativeSeedPath = "_Project/Seeds/play_baseline.json";

        private const string FallbackJson = @"{
  ""schema_version"": ""1.0"",
  ""scene_id"": ""play_baseline_scene"",
  ""seed_value"": 12345,
  ""nodes"": [
    {
      ""node_id"": ""loc_field"",
      ""node_type"": ""Location"",
      ""tags"": [""tag_location""],
      ""position"": { ""x"": 0.0, ""y"": 0.0, ""z"": 0.0 },
      ""prefab_id"": ""prefab_field""
    },
    {
      ""node_id"": ""loc_hut"",
      ""node_type"": ""Location"",
      ""tags"": [""tag_location""],
      ""position"": { ""x"": 15.0, ""y"": 0.0, ""z"": 0.0 },
      ""prefab_id"": ""prefab_hut""
    },
    {
      ""node_id"": ""house_hut"",
      ""node_type"": ""Object"",
      ""tags"": [""tag_furniture"", ""tag_structure""],
      ""position"": { ""x"": 15.0, ""y"": 0.5, ""z"": 0.0 },
      ""prefab_id"": ""prefab_hut""
    },
    {
      ""node_id"": ""fireplace"",
      ""node_type"": ""Object"",
      ""tags"": [""tag_fire"", ""tag_usable""],
      ""position"": { ""x"": 15.0, ""y"": 0.5, ""z"": 0.0 },
      ""prefab_id"": ""prefab_fireplace""
    },
    {
      ""node_id"": ""npc_awang"",
      ""node_type"": ""Character"",
      ""tags"": [""tag_talkable"", ""character""],
      ""numeric_props"": { ""hunger"": 65.0, ""wetness"": 25.0, ""stamina"": 100.0, ""hp"": 100.0 },
      ""string_props"": { ""npc_type"": ""villager"", ""loc_id"": ""loc_field"" },
      ""position"": { ""x"": -2.0, ""y"": 0.5, ""z"": -2.0 },
      ""prefab_id"": ""prefab_awang""
    },
    {
      ""node_id"": ""player"",
      ""node_type"": ""Character"",
      ""tags"": [],
      ""numeric_props"": { ""hp"": 100.0, ""carry_capacity"": 1.0, ""hunger"": 30.0, ""stamina"": 100.0 },
      ""position"": { ""x"": 5.0, ""y"": 0.5, ""z"": 0.0 },
      ""prefab_id"": ""prefab_player""
    },
    {
      ""node_id"": ""world_rules_config"",
      ""node_type"": ""Config"",
      ""tags"": [],
      ""numeric_props"": {
        ""default_hunger_rate"": 10.0,
        ""default_stamina_rate"": 15.0,
        ""sleeping_hunger_multiplier"": 0.5,
        ""sleeping_stamina_multiplier"": -2.0,
        ""starve_damage_rate"": 20.0,
        ""sleep_hp_protection_line"": 10.0
      }
    },
    {
      ""node_id"": ""bread"",
      ""node_type"": ""Object"",
      ""tags"": [""tag_pickable"", ""tag_food""],
      ""numeric_props"": { ""nutrition"": 10.0, ""hp"": 10.0, ""amount"": 1.0 },
      ""position"": { ""x"": 5.0, ""y"": 0.5, ""z"": 2.0 },
      ""prefab_id"": ""prefab_bread""
    },
    {
      ""node_id"": ""charm"",
      ""node_type"": ""Object"",
      ""tags"": [""tag_pickable"", ""tag_equippable""],
      ""position"": { ""x"": 6.0, ""y"": 0.5, ""z"": 1.0 },
      ""prefab_id"": ""prefab_bread""
    },
    {
      ""node_id"": ""stick"",
      ""node_type"": ""Object"",
      ""tags"": [""tag_pickable""],
      ""position"": { ""x"": 4.0, ""y"": 0.5, ""z"": 1.0 },
      ""prefab_id"": ""prefab_bread""
    },
    {
      ""node_id"": ""chest"",
      ""node_type"": ""Object"",
      ""tags"": [""tag_container""],
      ""position"": { ""x"": 5.0, ""y"": 0.5, ""z"": -1.5 },
      ""prefab_id"": ""prefab_hut""
    }
  ],
  ""edges"": [
    {
      ""from"": ""loc_field"",
      ""to"": ""loc_hut"",
      ""relation"": ""connected_to"",
      ""category"": ""topology""
    },
    {
      ""from"": ""loc_hut"",
      ""to"": ""loc_field"",
      ""relation"": ""connected_to"",
      ""category"": ""topology""
    },
    {
      ""from"": ""house_hut"",
      ""to"": ""loc_hut"",
      ""relation"": ""located_in"",
      ""category"": ""spatial""
    },
    {
      ""from"": ""fireplace"",
      ""to"": ""loc_hut"",
      ""relation"": ""located_in"",
      ""category"": ""spatial""
    },
    {
      ""from"": ""npc_awang"",
      ""to"": ""loc_field"",
      ""relation"": ""located_in"",
      ""category"": ""spatial""
    },
    {
      ""from"": ""player"",
      ""to"": ""loc_field"",
      ""relation"": ""located_in"",
      ""category"": ""spatial""
    },
    {
      ""from"": ""bread"",
      ""to"": ""loc_field"",
      ""relation"": ""located_in"",
      ""category"": ""spatial""
    },
    {
      ""from"": ""charm"",
      ""to"": ""loc_field"",
      ""relation"": ""located_in"",
      ""category"": ""spatial""
    },
    {
      ""from"": ""stick"",
      ""to"": ""loc_field"",
      ""relation"": ""located_in"",
      ""category"": ""spatial""
    },
    {
      ""from"": ""chest"",
      ""to"": ""loc_field"",
      ""relation"": ""located_in"",
      ""category"": ""spatial""
    }
  ]
}";

        public static string GetBaselineJson()
        {
            string path = GetUnitySeedPath();

            try
            {
                if (File.Exists(path))
                {
                    return File.ReadAllText(path);
                }

                Debug.LogError($"[PlayBaseline] FALLBACK: baseline seed file is missing at '{path}'. Using embedded fallback.");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[PlayBaseline] FALLBACK: failed to read baseline seed file at '{path}'. {ex.GetType().Name}: {ex.Message}. Using embedded fallback.");
            }

            return FallbackJson;
        }

        private static string GetUnitySeedPath()
        {
            return Path.Combine(Application.dataPath, RelativeSeedPath);
        }
    }
}
