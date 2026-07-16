using System;
using System.Collections.Generic;
using UnityEngine;

namespace Guishan.Brain.Translation
{
    public class EntityContext
    {
        public string EntityId;
        public string Name;
        public Vector3 Position;
        public List<string> Tags = new List<string>();
        public bool IsOccupied;
        public float LastSeenTime;
        public float Confidence = 1.0f;
    }

    public class PlayerContext
    {
        public Vector3 Position;
        public string Region;
        public string State = "idle"; // idle, combat, dialog, crafting
        public string FocusEntityId;
        public List<string> RecentInteractions = new List<string>(); // 最近5次互动的 EntityId
    }

    public class SceneContext
    {
        public string Weather = "clear";
        public float AmbientTemperature = 15.0f;
        public float TimeOfDay;
        public int DayOfEpoch = 1;
        public int Epoch;
        public float AmbientCorruption;
    }

    public class ContextPool
    {
        private static ContextPool instance;
        public static ContextPool Instance => instance ??= new ContextPool();

        public PlayerContext Player { get; } = new PlayerContext();
        public SceneContext Scene { get; } = new SceneContext();

        private readonly Dictionary<string, EntityContext> entityCache = new Dictionary<string, EntityContext>();

        public void UpdatePlayerPosition(Vector3 pos, string region)
        {
            Player.Position = pos;
            Player.Region = region;
        }

        public void UpdatePlayerState(string state)
        {
            Player.State = state;
        }

        public void UpdatePlayerFocus(string focusId)
        {
            Player.FocusEntityId = focusId;
        }

        public void AddInteraction(string entityId)
        {
            if (string.IsNullOrEmpty(entityId)) return;

            // 去重，移到最前
            Player.RecentInteractions.Remove(entityId);
            Player.RecentInteractions.Insert(0, entityId);
            if (Player.RecentInteractions.Count > 5)
            {
                Player.RecentInteractions.RemoveAt(5);
            }
        }

        public void UpdateScene(string weather, float temp, float timeOfDay, int day, int epoch, float corruption)
        {
            Scene.Weather = weather;
            Scene.AmbientTemperature = temp;
            Scene.TimeOfDay = timeOfDay;
            Scene.DayOfEpoch = day;
            Scene.Epoch = epoch;
            Scene.AmbientCorruption = corruption;
        }

        public void RegisterOrUpdateEntity(string entityId, Vector3 pos, List<string> tags, bool isOccupied, float confidence = 1.0f)
        {
            if (string.IsNullOrEmpty(entityId)) return;

            if (!entityCache.TryGetValue(entityId, out var ctx))
            {
                ctx = new EntityContext { EntityId = entityId };
                entityCache[entityId] = ctx;
            }

            ctx.Position = pos;
            ctx.Tags = tags ?? new List<string>();
            ctx.IsOccupied = isOccupied;
            ctx.Confidence = confidence;
            ctx.LastSeenTime = Time.time;
        }

        public EntityContext GetEntity(string entityId)
        {
            if (string.IsNullOrEmpty(entityId)) return null;
            return entityCache.TryGetValue(entityId, out var ctx) ? ctx : null;
        }

        public EntityContext GetNearestEntityWithTag(Vector3 origin, string tag, float maxDistance = 10f)
        {
            EntityContext nearest = null;
            float minSquareDist = maxDistance * maxDistance;

            foreach (var ctx in entityCache.Values)
            {
                if (ctx.Tags.Contains(tag))
                {
                    float sqrDist = (ctx.Position - origin).sqrMagnitude;
                    if (sqrDist < minSquareDist)
                    {
                        minSquareDist = sqrDist;
                        nearest = ctx;
                    }
                }
            }
            return nearest;
        }

        public void Reset()
        {
            Player.RecentInteractions.Clear();
            Player.FocusEntityId = null;
            Player.State = "idle";
            entityCache.Clear();
        }
    }
}
