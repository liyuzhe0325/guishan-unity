using System;
using System.Collections.Generic;

namespace Guishan.Brain.Planning.Config
{
    [Serializable]
    public class RawNPCTypeConfig
    {
        public string npc_type;
        public List<string> available_action_categories = new List<string>();
        public List<string> cost_keys = new List<string>();
        public List<float> cost_values = new List<float>();
        public List<string> preferred_actions = new List<string>();
        public List<string> avoided_actions = new List<string>();
        public int max_plan_length = 8;
        public float replan_cooldown = 3.0f;
        public int search_depth_limit = 10;
        public int search_breadth_limit = 5;
    }

    public class NPCTypeConfig
    {
        public string NpcType;
        public HashSet<string> AvailableCategories = new HashSet<string>();

        // 缓存动作的修饰符
        public readonly Dictionary<string, float> CostModifiers = new Dictionary<string, float>();

        public HashSet<string> PreferredActions = new HashSet<string>();
        public HashSet<string> AvoidedActions = new HashSet<string>();

        public int MaxPlanLength = 8;
        public float ReplanCooldown = 3.0f;
        public int SearchDepthLimit = 10;
        public int SearchBreadthLimit = 5;

        // 扁平的动作成本快速数组，供 A* 搜索时 $O(1)$ 读取，消除哈希碰撞
        private float[] cachedActionCosts;

        public void BuildCostCache()
        {
            var allActions = ActionLibrary.GetAllActions();
            int maxId = 0;
            foreach (var act in allActions)
            {
                maxId = Math.Max(maxId, act.IntId);
            }

            cachedActionCosts = new float[maxId + 1];
            foreach (var act in allActions)
            {
                float cost = act.BaseCost;
                if (CostModifiers.TryGetValue(act.ActionId, out var modifier))
                {
                    cost *= modifier;
                }

                // 偏好动作成本乘 0.8
                if (PreferredActions.Contains(act.ActionId))
                {
                    cost *= 0.8f;
                }

                // 避让动作成本乘 1.5
                if (AvoidedActions.Contains(act.ActionId))
                {
                    cost *= 1.5f;
                }

                cachedActionCosts[act.IntId] = cost;
            }
        }

        public float GetCachedCost(int actionIntId)
        {
            if (cachedActionCosts == null || actionIntId < 0 || actionIntId >= cachedActionCosts.Length)
            {
                return 9999f; // 不可用
            }
            return cachedActionCosts[actionIntId];
        }

        public float GetCostModifier(string actionId)
        {
            return CostModifiers.TryGetValue(actionId, out var val) ? val : 1.0f;
        }
    }

    /// <summary>
    /// 全局 NPC 规划类型管理库
    /// </summary>
    public static class NPCTypeConfigs
    {
        private static readonly Dictionary<string, NPCTypeConfig> configs = new Dictionary<string, NPCTypeConfig>();

        public static void Initialize(List<RawNPCTypeConfig> rawList)
        {
            configs.Clear();
            foreach (var raw in rawList)
            {
                var conf = new NPCTypeConfig
                {
                    NpcType = raw.npc_type,
                    MaxPlanLength = raw.max_plan_length,
                    ReplanCooldown = raw.replan_cooldown,
                    SearchDepthLimit = raw.search_depth_limit,
                    SearchBreadthLimit = raw.search_breadth_limit
                };

                if (raw.available_action_categories != null)
                {
                    foreach (var c in raw.available_action_categories) conf.AvailableCategories.Add(c);
                }

                for (int i = 0; i < raw.cost_keys.Count; i++)
                {
                    conf.CostModifiers[raw.cost_keys[i]] = raw.cost_values[i];
                }

                if (raw.preferred_actions != null)
                {
                    foreach (var a in raw.preferred_actions) conf.PreferredActions.Add(a);
                }

                if (raw.avoided_actions != null)
                {
                    foreach (var a in raw.avoided_actions) conf.AvoidedActions.Add(a);
                }

                configs[conf.NpcType] = conf;
            }

            // 初始化完所有 actions 库后，一次性缓存所有的开销表
            foreach (var conf in configs.Values)
            {
                conf.BuildCostCache();
            }
        }

        public static NPCTypeConfig GetConfig(string npcType)
        {
            return configs.TryGetValue(npcType, out var conf) ? conf : null;
        }
    }
}
