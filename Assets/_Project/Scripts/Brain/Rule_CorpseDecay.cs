using System;
using System.Collections.Generic;
using UnityEngine;
using Guishan.Box;
using Guishan.Shared;

namespace Guishan.Brain
{
    // =============================================================================
    // 模块定位：脑 / 规则② 客观自然（分相 Phase 2 · 尸体腐化/瘴气）
    // 职责：跨天 tick 结算未安葬尸体 decay、miasma 扩散阈值与腐化因子。
    // 关联：PhaseRuleBridge(NPCObjectiveState) → Rule_CorpseDecay → ApplyChange。
    // 扩展：阈值走 world_rules_config；死亡/丧葬玩法挂本规则，勿 View 直改尸体 tag。
    // 红线：Priority 时序锁在代谢后；config 兜底数值，避免 C# 硬编码默认。
    // 文档：brain-rule-entry-directory §1 ② · ⑥ 轮回残余见 MemoryResidueConverter
    // =============================================================================
    public class Rule_CorpseDecay : IRule
    {
        public string Id => "Rule_CorpseDecay";
        public string TriggerEventType => "time_tick_day"; // 监听每日跨天信号

        // 🌟 时序优先级（硬编码常数）：在代谢结算后、NPC决策前执行，属于天道时序锁
        public int Priority => 10;

        public bool Evaluate(IReadOnlyWorldGraph graph, GameEvent evt)
        {
            // Eng-Clean CR-033：必须真跨天事件，禁止被 Bridge 的 update 拍误触发
            if (evt == null || evt.EventType != "time_tick_day")
            {
                return false;
            }

            var corpses = GetActiveCorpses(graph);
            return corpses.Count > 0;
        }

        public RuleFlowControl Execute(WorldGraph graph, GameEvent evt)
        {
            var corpses = GetActiveCorpses(graph);
            GameTime time = graph.GetCurrentTime();

            // 🌟 从全局图配置节点获取兜底数值（彻底消灭 C# 代谢中的魔术数字默认值）
            GraphNode config = graph.GetNode("world_rules_config");
            float defDecaySpeed = config != null ? config.GetNumericProp("default_decay_speed", 1.0f) : 1.0f;
            float defCorrFactor = config != null ? config.GetNumericProp("default_corruption_factor", 10.0f) : 10.0f;
            float defMiasmaLimit = config != null ? config.GetNumericProp("default_miasma_threshold", 2.0f) : 2.0f;
            float defBoneLimit = config != null ? config.GetNumericProp("default_skeleton_threshold", 5.0f) : 5.0f;
            float defSpreadChance = config != null ? config.GetNumericProp("default_miasma_spread_chance", 0.5f) : 0.5f;

            for (int i = 0; i < corpses.Count; i++)
            {
                GraphNode corpse = corpses[i];
                string corpseId = corpse.Id;

                // 优先读取尸体专属属性，读取失败则采用全局配置兜底，零硬编码
                float decaySpeed = corpse.GetNumericProp("decay_speed", defDecaySpeed);
                float corrFactor = corpse.GetNumericProp("corruption_factor", defCorrFactor);
                float miasmaLimit = corpse.GetNumericProp("miasma_threshold", defMiasmaLimit);
                float boneLimit = corpse.GetNumericProp("skeleton_threshold", defBoneLimit);
                float spreadChance = corpse.GetNumericProp("miasma_spread_chance", defSpreadChance);

                // 读取并累加当前腐败进度
                float decayStage = corpse.GetNumericProp("decay_stage", 0f);
                decayStage += decaySpeed;

                graph.ApplyChange(new WorldChange {
                    Type = ChangeType.ModifyNumericProp,
                    NodeId = corpseId,
                    Key = "decay_stage",
                    FloatValue = decayStage
                });

                // 土地腐化结算
                var spatialEdges = graph.GetOutEdges(corpseId, "located_in");
                if (spatialEdges.Count > 0)
                {
                    string locationId = spatialEdges[0].ToId;
                    GraphNode locationNode = graph.GetNode(locationId);
                    if (locationNode != null)
                    {
                        float currentCorr = locationNode.GetNumericProp("corruption", 0f);

                        // 【天道物理计算公式】：土地污染增量 = 尸体污染系数 * 腐烂程度
                        float corrChange = corrFactor * decayStage;

                        graph.ApplyChange(new WorldChange {
                            Type = ChangeType.ModifyNumericProp,
                            NodeId = locationId,
                            Key = "corruption",
                            FloatValue = currentCorr + corrChange
                        });

                        // 产生瘴气并引发物理邻格扩散
                        if (decayStage >= miasmaLimit && decayStage < boneLimit)
                        {
                            SpawnMiasmaAtLocation(graph, locationId, corpseId, time, spreadChance);
                        }
                    }
                }

                // 枯骨白骨化结算
                if (decayStage >= boneLimit)
                {
                    // 移除 dead 标签，改挂 skeleton 标签。枯骨不再发臭产生瘴气。
                    graph.ApplyChange(new WorldChange {
                        Type = ChangeType.RemoveTag,
                        NodeId = corpseId,
                        Key = "dead"
                    });

                    graph.ApplyChange(new WorldChange {
                        Type = ChangeType.AddTag,
                        NodeId = corpseId,
                        Key = "skeleton"
                    });

                    Debug.Log($"[Physics] {corpseId} 骨肉化尽，已完全白骨化。");
                }
            }

            return RuleFlowControl.Continue;
        }

        private List<GraphNode> GetActiveCorpses(IReadOnlyWorldGraph graph)
        {
            var characters = graph.QueryNodesByTag("character");
            var activeCorpses = new List<GraphNode>();

            for (int i = 0; i < characters.Count; i++)
            {
                var ch = characters[i];
                if (ch.HasTag("dead") && !ch.HasTag("buried"))
                {
                    activeCorpses.Add(ch);
                }
            }
            return activeCorpses;
        }

        private void SpawnMiasmaAtLocation(WorldGraph graph, string locationId, string corpseId, GameTime time, float spreadChance)
        {
            string miasmaNodeId = $"miasma_{corpseId}_{time.ToIdString()}";
            if (graph.NodeExists(miasmaNodeId)) return;

            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = miasmaNodeId, StringValue = "EnvironmentState" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = miasmaNodeId, Key = "miasma" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = miasmaNodeId, Key = "harmful" });

            // 建立空间物理关联
            graph.ApplyChange(new WorldChange {
                Type = ChangeType.AddEdge,
                NodeId = miasmaNodeId,
                TargetId = locationId,
                Relation = "located_in",
                Category = "spatial"
            });

            Debug.Log($"[Physics] {corpseId} 开始释放腐烂瘴气，源地块: {locationId}");

            // 🌟 瘴气邻格扩散判定（扩散概率完全数据驱动）
            var neighbors = graph.GetOutEdges(locationId, "connected_to");
            for (int i = 0; i < neighbors.Count; i++)
            {
                if (UnityEngine.Random.value < spreadChance)
                {
                    string adjLocId = neighbors[i].ToId;
                    string spreadMiasmaId = $"miasma_spread_{corpseId}_{adjLocId}_{time.ToIdString()}";

                    if (graph.NodeExists(spreadMiasmaId)) continue;

                    graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = spreadMiasmaId, StringValue = "EnvironmentState" });
                    graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = spreadMiasmaId, Key = "miasma" });
                    graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = spreadMiasmaId, Key = "harmful" });

                    graph.ApplyChange(new WorldChange {
                        Type = ChangeType.AddEdge,
                        NodeId = spreadMiasmaId,
                        TargetId = adjLocId,
                        Relation = "located_in",
                        Category = "spatial"
                    });

                    Debug.Log($"[Physics] 瘴气扩散侵蚀邻近地块: {adjLocId}");
                }
            }
        }
    }
}
