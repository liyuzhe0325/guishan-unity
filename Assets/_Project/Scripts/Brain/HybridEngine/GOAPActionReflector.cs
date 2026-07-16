using System;
using System.Collections.Generic;
using UnityEngine;

namespace Guishan.Brain.HybridEngine
{
    public static class GOAPActionReflector
    {
        // 倒排索引字典：产生特定 stateKey (比如 "spawn_item.iron_ore" 或 "target.hp.subtract") 的 Action 映射
        private static readonly Dictionary<string, List<ACEAction>> _reverseIndex = new Dictionary<string, List<ACEAction>>(StringComparer.OrdinalIgnoreCase);

        public static void Initialize()
        {
            BuildIndex();
        }

        public static void BuildIndex()
        {
            _reverseIndex.Clear();

            // 获取默认动作并注册
            // 采矿动作 mine_iron_ore
            RegisterActionInIndex(ACEngine.Get("mine_iron_ore"));
        }

        public static void RegisterActionInIndex(ACEAction action)
        {
            if (action == null) return;

            foreach (var effect in action.effects)
            {
                string stateKey = null;

                if (effect.type.Equals("modify_property", StringComparison.OrdinalIgnoreCase))
                {
                    // 属性修改反查 Key，例如 "target.hp.subtract"
                    stateKey = $"{effect.path}.{effect.op}".ToLower();
                }
                else if (effect.type.Equals("spawn_item", StringComparison.OrdinalIgnoreCase))
                {
                    // 掉落生产反查 Key，例如 "spawn_item.iron_ore"
                    stateKey = $"spawn_item.{effect.template_id}".ToLower();
                }
                else if (effect.type.Equals("dispatch_event", StringComparison.OrdinalIgnoreCase))
                {
                    // 事件触发反查 Key，例如 "event.mine_completed"
                    stateKey = $"event.{effect.event_name}".ToLower();
                }

                if (!string.IsNullOrEmpty(stateKey))
                {
                    if (!_reverseIndex.TryGetValue(stateKey, out var list))
                    {
                        list = new List<ACEAction>();
                        _reverseIndex[stateKey] = list;
                    }
                    if (!list.Contains(action))
                    {
                        list.Add(action);
                    }
                }
            }
        }

        public static List<ACEAction> GetActionsProviding(string stateKey)
        {
            if (string.IsNullOrEmpty(stateKey)) return new List<ACEAction>();

            string lowerKey = stateKey.ToLower();
            if (_reverseIndex.TryGetValue(lowerKey, out var list))
            {
                return new List<ACEAction>(list); // 返回拷贝
            }
            return new List<ACEAction>();
        }
    }
}
