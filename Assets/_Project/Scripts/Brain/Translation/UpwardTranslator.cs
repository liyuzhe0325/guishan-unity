using System;
using System.Collections.Generic;
using UnityEngine;
using Guishan.Shared;

namespace Guishan.Brain.Translation
{
    // 见 SemanticTranslationManager 模块头（④ 上行转译）
    public enum SignalType
    {
        KeyPress,
        MouseClick,
        ClickType = MouseClick,
        Collision,
        TriggerEnter
    }

    public class InputSignal
    {
        public SignalType Type;
        public string Key;
        public Vector3 Position;
        public string TargetId;
        public float Timestamp;
        public string SourceDevice;
        public Dictionary<string, string> Parameters = new Dictionary<string, string>();
    }

    public class UpwardTranslator
    {
        private List<SemanticMapping> mappings = new List<SemanticMapping>();
        private float lastActionTime;
        private string lastActionType;

        public void LoadMappings(List<SemanticMapping> loadedMappings)
        {
            if (loadedMappings != null)
            {
                mappings = loadedMappings;
            }
        }

        public GameEvent Translate(InputSignal signal)
        {
            if (signal == null) return null;

            if (ContextPool.Instance.Player.State == "stunned" || ContextPool.Instance.Player.State == "dead")
            {
                return null;
            }

            SemanticMapping matched = FindMapping(signal);
            if (matched == null) return null;

            string finalTargetId = null;
            Vector3 finalPosition = signal.Position;
            float targetConfidence = 1.0f;

            if (matched.target_template == "current_focus")
            {
                finalTargetId = ContextPool.Instance.Player.FocusEntityId;
                if (string.IsNullOrEmpty(finalTargetId))
                {
                    finalTargetId = "unknown_entity";
                    targetConfidence = 0.3f;
                }
            }
            else if (matched.target_template == "clicked_object")
            {
                finalTargetId = signal.TargetId;
                if (string.IsNullOrEmpty(finalTargetId))
                {
                    finalTargetId = "unknown_entity";
                    targetConfidence = 0.3f;
                }
            }
            else if (matched.target_template == "nearest_entity")
            {
                string requiredTag = ExtractTagFromFilter(matched.context_filter);
                var nearest = ContextPool.Instance.GetNearestEntityWithTag(ContextPool.Instance.Player.Position, requiredTag);
                if (nearest != null)
                {
                    finalTargetId = nearest.EntityId;
                    finalPosition = nearest.Position;
                }
                else
                {
                    finalTargetId = "unknown_entity";
                    targetConfidence = 0.3f;
                }
            }
            else if (matched.target_template == "clicked_position")
            {
                finalTargetId = "";
                finalPosition = signal.Position;
            }
            else if (!string.IsNullOrEmpty(matched.target_template))
            {
                finalTargetId = matched.target_template;
            }

            GameEvent ev = new GameEvent(matched.event_type, "player", finalTargetId);
            ev.SetParam("position", finalPosition);
            ev.SetParam("mapping_id", matched.mapping_id);
            ev.Timestamp = new GameTime(1, 0, (int)signal.Timestamp);

            float confidence = CalculateConfidence(matched, signal, targetConfidence);
            ev.SetParam("confidence", confidence);
            if (confidence < 0.4f)
            {
                return null;
            }

            lastActionTime = signal.Timestamp;
            lastActionType = matched.event_type;

            return ev;
        }

        private SemanticMapping FindMapping(InputSignal signal)
        {
            SemanticMapping bestMatch = null;
            int bestPriority = -1;

            foreach (var map in mappings)
            {
                string sigTypeStr = MapSignalTypeToString(signal.Type);
                if (map.signal_type != sigTypeStr) continue;
                if (!string.IsNullOrEmpty(map.signal_key) && map.signal_key != signal.Key && map.signal_key != "*") continue;

                bool contextPassed = EvaluateFilter(map.context_filter);
                int currentPriority = 0;
                if (contextPassed && map.signal_key == signal.Key)
                {
                    currentPriority = 3;
                }
                else if (contextPassed && map.signal_key == "*")
                {
                    currentPriority = 2;
                }
                else if (map.signal_key == signal.Key)
                {
                    currentPriority = 1;
                }

                if (currentPriority > bestPriority)
                {
                    bestPriority = currentPriority;
                    bestMatch = map;
                }
            }

            return bestMatch;
        }

        private float CalculateConfidence(SemanticMapping mapping, InputSignal signal, float targetConfidence)
        {
            float wEntity = 0.25f * targetConfidence;
            float wSignal = 0.25f;
            if (signal.Type == SignalType.MouseClick && signal.Position == Vector3.zero)
            {
                wSignal = 0.05f;
            }

            float wContext = EvaluateFilter(mapping.context_filter) ? 0.20f : 0.0f;
            float wMapping = mapping.signal_key == "*" ? 0.08f : 0.15f;
            float wFreq = 0.15f;

            float interval = signal.Timestamp - lastActionTime;
            if (interval > 0 && interval < 0.2f && mapping.event_type == lastActionType)
            {
                wFreq = 0.05f;
            }

            return wEntity + wSignal + wContext + wMapping + wFreq;
        }

        private bool EvaluateFilter(string filter)
        {
            if (string.IsNullOrWhiteSpace(filter)) return true;

            var subFilters = filter.Split(new[] { "&&" }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var sub in subFilters)
            {
                if (!EvaluateSingleFilter(sub.Trim())) return false;
            }
            return true;
        }

        private bool EvaluateSingleFilter(string filter)
        {
            var ctx = ContextPool.Instance;

            if (filter.StartsWith("player.state =="))
            {
                return ctx.Player.State == ExtractQuoteVal(filter);
            }
            if (filter.StartsWith("player.state !="))
            {
                return ctx.Player.State != ExtractQuoteVal(filter);
            }
            if (filter.StartsWith("player.region =="))
            {
                return ctx.Player.Region == ExtractQuoteVal(filter);
            }
            if (filter.StartsWith("player.region !="))
            {
                return ctx.Player.Region != ExtractQuoteVal(filter);
            }
            if (filter.StartsWith("nearest_entity.tags.contains"))
            {
                var targetTag = ExtractParenthesisQuoteVal(filter);
                return ctx.GetNearestEntityWithTag(ctx.Player.Position, targetTag) != null;
            }

            return true;
        }

        private string ExtractQuoteVal(string str)
        {
            int start = str.IndexOf('\'');
            int end = str.LastIndexOf('\'');
            return start != -1 && end != -1 && end > start ? str.Substring(start + 1, end - start - 1) : "";
        }

        private string ExtractParenthesisQuoteVal(string str)
        {
            int start = str.IndexOf('\'');
            if (start == -1) start = str.IndexOf('"');
            int end = str.LastIndexOf('\'');
            if (end == -1) end = str.LastIndexOf('"');
            return start != -1 && end != -1 && end > start ? str.Substring(start + 1, end - start - 1) : "";
        }

        private string ExtractTagFromFilter(string filter)
        {
            if (string.IsNullOrEmpty(filter)) return "interactive";
            int index = filter.IndexOf("nearest_entity.tags.contains", StringComparison.Ordinal);
            return index == -1 ? "interactive" : ExtractParenthesisQuoteVal(filter.Substring(index));
        }

        private string MapSignalTypeToString(SignalType type)
        {
            switch (type)
            {
                case SignalType.KeyPress: return "key_press";
                case SignalType.MouseClick: return "mouse_click";
                case SignalType.Collision: return "collision";
                case SignalType.TriggerEnter: return "trigger_enter";
                default: return "";
            }
        }
    }
}
