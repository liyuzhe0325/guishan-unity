using System;
using System.Collections.Generic;

namespace Guishan.Brain.Translation
{
    [Serializable]
    public class SemanticMapping
    {
        public string mapping_id;
        public string signal_type;
        public string signal_key;
        public string context_filter;
        public string event_type;
        public string target_template;
        public float default_confidence = 1.0f;
    }

    [Serializable]
    public class SemanticMappingsWrapper
    {
        public List<SemanticMapping> mappings = new List<SemanticMapping>();
    }

    [Serializable]
    public class ActionParamEntry
    {
        public string key;
        public string strValue;
        public float numValue;
    }

    [Serializable]
    public class PhysicalActionConfig
    {
        public string type; // ActionType (Move, Attack, Gather, Smelt, Rest, Interact)
        public float min_distance;
        public float max_distance;
        public List<ActionParamEntry> paramsList = new List<ActionParamEntry>();
    }

    [Serializable]
    public class StrategyMatcherConfig
    {
        public string condition; // 如 "target.tags.contains('stone')"
        public List<PhysicalActionConfig> actions = new List<PhysicalActionConfig>();
    }

    [Serializable]
    public class ActionCommandMapping
    {
        public string command_type;
        public List<StrategyMatcherConfig> strategies = new List<StrategyMatcherConfig>();
        public List<PhysicalActionConfig> default_actions = new List<PhysicalActionConfig>();
    }

    [Serializable]
    public class ActionMappingsWrapper
    {
        public List<ActionCommandMapping> commands = new List<ActionCommandMapping>();
    }

    [Serializable]
    public class ConfidenceFactorWeight
    {
        public string factor_name;
        public float weight;
    }

    [Serializable]
    public class ConfidenceConfigWrapper
    {
        public List<ConfidenceFactorWeight> weights = new List<ConfidenceFactorWeight>();
    }
}
