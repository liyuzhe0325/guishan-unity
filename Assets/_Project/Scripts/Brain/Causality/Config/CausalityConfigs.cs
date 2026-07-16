using System;
using System.Collections.Generic;

namespace Guishan.Brain.Causality
{
    [Serializable]
    public class SubscriptionConfig
    {
        public string subscription_id;
        public string event_type;
        public List<string> target_tag_filter = new List<string>();
        public string target_type_filter; // "npc", "item", "location" 等
        public string source_filter; // "player", "npc", "system"
        public int priority = 0;
        public List<string> chain_ids = new List<string>();
    }

    [Serializable]
    public class SubscriptionListWrapper
    {
        public List<SubscriptionConfig> subscriptions = new List<SubscriptionConfig>();
    }

    [Serializable]
    public class CausalParamPair
    {
        public string key;
        public float numValue;
        public string strValue;
    }

    [Serializable]
    public class CausalResponse
    {
        public int order;
        public string action; // "update_entity_property", "spawn_entity", "despawn_entity", "inject_goal", "trigger_event" 等
        public string target;
        public List<CausalParamPair> paramsList = new List<CausalParamPair>();
        public float delay = 0f;
        public string pre_condition; // 响应执行的额外前置条件
        public string on_pre_condition_fail = "skip"; // "skip", "abort_chain", "retry_later"
        public string description;

        public Dictionary<string, object> GetParams()
        {
            var dict = new Dictionary<string, object>();
            if (paramsList != null)
            {
                foreach (var pair in paramsList)
                {
                    if (!string.IsNullOrEmpty(pair.strValue))
                    {
                        dict[pair.key] = pair.strValue;
                    }
                    else
                    {
                        dict[pair.key] = pair.numValue;
                    }
                }
            }
            return dict;
        }
    }

    [Serializable]
    public class CausalChainConfig
    {
        public string chain_id;
        public string name;
        public string description;
        public int priority = 0;
        public float cooldown = 0f;
        public string trigger_conditions; // 触发因果链的复合条件表达式，如 "world.seal_strength < 50"
        public List<CausalResponse> responses = new List<CausalResponse>();
    }
}
