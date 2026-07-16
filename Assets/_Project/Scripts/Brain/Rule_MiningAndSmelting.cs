using System;
using System.Collections.Generic;
using UnityEngine;
using Guishan.Box;
using Guishan.Shared;

namespace Guishan.Brain
{
    // =============================================================================
    // 模块定位：脑 / 规则② 客观自然（分相 Phase 4 · 开采冶炼）
    // 职责：mine_ore 事件结算采矿；时辰 tick 被动冶炼地块铁矿。
    // 关联：PhaseRuleBridge(ActionExecution) → Rule_MiningAndSmelting → WorldChange 批提交。
    // 扩展：新产线事件类型加 Evaluate 分支 + config；与 Hybrid ACE 采矿勿双轨写箱。
    // 红线：变更集经 ApplyChange；玩法域新原子仍走 ActionScheduler 正门。
    // 文档：brain-rule-entry-directory §1 ② · Hybrid ACEngine 模块头（旁路对照）
    // =============================================================================
    public class Rule_MiningAndSmelting : IRule
    {
        public string Id => "Rule_MiningAndSmelting";
        public string TriggerEventType => "*"; // 监听所有事件以实现多事件分发
        public int Priority => 55; // 处于自然地质物理（50）与天灾物理（70）之间运行

        public bool Evaluate(IReadOnlyWorldGraph graph, GameEvent evt)
        {
            return evt.EventType == "mine_ore" || evt.EventType == "time_tick_shichen";
        }

        public RuleFlowControl Execute(WorldGraph graph, GameEvent evt)
        {
            List<WorldChange> changes = new List<WorldChange>();
            GraphNode config = graph.GetNode("world_rules_config");

            if (evt.EventType == "mine_ore")
            {
                ExecuteMining(graph, config, evt, changes);
            }
            else if (evt.EventType == "time_tick_shichen")
            {
                ExecutePassiveSmelting(graph, config, changes);
            }

            // 应用变更
            foreach (var change in changes)
            {
                graph.ApplyChange(change);
            }

            return RuleFlowControl.Continue;
        }

        // ==========================================
        // 1. 开采逻辑：mine_ore 事件触发
        // ==========================================
        private void ExecuteMining(WorldGraph graph, GraphNode config, GameEvent evt, List<WorldChange> changes)
        {
            string actorId = evt.ActorId;
            string veinId = evt.TargetId;

            // 1.1 校验矿脉节点
            if (!graph.NodeExists(veinId))
            {
                Debug.LogWarning($"[Mining] 开采失败：目标矿脉 {veinId} 不存在。");
                return;
            }

            GraphNode vein = graph.GetNode(veinId);
            if (!vein.HasTag("ore_vein"))
            {
                Debug.LogWarning($"[Mining] 开采失败：目标节点 {veinId} 不是有效的矿脉。");
                return;
            }

            // 1.2 寻找并校验开采者的镐子工具
            GraphNode pickaxe = FindPickaxeOfActor(graph, actorId);
            if (pickaxe == null)
            {
                Debug.LogWarning($"[Mining] 开采失败：角色 {actorId} 身上未装备有效的镐子(pickaxe)。");
                return;
            }

            // 获取矿脉所在的地块
            string locId = GetLocationOfNode(graph, veinId);
            if (string.IsNullOrEmpty(locId))
            {
                Debug.LogWarning($"[Mining] 开采失败：无法确定矿脉 {veinId} 所在的地块。");
                return;
            }

            // 1.3 扣减工具耐久度
            float pickaxeDur = pickaxe.GetNumericProp(WorldKeys.Props.Durability, 100f);
            float durLoss = config != null ? config.GetNumericProp("pickaxe_durability_loss", 10f) : 10f;
            float newPickaxeDur = Mathf.Max(0f, pickaxeDur - durLoss);

            changes.Add(new WorldChange {
                Type = ChangeType.ModifyNumericProp,
                NodeId = pickaxe.Id,
                Key = WorldKeys.Props.Durability,
                FloatValue = newPickaxeDur
            });

            if (newPickaxeDur <= 0f)
            {
                // 耐久归零，断开或删除工具
                changes.Add(new WorldChange { Type = ChangeType.RemoveNode, NodeId = pickaxe.Id });
                Debug.Log($"[Mining] 镐子 {pickaxe.Id} 耐久耗尽折断了！");
            }

            // 1.4 扣减矿脉储量并生成矿石
            float veinDur = vein.GetNumericProp(WorldKeys.Props.Durability, 100f);
            float mineAmount = config != null ? config.GetNumericProp("mining_efficiency", 25f) : 25f;
            float newVeinDur = Mathf.Max(0f, veinDur - mineAmount);

            changes.Add(new WorldChange {
                Type = ChangeType.ModifyNumericProp,
                NodeId = vein.Id,
                Key = WorldKeys.Props.Durability,
                FloatValue = newVeinDur
            });

            // 生成矿石节点
            string oreId = $"obj_iron_ore_{UnityEngine.Random.Range(100, 999)}";
            changes.Add(new WorldChange { Type = ChangeType.AddNode, NodeId = oreId, NodeType = "Object", Category = "object" });
            changes.Add(new WorldChange { Type = ChangeType.AddTag, NodeId = oreId, Tag = WorldKeys.Tags.Metallic });
            changes.Add(new WorldChange { Type = ChangeType.AddTag, NodeId = oreId, Tag = "ore" });

            // 设定矿石冷凝速率较低 (生铁)
            changes.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = oreId, Key = WorldKeys.Props.CondensationRate, FloatValue = 0.5f });
            changes.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = oreId, Key = WorldKeys.Props.Durability, FloatValue = 100f });
            changes.Add(new WorldChange { Type = ChangeType.AddEdge, SourceId = oreId, TargetId = locId, EdgeCategory = "located_in" });

            Debug.Log($"[Mining] 角色 {actorId} 成功开采矿脉 {veinId}，消耗工具耐久 {durLoss}，矿脉剩余储量 {newVeinDur}，并在原地掉落矿石 {oreId}。");

            if (newVeinDur <= 0f)
            {
                changes.Add(new WorldChange { Type = ChangeType.RemoveNode, NodeId = vein.Id });
                Debug.Log($"[Mining] 矿脉 {veinId} 储量已被采空，节点销毁。");
            }
        }

        // ==========================================
        // 2. 冶炼逻辑：每个时辰被动触发
        // ==========================================
        private void ExecutePassiveSmelting(WorldGraph graph, GraphNode config, List<WorldChange> changes)
        {
            List<GraphNode> locations = graph.QueryNodesByTag("location");
            if (locations.Count == 0) return;

            foreach (var loc in locations)
            {
                // 2.1 寻找强火源 (heat_source >= 50f)
                bool hasStrongFire = false;
                var incomingEdges = graph.GetInEdges(loc.Id, "located_in");
                foreach (var edge in incomingEdges)
                {
                    GraphNode child = graph.GetNode(edge.SourceId);
                    if (child != null && child.HasTag(WorldKeys.Tags.Fire))
                    {
                        float heat = child.GetNumericProp(WorldKeys.Props.HeatSource, 0f);
                        if (heat >= 50f)
                        {
                            hasStrongFire = true;
                            break;
                        }
                    }
                }

                if (!hasStrongFire) continue;

                // 2.2 在同一个地块冶炼所有铁矿石
                foreach (var edge in incomingEdges)
                {
                    GraphNode child = graph.GetNode(edge.SourceId);
                    if (child != null && child.HasTag(WorldKeys.Tags.Metallic) && child.HasTag("ore"))
                    {
                        // 冶炼：销毁矿石，原地生成高冷凝效率的成品金属器具
                        changes.Add(new WorldChange { Type = ChangeType.RemoveNode, NodeId = child.Id });

                        string toolId = $"obj_metal_tool_{UnityEngine.Random.Range(100, 999)}";
                        changes.Add(new WorldChange { Type = ChangeType.AddNode, NodeId = toolId, NodeType = "Object", Category = "object" });
                        changes.Add(new WorldChange { Type = ChangeType.AddTag, NodeId = toolId, Tag = WorldKeys.Tags.Metallic });
                        changes.Add(new WorldChange { Type = ChangeType.AddTag, NodeId = toolId, Tag = "tool" });

                        // 设定成品冷凝率为标准 2.0f
                        changes.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = toolId, Key = WorldKeys.Props.CondensationRate, FloatValue = 2.0f });
                        changes.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = toolId, Key = WorldKeys.Props.Durability, FloatValue = 100f });
                        changes.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = toolId, Key = WorldKeys.Props.RustRate, FloatValue = 0.05f });
                        changes.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = toolId, Key = WorldKeys.Props.ConductiveFactor, FloatValue = 1.0f });
                        changes.Add(new WorldChange { Type = ChangeType.AddEdge, SourceId = toolId, TargetId = loc.Id, EdgeCategory = "located_in" });

                        Debug.Log($"[Smelting] 强火冶炼：地块 {loc.Id} 内的矿石 {child.Id} 成功冶炼为高冷凝效率金属器具 {toolId}。");
                    }
                }
            }
        }

        // ==========================================
        // 辅助检索模块
        // ==========================================
        private GraphNode FindPickaxeOfActor(WorldGraph graph, string actorId)
        {
            // 扫描全图寻找 owner_id == actorId 且具有 tool 标签和 tool_type == "pickaxe" 的节点
            // 简单遍历：由于测试中节点较少，遍历是完全可行的
            foreach (var node in graph.GetAllNodes())
            {
                if (node.HasTag("tool"))
                {
                    string owner = node.GetStringProp(WorldKeys.Props.OwnerId, null);
                    if (owner == actorId)
                    {
                        string toolType = node.GetStringProp("tool_type", null);
                        if (toolType == "pickaxe")
                        {
                            return node;
                        }
                    }
                }
            }
            return null;
        }

        private string GetLocationOfNode(WorldGraph graph, string nodeId)
        {
            var edges = graph.GetOutEdges(nodeId, "located_in");
            return edges.Count > 0 ? edges[0].TargetId : null;
        }
    }
}
