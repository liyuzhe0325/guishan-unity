using System;
using System.Collections.Generic;
using Guishan.Brain.Planning.Core;

namespace Guishan.Brain.Planning.Config
{
    [Serializable]
    public class RawActionDefinition
    {
        public string action_id;
        public string display_name;
        public string category;
        public List<string> preconditions_keys = new List<string>();
        public List<bool> preconditions_values = new List<bool>();
        public List<string> effects_keys = new List<string>();
        public List<bool> effects_values = new List<bool>();
        public float base_cost;
        public float duration = 1.0f;
        public string required_skill;
        public string required_tool;
        public string required_region;
        public float corruption_exposure = 0f;
        public List<string> alternative_actions = new List<string>();
    }

    public class ActionDefinition
    {
        public string ActionId;
        public string DisplayName;
        public string Category;

        // ===== 预先计算好的二进制掩码，消除运行时 Dictionary 开销 =====
        public ulong PreValueMask;
        public ulong PreSetMask;

        public ulong EffectValueMask;
        public ulong EffectSetMask;

        public float BaseCost;
        public float Duration;
        public string RequiredSkill;
        public string RequiredTool;
        public string RequiredRegion;
        public float CorruptionExposure;
        public List<string> AlternativeActions = new List<string>();

        // 动作的整型 ID (便于快速索引)
        public int IntId;
    }

    /// <summary>
    /// 全局动作库及反向倒排索引 (全配置驱动)
    /// </summary>
    public static class ActionLibrary
    {
        private static readonly Dictionary<string, ActionDefinition> actionMap = new Dictionary<string, ActionDefinition>();

        // 🌟 倒排索引：根据 BitIndex 位映射哪些动作能满足该状态条件 (0~63)
        private static readonly List<ActionDefinition>[] invertedIndex = new List<ActionDefinition>[64];

        static ActionLibrary()
        {
            for (int i = 0; i < 64; i++)
            {
                invertedIndex[i] = new List<ActionDefinition>();
            }
        }

        public static void Initialize(List<RawActionDefinition> rawList)
        {
            actionMap.Clear();
            for (int i = 0; i < 64; i++)
            {
                invertedIndex[i].Clear();
            }

            int currentIntId = 0;
            foreach (var raw in rawList)
            {
                var def = new ActionDefinition
                {
                    ActionId = raw.action_id,
                    DisplayName = raw.display_name,
                    Category = raw.category,
                    BaseCost = raw.base_cost,
                    Duration = raw.duration,
                    RequiredSkill = raw.required_skill,
                    RequiredTool = raw.required_tool,
                    RequiredRegion = raw.required_region,
                    CorruptionExposure = raw.corruption_exposure,
                    AlternativeActions = raw.alternative_actions,
                    IntId = currentIntId++
                };

                // 解析 Preconditions 字典掩码
                Dictionary<string, bool> preDict = new Dictionary<string, bool>();
                for (int i = 0; i < raw.preconditions_keys.Count; i++)
                {
                    preDict[raw.preconditions_keys[i]] = raw.preconditions_values[i];
                }
                StateRegistry.GetMasks(preDict, out def.PreValueMask, out def.PreSetMask);

                // 解析 Effects 字典掩码
                Dictionary<string, bool> effDict = new Dictionary<string, bool>();
                for (int i = 0; i < raw.effects_keys.Count; i++)
                {
                    effDict[raw.effects_keys[i]] = raw.effects_values[i];
                }
                StateRegistry.GetMasks(effDict, out def.EffectValueMask, out def.EffectSetMask);

                actionMap[def.ActionId] = def;

                // 🌟 构建倒排索引：哪些位被该动作设置为了所需的值
                for (int bitIndex = 0; bitIndex < 64; bitIndex++)
                {
                    ulong bit = 1UL << bitIndex;
                    if ((def.EffectSetMask & bit) != 0)
                    {
                        // 动作对这个 Bit 有影响
                        invertedIndex[bitIndex].Add(def);
                    }
                }
            }
        }

        public static ActionDefinition GetAction(string actionId)
        {
            return actionMap.TryGetValue(actionId, out var def) ? def : null;
        }

        public static IEnumerable<ActionDefinition> GetAllActions()
        {
            return actionMap.Values;
        }

        /// <summary>
        /// O(1) 获取所有对特定状态位有更改效果的候选动作列表 (极速逆向推导)
        /// </summary>
        public static List<ActionDefinition> GetActionsImpactingBit(int bitIndex)
        {
            if (bitIndex < 0 || bitIndex >= 64) return null;
            return invertedIndex[bitIndex];
        }
    }
}
