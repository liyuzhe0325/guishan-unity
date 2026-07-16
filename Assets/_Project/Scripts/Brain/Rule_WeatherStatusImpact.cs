using System;
using System.Collections.Generic;
using UnityEngine;
using Guishan.Box;
using Guishan.Shared;

namespace Guishan.Brain
{
    // =============================================================================
    // 模块定位：脑 / 规则② 客观自然（分相 Phase 2 · 天候→角色状态）
    // 职责：时辰 tick 下按 rain/visibility 等物理场更新 character 的 wet、vision_range 等。
    // 关联：Rule_WeatherCycle/EnvironmentPhysics → PhaseRuleBridge → Rule_WeatherStatusImpact。
    // 扩展：新状态映射走 world_state 发射参数 + config；遵守 DEC-019/020 接收端解耦。
    // 红线：不硬编码天气名→数值表；写箱经 WorldChange 批提交；生产禁 legacy RegisterRule。
    // 文档：brain-rule-entry-directory §1 ② · entity_rules
    // =============================================================================
    public class Rule_WeatherStatusImpact : IRule
    {
        public string Id => "Rule_WeatherStatusImpact";
        public string TriggerEventType => "time_tick_shichen"; // 监听时辰 Tick
        public int Priority => 60; // 紧随地表物理更新之后运行

        public bool Evaluate(IReadOnlyWorldGraph graph, GameEvent evt)
        {
            return graph.NodeExists("world_state");
        }

        public RuleFlowControl Execute(WorldGraph graph, GameEvent evt)
        {
            GraphNode worldState = graph.GetNode("world_state");
            if (worldState == null) return RuleFlowControl.Continue;

            // 1. 读取天候物理场发射的参数 (非硬编码天气名称)
            float rainIntensity = worldState.GetNumericProp("rain_intensity", 0f);
            float visibilityFactor = worldState.GetNumericProp("visibility_factor", 1.0f);

            // 获取全图所有角色节点 (包含玩家和所有 NPC)
            List<GraphNode> characters = graph.QueryNodesByTag("character");
            if (characters.Count == 0) return RuleFlowControl.Continue;

            List<WorldChange> changes = new List<WorldChange>();

            foreach (var ch in characters)
            {
                // 找出角色当前所处的 Location
                string locId = GetLocationOfCharacter(graph, ch.Id);
                if (string.IsNullOrEmpty(locId)) continue;

                GraphNode locNode = graph.GetNode(locId);
                if (locNode == null) continue;

                bool isIndoor = locNode.HasTag("indoor");
                bool isFlooded = locNode.HasTag("flooded");

                // 2. wet 标签物理场映射 (基于降水强度与水淹，0硬编码)
                bool isWet = ch.HasTag("wet");
                bool shouldBeWet = isFlooded || (!isIndoor && rainIntensity > 0f);

                if (shouldBeWet)
                {
                    if (!isWet)
                    {
                        changes.Add(new WorldChange { Type = ChangeType.AddTag, NodeId = ch.Id, Tag = "wet" });
                        Debug.Log($"<color=lightblue>[生理天候] 角色 {ch.Id} 的衣服被雨水/地表积水打湿了。</color>");
                    }
                }
                else
                {
                    // 处于干燥无雨地带，衣服自然烘干
                    if (isWet)
                    {
                        changes.Add(new WorldChange { Type = ChangeType.RemoveTag, NodeId = ch.Id, Tag = "wet" });
                        Debug.Log($"<color=lightblue>[生理天候] 角色 {ch.Id} 的衣服烘干/晒干了。</color>");
                    }
                }

                // 3. 视野视距计算 (能见度乘数物理映射)
                float baseVision = ch.GetNumericProp("base_vision_range", 10f);
                float newVision = baseVision * visibilityFactor;

                changes.Add(new WorldChange {
                    Type = ChangeType.ModifyNumericProp,
                    NodeId = ch.Id,
                    Key = "vision_range",
                    FloatValue = newVision
                });
            }

            // 应用变更
            foreach (var change in changes)
            {
                graph.ApplyChange(change);
            }

            return RuleFlowControl.Continue;
        }

        private string GetLocationOfCharacter(WorldGraph graph, string charId)
        {
            var edges = graph.GetOutEdges(charId, "located_in");
            return edges.Count > 0 ? edges[0].TargetId : null;
        }
    }
}
