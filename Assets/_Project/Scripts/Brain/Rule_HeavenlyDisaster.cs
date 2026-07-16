using System;
using System.Collections.Generic;
using UnityEngine;
using Guishan.Box;
using Guishan.Brain.Config;
using Guishan.Shared;

namespace Guishan.Brain
{
    /// <summary>
    /// [天道客观物理规则四] 雷击天灾与被动物理降解规则
    /// 职责：每个时辰判定雷击（避雷针引雷/导电伤害）、大风熄火/加速燃烧、金属潮湿锈蚀。
    /// 遵守 [DEC-019] 生理与天灾解耦原则，物理只派发雷击事件。
    /// </summary>
    public class Rule_HeavenlyDisaster : IRule
    {
        public string Id => "Rule_HeavenlyDisaster";
        public string TriggerEventType => "time_tick_shichen"; // 监听时辰 Tick
        public int Priority => 70; // 物理地质与生理映射完后运行

        public bool Evaluate(IReadOnlyWorldGraph graph, GameEvent evt)
        {
            return graph.NodeExists("world_state");
        }

        public RuleFlowControl Execute(WorldGraph graph, GameEvent evt)
        {
            GraphNode worldState = graph.GetNode("world_state");
            GraphNode config = graph.GetNode("world_rules_config");
            if (worldState == null) return RuleFlowControl.Continue;

            // 1. 读取环境物理参数信号
            string weather = worldState.GetStringProp("weather", "clear");
            float rainIntensity = worldState.GetNumericProp("rain_intensity", 0f);
            float windForce = worldState.GetNumericProp("wind_force", 0f);
            float windAngle = worldState.GetNumericProp("wind_angle", 0f);

            // 获取全图所有地块，用于雷击判定与火灾跨地块蔓延
            List<GraphNode> locations = graph.QueryNodesByTag("location");
            if (locations.Count == 0) return RuleFlowControl.Continue;

            List<WorldChange> changes = new List<WorldChange>();

            // 2. 被动加权雷击判定 (雷暴天触发)
            if (weather == "thunderstorm")
            {
                float baseLightningChance = config != null ? config.GetNumericProp("lightning_strike_chance", 0.15f) : 0.15f;
                if (UnityEngine.Random.value < baseLightningChance)
                {
                    ExecuteWeightedLightningStrike(graph, config, locations, changes);
                }
            }

            // 3. 火源燃烧消耗与蔓延 (风火联动)
            ExecuteFireCombustionAndSpread(graph, config, locations, windForce, rainIntensity, changes);

            // 4. 金属生锈判定 (水金联动)
            ExecuteMetalRusting(graph, config, changes);

            // 应用所有天灾引起的图变更
            foreach (var change in changes)
            {
                graph.ApplyChange(change);
            }

            return RuleFlowControl.Continue;
        }

        // ==========================================
        // 核心被动落雷分配算法 (金引雷)
        // ==========================================

        private void ExecuteWeightedLightningStrike(WorldGraph graph, GraphNode config, List<GraphNode> locations, List<WorldChange> changes)
        {
            // 筛选所有室外地块，并计算其引雷权重
            List<GraphNode> outdoorLocs = new List<GraphNode>();
            List<float> weights = new List<float>();
            float totalWeight = 0f;

            foreach (var loc in locations)
            {
                if (loc.HasTag("indoor")) continue;

                // 基础引雷权重为 1f
                float locWeight = 1.0f;

                // 累加该地块内实体的 conductive_factor 引雷系数
                var incomingEdges = graph.GetInEdges(loc.Id, "located_in");
                foreach (var edge in incomingEdges)
                {
                    GraphNode innerNode = graph.GetNode(edge.SourceId);
                    if (innerNode != null)
                    {
                        locWeight += innerNode.GetNumericProp("conductive_factor", 0f);
                    }
                }

                outdoorLocs.Add(loc);
                weights.Add(locWeight);
                totalWeight += locWeight;
            }

            if (outdoorLocs.Count == 0 || totalWeight <= 0f) return;

            // 加权随机选出遭受落雷的目标地块
            GraphNode targetLoc = null;
            float roll = UnityEngine.Random.Range(0f, totalWeight);
            float sum = 0f;
            for (int i = 0; i < outdoorLocs.Count; i++)
            {
                sum += weights[i];
                if (roll <= sum)
                {
                    targetLoc = outdoorLocs[i];
                    break;
                }
            }

            if (targetLoc == null) return;

            // 在目标地块内，寻找具体的受雷击目标
            string victimId = SelectLightningVictimInLocation(graph, targetLoc.Id);
            if (string.IsNullOrEmpty(victimId)) return;

            GraphNode victim = graph.GetNode(victimId);
            if (victim == null) return;

            // 派发天雷击中事件 (天灾只派发事件，具体怎么反应由接收端逻辑决定 - DEC-019)
            float baseLtgDmg = config != null ? config.GetNumericProp("lightning_base_damage", 30f) : 30f;

            // 1. 生理接收端：人类/NPC 被劈
            if (victim.HasTag("character"))
            {
                bool isWet = victim.HasTag("wet");
                float finalDmg = baseLtgDmg * (isWet ? 2.0f : 1.0f); // 湿身伤害加倍

                // 扣减血量属性 (不越权直接杀，只改属性值)
                float currentHp = victim.GetNumericProp("hp", 100f);
                changes.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = victim.Id, Key = "hp", FloatValue = Mathf.Max(0f, currentHp - finalDmg) });
                changes.Add(new WorldChange { Type = ChangeType.AddTag, NodeId = victim.Id, Tag = "paralyzed" }); // 麻痹

                Debug.Log($"<color=red>[天雷惩戒] 闪雷劈中了角色 {victim.Id}，造成了 {finalDmg} 点导电伤害！</color>");
            }
            // 2. 避雷针接收端：蓄能
            else if (victim.HasTag("lightning_rod"))
            {
                float currentCharge = victim.GetNumericProp("stored_charge", 0f);
                changes.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = victim.Id, Key = "stored_charge", FloatValue = currentCharge + 20f });
                Debug.Log($"<color=yellow>[天雷相生] 闪雷劈中了避雷针 {victim.Id}，能量被安全吸收转化 (蓄能: {currentCharge + 20f})。</color>");
            }
            // 3. 木质植被接收端：焦木化 (木生火的极致)
            else if (victim.HasTag("tree"))
            {
                changes.Add(new WorldChange { Type = ChangeType.RemoveNode, NodeId = victim.Id });
                // 原地生成焦木节点
                string burntWoodId = $"obj_burnt_wood_{UnityEngine.Random.Range(100, 999)}";
                changes.Add(new WorldChange { Type = ChangeType.AddNode, NodeId = burntWoodId, NodeType = "Object", Category = "object" });
                changes.Add(new WorldChange { Type = ChangeType.AddTag, NodeId = burntWoodId, Tag = "burnt_wood" });
                changes.Add(new WorldChange { Type = ChangeType.AddTag, NodeId = burntWoodId, Tag = "flammable" });
                changes.Add(new WorldChange { Type = ChangeType.AddTag, NodeId = burntWoodId, Tag = "material" });
                changes.Add(new WorldChange { Type = ChangeType.AddEdge, SourceId = burntWoodId, TargetId = targetLoc.Id, EdgeCategory = "located_in" });

                Debug.Log($"<color=orange>[天雷克木] 闪雷击碎了大树 {victim.Id}，在原地留下了一块雷击木焦炭。</color>");
            }
            // 4. 其它木制建筑易燃物：起火
            else if (victim.HasTag("flammable") && !victim.HasTag("fire"))
            {
                changes.Add(new WorldChange { Type = ChangeType.AddTag, NodeId = victim.Id, Tag = "fire" });
                changes.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = victim.Id, Key = "fuel_duration", FloatValue = 4f });
                changes.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = victim.Id, Key = "heat_source", FloatValue = 15f });
                Debug.Log($"<color=red>[天雷生火] 闪雷劈中了易燃物 {victim.Id}，直接将其引燃了！</color>");
            }
        }

        private string SelectLightningVictimInLocation(WorldGraph graph, string locId)
        {
            var incomingEdges = graph.GetInEdges(locId, "located_in");
            List<GraphNode> candidates = new List<GraphNode>();
            List<float> weights = new List<float>();
            float total = 0f;

            foreach (var edge in incomingEdges)
            {
                GraphNode node = graph.GetNode(edge.SourceId);
                if (node == null) continue;

                // 只有角色、大树、易燃物、避雷针可被天雷攻击
                if (node.HasTag("character") || node.HasTag("tree") || node.HasTag("flammable") || node.HasTag("lightning_rod"))
                {
                    float w = 1.0f + node.GetNumericProp("conductive_factor", 0f);
                    candidates.Add(node);
                    weights.Add(w);
                    total += w;
                }
            }

            if (candidates.Count == 0) return null;

            float roll = UnityEngine.Random.Range(0f, total);
            float sum = 0f;
            for (int i = 0; i < candidates.Count; i++)
            {
                sum += weights[i];
                if (roll <= sum) return candidates[i].Id;
            }
            return candidates[0].Id;
        }

        // ==========================================
        // 核心风火联动逻辑
        // ==========================================

        private void ExecuteFireCombustionAndSpread(WorldGraph graph, GraphNode config, List<GraphNode> locations, float windForce, float rainIntensity, List<WorldChange> changes)
        {
            List<GraphNode> fireNodes = graph.QueryNodesByTag("fire");
            if (fireNodes.Count == 0) return;

            float windDecayCoeff = config != null ? config.GetNumericProp("wind_decay_coefficient", 0.2f) : 0.2f;
            float windSpreadBonus = config != null ? config.GetNumericProp("wind_spread_bonus", 0.3f) : 0.3f;

            foreach (var node in fireNodes)
            {
                string locId = GetLocationOfNode(graph, node.Id);
                if (string.IsNullOrEmpty(locId)) continue;

                GraphNode locNode = graph.GetNode(locId);
                bool isOutdoor = locNode != null && !locNode.HasTag("indoor");

                // 1. 雨淋熄火判定
                if (isOutdoor && rainIntensity > 0f)
                {
                    float extResist = node.GetNumericProp("extinguish_resistance", 0f);
                    float extinguishProb = (1f - extResist) * rainIntensity;
                    if (UnityEngine.Random.value < extinguishProb)
                    {
                        changes.Add(new WorldChange { Type = ChangeType.RemoveTag, NodeId = node.Id, Tag = "fire" });
                        changes.Add(new WorldChange { Type = ChangeType.AddTag, NodeId = node.Id, Tag = "ashes" });
                        Debug.Log($"<color=orange>[被动环境] 燃烧中的火源 {node.Id} 被雨水浇熄了。</color>");
                        continue; // 被淋灭则跳过燃料消耗
                    }
                }

                // 2. 强风吹熄微弱火把
                if (isOutdoor && windForce >= 3.0f)
                {
                    float heat = node.GetNumericProp("heat_source", 0f);
                    float extResist = node.GetNumericProp("extinguish_resistance", 0f);
                    if (heat < 10f && extResist < 0.8f && UnityEngine.Random.value < 0.4f)
                    {
                        changes.Add(new WorldChange { Type = ChangeType.RemoveTag, NodeId = node.Id, Tag = "fire" });
                        changes.Add(new WorldChange { Type = ChangeType.AddTag, NodeId = node.Id, Tag = "ashes" });
                        Debug.Log($"<color=orange>[被动环境] 微弱火把 {node.Id} 被强风吹灭了。</color>");
                        continue;
                    }
                }

                // 3. 燃料消耗判定 (风吹火急烧)
                float fuel = node.GetNumericProp("fuel_duration", -1f);
                if (fuel > 0f)
                {
                    float windAcc = node.GetNumericProp("wind_acceleration", 1.0f);
                    float fuelDrain = 1.0f;
                    if (isOutdoor && windForce > 1.0f)
                    {
                        fuelDrain += windForce * windDecayCoeff * windAcc;
                    }

                    float newFuel = Mathf.Max(0f, fuel - fuelDrain);
                    changes.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = node.Id, Key = "fuel_duration", FloatValue = newFuel });

                    if (newFuel <= 0f)
                    {
                        // 燃料烧完，化为肥料草木灰
                        changes.Add(new WorldChange { Type = ChangeType.RemoveTag, NodeId = node.Id, Tag = "fire" });
                        changes.Add(new WorldChange { Type = ChangeType.AddTag, NodeId = node.Id, Tag = "ashes" });

                        if (locNode != null)
                        {
                            float currentNutrients = locNode.GetNumericProp("nutrients", 50f);
                            changes.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = locId, Key = "nutrients", FloatValue = Mathf.Min(100f, currentNutrients + 15f) });
                        }
                        Debug.Log($"<color=orange>[被动环境] 火源 {node.Id} 燃料燃尽，化为余烬肥田。</color>");
                        continue;
                    }
                }

                // 4. 火势蔓延判定 (大风助蔓延)
                float spreadChance = node.GetNumericProp("spread_chance", 0.05f);
                float locSpreadMult = GetFireSpreadMultiplier(locNode);
                spreadChance *= locSpreadMult;

                if (isOutdoor && windForce > 1.0f)
                {
                    spreadChance *= (1.0f + windForce * windSpreadBonus);
                }

                if (UnityEngine.Random.value < spreadChance)
                {
                    string target = FindFlammableTargetInLocation(graph, locId);
                    if (!string.IsNullOrEmpty(target))
                    {
                        changes.Add(new WorldChange { Type = ChangeType.AddTag, NodeId = target, Tag = "fire" });
                        changes.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = target, Key = "fuel_duration", FloatValue = 4f });
                        changes.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = target, Key = "heat_source", FloatValue = 15f });
                        Debug.Log($"<color=red>[火灾蔓延] 火势从 {node.Id} 蔓延引燃了 {target}！</color>");
                    }
                }
            }
        }

        private static float GetFireSpreadMultiplier(GraphNode loc)
        {
            float baseline = 1.0f;
            if (loc != null)
            {
                baseline = loc.GetNumericProp("fire_spread_multiplier", 1.0f);
            }

            // 会话覆盖整键替换 baseline（与蒸发倍率同形；不写 SSOT）
            return AdaptiveTunableGate.GetEffective(
                AdaptiveTunableGate.KeyFireSpreadMultiplier,
                baseline);
        }

        private string FindFlammableTargetInLocation(WorldGraph graph, string locId)
        {
            var edges = graph.GetInEdges(locId, "located_in");
            foreach (var edge in edges)
            {
                GraphNode node = graph.GetNode(edge.SourceId);
                if (node != null && node.HasTag("flammable") && !node.HasTag("fire"))
                {
                    return node.Id;
                }
            }
            return null;
        }

        // ==========================================
        // 核心金属锈蚀磨损逻辑
        // ==========================================

        private void ExecuteMetalRusting(WorldGraph graph, GraphNode config, List<WorldChange> changes)
        {
            List<GraphNode> metallicNodes = graph.QueryNodesByTag("metallic");
            if (metallicNodes.Count == 0) return;

            float rustCoeff = config != null ? config.GetNumericProp("rust_coefficient", 0.05f) : 0.05f;

            foreach (var node in metallicNodes)
            {
                // 只有被淋湿了的金属道具才会锈蚀耐久
                if (node.HasTag("wet"))
                {
                    float rustRate = node.GetNumericProp("rust_rate", 1.0f);
                    float durability = node.GetNumericProp("durability", 100f);

                    if (durability > 0f)
                    {
                        float finalDurability = Mathf.Max(0f, durability - rustRate * rustCoeff);
                        changes.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = node.Id, Key = "durability", FloatValue = finalDurability });
                    }
                }
            }
        }

        private string GetLocationOfNode(WorldGraph graph, string nodeId)
        {
            var edges = graph.GetOutEdges(nodeId, "located_in");
            return edges.Count > 0 ? edges[0].TargetId : null;
        }
    }
}
