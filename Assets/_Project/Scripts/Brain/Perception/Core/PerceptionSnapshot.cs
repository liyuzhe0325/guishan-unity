using System;
using System.Collections.Generic;
using UnityEngine;
using Guishan.Box;
using Guishan.Shared;

namespace Guishan.Brain.Perception
{
    /// <summary>
    /// NPC 感知时的一瞬状态只读快照
    /// </summary>
    public class PerceptionSnapshot
    {
        public string NpcId { get; }
        public string LocationId { get; }
        public float X { get; }
        public float Y { get; }
        public float VisionDistance { get; }
        public float HearingDistance { get; }
        public float AlertLevel { get; }

        // 感知能力标签，例如 "see_invisible", "ghost_sight"
        public HashSet<string> AbilityTags { get; } = new HashSet<string>();

        // 感知额外加成属性，例如 "perception_bonus"
        public Dictionary<string, float> AbilityProps { get; } = new Dictionary<string, float>();

        public List<GameSignal> Signals { get; } = new List<GameSignal>();

        public PerceptionSnapshot(IReadOnlyWorldGraph graph, string npcId)
        {
            this.NpcId = npcId;
            if (!graph.NodeExists(npcId)) return;

            GraphNode npcNode = graph.GetNode(npcId);

            // 1. 获取 NPC 当前所在位置与坐标
            var locEdges = graph.GetOutEdges(npcId, "located_in");
            if (locEdges.Count > 0)
            {
                this.LocationId = locEdges[0].TargetId;
                GraphNode locNode = graph.GetNode(this.LocationId);
                if (locNode != null)
                {
                    this.X = locNode.GetNumericProp("x", 0f);
                    this.Y = locNode.GetNumericProp("y", 0f);
                }
            }

            // 2. 读取基础感知能力与属性
            float baseVision = npcNode.GetNumericProp("vision_distance", 20f);
            float baseHearing = npcNode.GetNumericProp("hearing_distance", 15f);
            this.AlertLevel = npcNode.GetNumericProp("alert_level", 0f);

            // 3. 读取所有的感知能力 Tags (以 perception_ 或 ability_ 开头，或者提取已有的特殊 Tag)
            if (npcNode.HasTag("see_invisible")) AbilityTags.Add("see_invisible");
            if (npcNode.HasTag("ghost_sight")) AbilityTags.Add("ghost_sight");

            // 4. 派生属性预计算（黑夜/光照修正）
            bool isNight = IsCurrentTimeNight();
            bool hasLight = CheckLocationLight(graph, this.LocationId);

            if (isNight && !hasLight)
            {
                // 无光源的夜间，视距急剧收缩至 20%
                this.VisionDistance = baseVision * 0.2f;
            }
            else
            {
                this.VisionDistance = baseVision;
            }

            // 听力不受光照影响，但警觉状态下听距增加 20%
            this.HearingDistance = this.AlertLevel > 50f ? baseHearing * 1.2f : baseHearing;
        }

        private bool IsCurrentTimeNight()
        {
            if (TimeManager.Instance == null) return false;
            int shichen = TimeManager.Instance.CurrentTime.Shichen;
            return shichen >= 7 || shichen <= 3;
        }

        private bool CheckLocationLight(IReadOnlyWorldGraph graph, string locId)
        {
            if (string.IsNullOrEmpty(locId)) return false;

            var incoming = graph.GetInEdges(locId, "located_in");
            foreach (var edge in incoming)
            {
                GraphNode node = graph.GetNode(edge.SourceId);
                if (node != null)
                {
                    // 具备 fire 标签（正在燃烧）或者 light 标签
                    if (node.HasTag(WorldKeys.Tags.Fire) || node.HasTag("light"))
                    {
                        float lightRadius = node.GetNumericProp("light_radius", 0f);
                        if (lightRadius > 0f) return true;
                    }
                }
            }
            return false;
        }
    }
}
