using System;
using System.Collections.Generic;
using UnityEngine;
using Guishan.Box;
using Guishan.Brain.Config;
using Guishan.Shared;

namespace Guishan.Brain
{
    // =============================================================================
    // 模块定位：脑 / 规则② 客观自然（分相 Phase 1 · 地脉传导）
    // 职责：时辰 tick 下 Location 节点温传、水汽、融雪、作物、阴阳死气与邻格传导。
    // 关联：Rule_WeatherCycle(Phase0) → PhaseRuleBridge → Rule_EnvironmentPhysics → ApplyChange。
    // 扩展：调参改 world_rules_config / 地块 prop；新地脉规则加 Rule_* + Bootstrap 注册 Phase。
    // 红线：只经批准写箱路径；生产禁 legacy RuleEngine.RegisterRule（BL-010）。
    // 文档：brain-rule-entry-directory §1 ② · entity_rules
    // =============================================================================
    public class Rule_EnvironmentPhysics : IRule
    {
        public string Id => "Rule_EnvironmentPhysics";
        public string TriggerEventType => "time_tick_shichen"; // 监听时辰 Tick
        public int Priority => 50; // 气象演变之后，天灾与状态影响之前运行

        public bool Evaluate(IReadOnlyWorldGraph graph, GameEvent evt)
        {
            return graph.NodeExists("world_state");
        }

        public RuleFlowControl Execute(WorldGraph graph, GameEvent evt)
        {
            GraphNode worldState = graph.GetNode("world_state");
            GraphNode config = graph.GetNode("world_rules_config");
            if (worldState == null) return RuleFlowControl.Continue;

            // 1. 获取全局天气物理场参数 (发射器信号)
            string weather = worldState.GetStringProp("weather", "clear");
            float rainIntensity = worldState.GetNumericProp("rain_intensity", 0f);
            float windForce = worldState.GetNumericProp("wind_force", 0f);
            float tempOffset = worldState.GetNumericProp("temperature_offset", 0f);

            // 获取时间信息判断昼夜 (阴阳判定)
            GameTime currentTime = graph.GetCurrentTime();
            bool isNoon = currentTime.Shichen == 3; // 午时 (阳极)
            bool isMidnight = currentTime.Shichen == 9; // 子时 (阴极)

            // 获取全图所有地块节点
            List<GraphNode> locations = graph.QueryNodesByTag("location");
            if (locations.Count == 0) return RuleFlowControl.Continue;

            List<WorldChange> changes = new List<WorldChange>();

            // 2. 第一阶段：各独立地块被动物理结算
            foreach (var loc in locations)
            {
                // A. 地温传导结算 (火能与室内保温)
                float locTemp = CalculateLocationTemperature(graph, config, loc, tempOffset);
                changes.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = loc.Id, Key = "temperature", FloatValue = locTemp });

                // B. 土壤湿度结算 (雨水补充与风力蒸发)
                float locMoisture = CalculateSoilMoisture(config, loc, rainIntensity, windForce);
                changes.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = loc.Id, Key = "moisture", FloatValue = locMoisture });

                // C. 积雪与融雪结算 (温水三相流变)
                float locSnow = CalculateSnowAndMelting(config, loc, locTemp, weather, ref locMoisture);
                changes.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = loc.Id, Key = "snow_depth", FloatValue = locSnow });

                // D. 结冰路面状态维护
                bool isFrozen = loc.HasTag("frozen");
                float freezeThreshold = config != null ? config.GetNumericProp("freeze_moisture_threshold", 30f) : 30f;
                if (locTemp <= 0f && locMoisture >= freezeThreshold)
                {
                    if (!isFrozen) changes.Add(new WorldChange { Type = ChangeType.AddTag, NodeId = loc.Id, Tag = "frozen" });
                }
                else
                {
                    if (isFrozen) changes.Add(new WorldChange { Type = ChangeType.RemoveTag, NodeId = loc.Id, Tag = "frozen" });
                }

                // E. 阴阳死气与毒瘴流变
                CalculateYinYangAndCorruption(graph, config, loc, isNoon, isMidnight, changes);

                // F. 土生金矿物孕育
                CalculateOreSpawn(config, loc, changes);

                // G. 农作物生长结算 (木克土与水生木)
                CalculateCropGrowth(graph, config, loc, locMoisture, changes);

                // H. 金生水冷凝结算 (夜间低温冷凝水汽)
                CalculateMetalCondensation(graph, config, loc, currentTime.Shichen, weather, locTemp, ref locMoisture, changes);
            }

            // 应用第一阶段的修改，以便第二阶段的传导读取最新状态
            foreach (var change in changes)
            {
                graph.ApplyChange(change);
            }
            changes.Clear();

            // 3. 第二阶段：跨地块物理传导计算 (水分渗透、热量扩散、死气蔓延)
            CalculateCrossLocationDiffusion(graph, config, locations, changes);

            // 应用第二阶段传导修改
            foreach (var change in changes)
            {
                graph.ApplyChange(change);
            }

            return RuleFlowControl.Continue;
        }

        // ==========================================
        // 核心被动物理公式计算模块
        // ==========================================

        private float CalculateLocationTemperature(WorldGraph graph, GraphNode config, GraphNode loc, float tempOffset)
        {
            float baseTemp = tempOffset;
            bool isIndoor = loc.HasTag("indoor");

            // 室内保温补偿
            if (isIndoor && baseTemp < 15f)
            {
                float indoorInsulation = config != null ? config.GetNumericProp("indoor_insulation_bonus", 12f) : 12f;
                baseTemp += indoorInsulation;
            }

            // 累加地块内所有实体的 heat_source 辐射值
            float heatSum = 0f;
            var incomingEdges = graph.GetInEdges(loc.Id, "located_in");
            foreach (var edge in incomingEdges)
            {
                GraphNode innerNode = graph.GetNode(edge.SourceId);
                // 必须处于燃烧状态的节点才散发热量
                if (innerNode != null && innerNode.HasTag("fire"))
                {
                    heatSum += innerNode.GetNumericProp("heat_source", 0f);
                }
            }

            float heatEff = config != null ? config.GetNumericProp("heat_source_efficiency", 1.0f) : 1.0f;
            return baseTemp + heatSum * heatEff;
        }

        private float CalculateSoilMoisture(GraphNode config, GraphNode loc, float rainIntensity, float windForce)
        {
            float moisture = loc.GetNumericProp("moisture", 50f);

            if (rainIntensity > 0f)
            {
                // 雨天补水
                float rainGain = config != null ? config.GetNumericProp("rain_moisture_gain", 25f) : 25f;
                moisture += rainIntensity * rainGain;
            }
            else
            {
                // 晴天风干自然蒸发
                float baseEvap = config != null ? config.GetNumericProp("base_evap_rate", 5f) : 5f;
                float windEvapFactor = config != null ? config.GetNumericProp("wind_evap_factor", 2f) : 2f;
                float locEvapMult = GetEvaporationMultiplier(loc);

                float evap = (baseEvap + windForce * windEvapFactor) * locEvapMult;
                moisture -= evap;
            }

            return Mathf.Clamp(moisture, 0f, 100f);
        }

        private static float GetEvaporationMultiplier(GraphNode loc)
        {
            float baseline = 1.0f;
            if (loc != null)
            {
                if (loc.HasNumericProp("evaporation_multiplier"))
                {
                    baseline = loc.GetNumericProp("evaporation_multiplier", 1.0f);
                }
                else
                {
                    // Compatibility: old seeds used this key for evaporation terrain tuning.
                    baseline = loc.GetNumericProp("fire_decay_multiplier", 1.0f);
                }
            }

            // P3：会话覆盖（若有）替换地块 baseline；默认不落盘 SSOT
            return AdaptiveTunableGate.GetEffective(
                AdaptiveTunableGate.KeyEvaporationMultiplier,
                baseline);
        }

        private float CalculateSnowAndMelting(GraphNode config, GraphNode loc, float temp, string weather, ref float moisture)
        {
            float snow = loc.GetNumericProp("snow_depth", 0f);

            // 暴雪天积雪
            if (weather == "blizzard" && !loc.HasTag("indoor"))
            {
                float snowAccum = config != null ? config.GetNumericProp("blizzard_snow_accumulation", 10f) : 10f;
                snow += snowAccum;
            }

            // 温度高于 0℃ 融雪并补水
            if (temp > 0f && snow > 0f)
            {
                float meltRate = config != null ? config.GetNumericProp("snow_melt_rate", 0.5f) : 0.5f;
                float meltAmount = temp * meltRate;
                meltAmount = Mathf.Min(meltAmount, snow);

                snow -= meltAmount;
                moisture = Mathf.Clamp(moisture + meltAmount * 1.0f, 0f, 100f); // 融雪归水 1:1
            }

            return snow;
        }

        private void CalculateYinYangAndCorruption(WorldGraph graph, GraphNode config, GraphNode loc, bool isNoon, bool isMidnight, List<WorldChange> changes)
        {
            float currentYinYang = loc.GetNumericProp("yin_yang_balance", 0f);
            float currentCorruption = loc.GetNumericProp("corruption", 0f);

            // 1. 统计地块内的生死辐射能
            float yangSum = 0f;
            float yinSum = 0f;

            var incomingEdges = graph.GetInEdges(loc.Id, "located_in");
            foreach (var edge in incomingEdges)
            {
                GraphNode innerNode = graph.GetNode(edge.SourceId);
                if (innerNode == null) continue;

                // 神像等提供阳气
                yangSum += innerNode.GetNumericProp("yang_growth_rate", 0f);
                // 尸体或鬼魂提供阴能 (Yin)
                if (innerNode.HasTag("corpse") || innerNode.HasTag("ghost"))
                {
                    yinSum += innerNode.GetNumericProp("yin_growth_rate", 8f);
                }
            }

            // 2. 根据时辰计算基准气运偏移
            float shichenOffset = 0f;
            if (isNoon) shichenOffset = 40f;      // 正午极阳
            if (isMidnight) shichenOffset = -40f; // 子时极阴

            float newYinYang = Mathf.Clamp(shichenOffset + yangSum - yinSum, -100f, 100f);
            changes.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = loc.Id, Key = "yin_yang_balance", FloatValue = newYinYang });

            // 3. 【正阳消死气】
            if (newYinYang > 50f && currentCorruption > 0f)
            {
                float decayRate = config != null ? config.GetNumericProp("corruption_sun_decay_rate", 0.1f) : 0.1f;
                changes.Add(new WorldChange {
                    Type = ChangeType.ModifyNumericProp,
                    NodeId = loc.Id,
                    Key = "corruption",
                    FloatValue = Mathf.Max(0f, currentCorruption - currentCorruption * decayRate)
                });
            }

            // 4. 【极阴爆毒瘴】
            float miasmaThreshold = config != null ? config.GetNumericProp("miasma_spawn_threshold", -50f) : -50f;
            if (newYinYang < miasmaThreshold && isMidnight)
            {
                changes.Add(new WorldChange {
                    Type = ChangeType.ModifyNumericProp,
                    NodeId = loc.Id,
                    Key = "corruption",
                    FloatValue = Mathf.Min(100f, currentCorruption + 10f)
                });

                // 如果尚未生成瘴气，在此 Location 生成一个毒瘴节点
                if (!HasMiasmaInLocation(graph, loc.Id))
                {
                    string miasmaId = $"obj_miasma_{loc.Id}_{UnityEngine.Random.Range(100, 999)}";
                    changes.Add(new WorldChange { Type = ChangeType.AddNode, NodeId = miasmaId, NodeType = "Object", Category = "object" });
                    changes.Add(new WorldChange { Type = ChangeType.AddTag, NodeId = miasmaId, Tag = "miasma" });
                    changes.Add(new WorldChange { Type = ChangeType.AddTag, NodeId = miasmaId, Tag = "toxic" });
                    changes.Add(new WorldChange { Type = ChangeType.AddEdge, SourceId = miasmaId, TargetId = loc.Id, EdgeCategory = "located_in" });
                }
            }
        }

        private void CalculateOreSpawn(GraphNode config, GraphNode loc, List<WorldChange> changes)
        {
            float nutrients = loc.GetNumericProp("nutrients", 50f);
            float corruption = loc.GetNumericProp("corruption", 0f);

            // 长期肥沃灵秀，则累计矿脉进度
            if (nutrients > 80f && corruption < 10f)
            {
                float currentProgress = loc.GetNumericProp("ore_spawn_progress", 0f);
                changes.Add(new WorldChange {
                    Type = ChangeType.ModifyNumericProp,
                    NodeId = loc.Id,
                    Key = "ore_spawn_progress",
                    FloatValue = Mathf.Min(100f, currentProgress + 10f)
                });
            }
        }

        private void CalculateCropGrowth(WorldGraph graph, GraphNode config, GraphNode loc, float moisture, List<WorldChange> changes)
        {
            float nutrients = loc.GetNumericProp("nutrients", 50f);
            float corruption = loc.GetNumericProp("corruption", 0f);

            // 寻找地块里种植的作物
            var incomingEdges = graph.GetInEdges(loc.Id, "planted_in");
            foreach (var edge in incomingEdges)
            {
                GraphNode cropNode = graph.GetNode(edge.SourceId);
                if (cropNode == null || !cropNode.HasTag("crop")) continue;

                float waterCons = cropNode.GetNumericProp("water_consumption", 5f);
                float nutCons = cropNode.GetNumericProp("nutrient_consumption", 2f);
                float growthStage = cropNode.GetNumericProp("growth_stage", 0f);
                float wilt = cropNode.GetNumericProp("wilt_progress", 0f);

                // 作物生生死结算
                if (moisture >= waterCons && nutrients >= nutCons && corruption < 30f)
                {
                    // 1. 扣减土地水肥
                    moisture = Mathf.Max(0f, moisture - waterCons);
                    changes.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = loc.Id, Key = "moisture", FloatValue = moisture });

                    float newNutrients = Mathf.Max(0f, nutrients - nutCons);
                    changes.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = loc.Id, Key = "nutrients", FloatValue = newNutrients });

                    // 2. 作物累加生长
                    float growthSpeed = cropNode.GetNumericProp("growth_speed", 10f);
                    float fertBonus = config != null ? config.GetNumericProp("fertilizer_bonus", 0.5f) : 0.5f;

                    // 肥力提供加速
                    float speedScale = 1.0f + (newNutrients / 100f) * fertBonus;
                    float newStage = Mathf.Min(100f, growthStage + growthSpeed * speedScale);
                    changes.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = cropNode.Id, Key = "growth_stage", FloatValue = newStage });

                    if (newStage >= 100f && !cropNode.HasTag("mature"))
                    {
                        changes.Add(new WorldChange { Type = ChangeType.AddTag, NodeId = cropNode.Id, Tag = "mature" });
                    }
                }
                else
                {
                    // 缺水/缺肥/死气污染 -> 累加枯萎
                    float wiltRate = config != null ? config.GetNumericProp("wilt_rate", 15f) : 15f;
                    float newWilt = Mathf.Min(100f, wilt + wiltRate);
                    changes.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = cropNode.Id, Key = "wilt_progress", FloatValue = newWilt });

                    if (newWilt >= 100f)
                    {
                        // 作物枯死，剥离 crop 标签，转为枯木
                        changes.Add(new WorldChange { Type = ChangeType.RemoveTag, NodeId = cropNode.Id, Tag = "crop" });
                        changes.Add(new WorldChange { Type = ChangeType.AddTag, NodeId = cropNode.Id, Tag = "dry_wood" });
                        changes.Add(new WorldChange { Type = ChangeType.AddTag, NodeId = cropNode.Id, Tag = "flammable" });
                    }
                }
            }
        }

        private float CalculateMetalCondensation(WorldGraph graph, GraphNode config, GraphNode loc, int shichen, string weather, float temp, ref float moisture, List<WorldChange> changes)
        {
            // 触发条件：夜间（shichen >= 7 或 <= 3）、非降水（clear/overcast）、地温 < 10度、湿度 < 90
            bool isNight = (shichen >= 7 || shichen <= 3);
            bool isDryWeather = (weather == "clear" || weather == "overcast");
            float moistureThreshold = 90f;

            if (!isNight || !isDryWeather || temp >= 10f || moisture >= moistureThreshold)
            {
                return 0f;
            }

            float totalCondensation = 0f;
            float defaultCondRate = config != null ? config.GetNumericProp("default_condensation_rate", 2.0f) : 2.0f;

            var incomingEdges = graph.GetInEdges(loc.Id, "located_in");
            foreach (var edge in incomingEdges)
            {
                GraphNode innerNode = graph.GetNode(edge.SourceId);
                if (innerNode != null && innerNode.HasTag(WorldKeys.Tags.Metallic))
                {
                    float condRate = innerNode.GetNumericProp(WorldKeys.Props.CondensationRate, defaultCondRate);
                    totalCondensation += condRate;

                    // 增加金属节点属性 condensation_charge (蓄水进度)
                    float currentCharge = innerNode.GetNumericProp("condensation_charge", 0f);
                    changes.Add(new WorldChange
                    {
                        Type = ChangeType.ModifyNumericProp,
                        NodeId = innerNode.Id,
                        Key = "condensation_charge",
                        FloatValue = currentCharge + condRate
                    });
                }
            }

            if (totalCondensation > 0f)
            {
                moisture = Mathf.Min(moisture + totalCondensation, 100f);
                changes.Add(new WorldChange
                {
                    Type = ChangeType.ModifyNumericProp,
                    NodeId = loc.Id,
                    Key = "moisture",
                    FloatValue = moisture
                });
            }

            return totalCondensation;
        }

        // ==========================================
        // 4. 第三阶段：跨地块传导公式计算 (水分径流、热量扩散、死气蔓延)
        // ==========================================

        private void CalculateCrossLocationDiffusion(WorldGraph graph, GraphNode config, List<GraphNode> locations, List<WorldChange> changes)
        {
            float moistureDiffRate = config != null ? config.GetNumericProp("moisture_diffusion_rate", 0.1f) : 0.1f;
            float tempDiffRate = config != null ? config.GetNumericProp("temp_diffusion_rate", 0.15f) : 0.15f;
            float corrDiffRate = config != null ? config.GetNumericProp("corruption_diffusion_rate", 0.08f) : 0.08f;

            HashSet<string> processedPairs = new HashSet<string>();

            foreach (var locA in locations)
            {
                var neighbors = graph.GetOutEdges(locA.Id, "connected_to");
                foreach (var edge in neighbors)
                {
                    string locBId = edge.TargetId;
                    GraphNode locB = graph.GetNode(locBId);
                    if (locB == null || !locB.HasTag("location")) continue;

                    // 防重复计算无向连接
                    string pairKey = locA.Id.CompareTo(locBId) < 0 ? $"{locA.Id}_{locBId}" : $"{locBId}_{locA.Id}";
                    if (processedPairs.Contains(pairKey)) continue;
                    processedPairs.Add(pairKey);

                    // A. 水分扩散径流 (从干流往湿)
                    float moistureA = locA.GetNumericProp("moisture", 50f);
                    float moistureB = locB.GetNumericProp("moisture", 50f);
                    if (Mathf.Abs(moistureA - moistureB) > 5f)
                    {
                        float deltaM = (moistureA - moistureB) * moistureDiffRate;
                        changes.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = locA.Id, Key = "moisture", FloatValue = moistureA - deltaM });
                        changes.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = locBId, Key = "moisture", FloatValue = moistureB + deltaM });
                    }

                    // B. 温度热力平衡扩散
                    float tempA = locA.GetNumericProp("temperature", 15f);
                    float tempB = locB.GetNumericProp("temperature", 15f);
                    if (Mathf.Abs(tempA - tempB) > 3f)
                    {
                        float deltaT = (tempA - tempB) * tempDiffRate;
                        changes.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = locA.Id, Key = "temperature", FloatValue = tempA - deltaT });
                        changes.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = locBId, Key = "temperature", FloatValue = tempB + deltaT });
                    }

                    // C. 死气污染跨地脉蔓延
                    float corrA = locA.GetNumericProp("corruption", 0f);
                    float corrB = locB.GetNumericProp("corruption", 0f);
                    if (Mathf.Abs(corrA - corrB) > 5f)
                    {
                        float deltaC = (corrA - corrB) * corrDiffRate;
                        changes.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = locA.Id, Key = "corruption", FloatValue = corrA - deltaC });
                        changes.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = locBId, Key = "corruption", FloatValue = corrB + deltaC });
                    }
                }
            }
        }

        private bool HasMiasmaInLocation(WorldGraph graph, string locId)
        {
            var incomingEdges = graph.GetInEdges(locId, "located_in");
            foreach (var edge in incomingEdges)
            {
                GraphNode child = graph.GetNode(edge.SourceId);
                if (child != null && child.HasTag("miasma")) return true;
            }
            return false;
        }
    }
}
