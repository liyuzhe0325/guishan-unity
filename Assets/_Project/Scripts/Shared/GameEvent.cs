using System;
using System.Collections.Generic;

namespace Guishan.Shared
{
    [Serializable]
    public class GameEvent
    {
        public string EventType { get; set; }
        public string ActorId { get; set; }
        public string TargetId { get; set; }
        public float Value { get; set; }
        public GameTime Timestamp { get; set; }
        public Dictionary<string, object> Parameters { get; set; }

        public string Type
        {
            get => EventType;
            set => EventType = value;
        }

        public GameEvent()
        {
            Parameters = new Dictionary<string, object>();
        }

        public GameEvent(string eventType) : this(eventType, "", "")
        {
        }

        public GameEvent(string eventType, string actorId) : this(eventType, actorId, "")
        {
        }

        public GameEvent(string eventType, string actorId, string targetId, float value = 0f)
        {
            EventType = eventType;
            ActorId = actorId;
            TargetId = targetId;
            Value = value;
            Timestamp = default;
            Parameters = new Dictionary<string, object>();
        }

        public T GetParam<T>(string key, T defaultValue = default)
        {
            if (Parameters != null && Parameters.TryGetValue(key, out object value))
            {
                if (value is T typedValue)
                {
                    return typedValue;
                }
            }
            return defaultValue;
        }

        public void SetParam(string key, object value)
        {
            Parameters ??= new Dictionary<string, object>();
            Parameters[key] = value;
        }
    }
}
