using System;
using System.Collections.Generic;
using UnityEngine;
using Guishan.Box;
using Guishan.Shared;

namespace Guishan.Brain
{
    // =============================================================================
    // 模块定位：脑 / 规则② 客观自然（分相 Phase 0 · 天气演化）
    // 职责：时辰 tick 下按概率矩阵推进 world_state.weather；经 PhaseRuleBridge 注入分相引擎。
    // 关联：Bootstrap RegisterPhaseRule → PhaseRuleBridge → Rule_WeatherCycle → ApplyChange。
    // 扩展：调参改 world_rules_config / Design Config；新被动物理加 Rule_* + 注册 Phase，勿挂 legacy RuleEngine。
    // 红线：生产禁 RegisterRule 堆 legacy（BL-010）；数值走 config 节点，遵守 DEC-015/020 发射器原则。
    // 文档：brain-rule-entry-directory §1 ② · entity_rules / WorldKeys
    // =============================================================================
    public class Rule_WeatherCycle : IRule
    {
        public string Id => "Rule_WeatherCycle";
        public string TriggerEventType => "time_tick_shichen"; // 监听时辰Tick
        public int Priority => 40; // 气象优先于具体地表与状态结算

        private static readonly string[] WeatherTypes = { "clear", "overcast", "rain", "thunderstorm", "windy", "fog", "blizzard" };

        public bool Evaluate(IReadOnlyWorldGraph graph, GameEvent evt)
        {
            return graph.NodeExists("world_state");
        }

        public RuleFlowControl Execute(WorldGraph graph, GameEvent evt)
        {
            GraphNode worldState = graph.GetNode("world_state");
            GraphNode config = graph.GetNode("world_rules_config");
            if (worldState == null) return RuleFlowControl.Continue;

            GameTime currentTime = graph.GetCurrentTime();
            int currentKe = currentTime.ToTotalKe();

            // 1. 读取变天判定时辰间隔 (解耦自 config 节点)
            float changeInterval = config != null ? config.GetNumericProp("weather_change_interval_shichens", 6f) : 6f;
            int lastChangeKe = Mathf.RoundToInt(worldState.GetNumericProp("last_weather_change_ke", 0f));
            string currentWeather = worldState.GetStringProp("weather", "clear");

            // 判断是否达到了变天判定时辰数 (一时辰为4刻)
            if (currentKe - lastChangeKe >= changeInterval * 4)
            {
                string nextWeather = DetermineNextWeather(worldState, config, currentWeather);
                if (nextWeather != currentWeather)
                {
                    currentWeather = nextWeather;
                    graph.ApplyChange(new WorldChange {
                        Type = ChangeType.ModifyStringProp,
                        NodeId = "world_state",
                        Key = "weather",
                        StringValue = currentWeather
                    });

                    // 广播当前天气的全局物理参数信号（发射器模式，不直接干涉地块）
                    UpdateWeatherParameters(graph, config, currentWeather);

                    Debug.Log($"<color=teal>[天候法则] 气候变迁，天气演变为: 【{currentWeather}】 (时间: {currentTime})</color>");
                }

                // 更新变天时间戳
                graph.ApplyChange(new WorldChange {
                    Type = ChangeType.ModifyNumericProp,
                    NodeId = "world_state",
                    Key = "last_weather_change_ke",
                    FloatValue = currentKe
                });
            }

            return RuleFlowControl.Continue;
        }

        /// <summary>
        /// 核心插值公式：根据封印完整度混合气象概率
        /// </summary>
        private string DetermineNextWeather(GraphNode worldState, GraphNode config, string current)
        {
            // Eng-Clean CR-048：与因果侧 seal_strength 单源；旧键 seal_integrity 作别名兜底
            float sealIntegrity = worldState.GetNumericProp("seal_strength",
                worldState.GetNumericProp("seal_integrity", 100f));
            float t = Mathf.Clamp01((100f - sealIntegrity) / 100f); // 0f代表完好，1f代表彻底破碎

            float[] weights = new float[WeatherTypes.Length];
            float totalWeight = 0f;

            for (int i = 0; i < WeatherTypes.Length; i++)
            {
                string next = WeatherTypes[i];

                // 1. 获取常规季节天气权重 (解耦自 config)
                float normalWeight = GetFallbackWeight(current, next, false);
                if (config != null)
                {
                    normalWeight = config.GetNumericProp($"from_{current}_to_{next}_weight", normalWeight);
                }

                // 2. 获取结界坍缩状态恶劣气象权重 (解耦自 config)
                float corruptedWeight = GetFallbackWeight(current, next, true);
                if (config != null)
                {
                    corruptedWeight = config.GetNumericProp($"from_{current}_to_{next}_weight_corrupted", corruptedWeight);
                }

                // 3. 线性插值混合
                float finalWeight = Mathf.Lerp(normalWeight, corruptedWeight, t);
                weights[i] = finalWeight;
                totalWeight += finalWeight;
            }

            if (totalWeight <= 0f) return current;

            float roll = UnityEngine.Random.Range(0f, totalWeight);
            float sum = 0f;
            for (int i = 0; i < WeatherTypes.Length; i++)
            {
                sum += weights[i];
                if (roll <= sum)
                {
                    return WeatherTypes[i];
                }
            }

            return current;
        }

        /// <summary>
        /// 天候物理参数的静态广播发射（发射器职责，不直接修改地表）
        /// 所有初始参数均支持从 config 中通过系数覆盖，实现方案 B。
        /// </summary>
        private void UpdateWeatherParameters(WorldGraph graph, GraphNode config, string weather)
        {
            // 设定天候对应的默认物理场信号
            float rainIntensity = 0f;
            float windForce = 0f;
            float visibility = 1.0f;
            float tempOffset = 0f;

            switch (weather)
            {
                case "clear":
                    rainIntensity = 0f; windForce = 0f; visibility = 1.0f; tempOffset = 5f;
                    break;
                case "overcast":
                    rainIntensity = 0f; windForce = 1f; visibility = 0.8f; tempOffset = 0f;
                    break;
                case "rain":
                    rainIntensity = 0.5f; windForce = 1f; visibility = 0.6f; tempOffset = -3f;
                    break;
                case "thunderstorm":
                    rainIntensity = 1.0f; windForce = 4f; visibility = 0.4f; tempOffset = -5f;
                    break;
                case "windy":
                    rainIntensity = 0f; windForce = 3f; visibility = 0.9f; tempOffset = -2f;
                    break;
                case "fog":
                    rainIntensity = 0f; windForce = 0f; visibility = 0.3f; tempOffset = -1f;
                    break;
                case "blizzard":
                    rainIntensity = 0.8f; windForce = 5f; visibility = 0.2f; tempOffset = -20f;
                    break;
            }

            // 方案 B：允许从全局配置中覆盖和校准这些天气参数
            if (config != null)
            {
                rainIntensity = config.GetNumericProp($"{weather}_rain_intensity", rainIntensity);
                windForce = config.GetNumericProp($"{weather}_wind_force", windForce);
                visibility = config.GetNumericProp($"{weather}_visibility_factor", visibility);
                tempOffset = config.GetNumericProp($"{weather}_temperature_offset", tempOffset);
            }

            // 写入全局物理场信号
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_state", Key = "rain_intensity", FloatValue = rainIntensity });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_state", Key = "wind_force", FloatValue = windForce });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_state", Key = "visibility_factor", FloatValue = visibility });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_state", Key = "temperature_offset", FloatValue = tempOffset });

            // 随机生成当前时段的风向角 (0~360度)
            float randomAngle = UnityEngine.Random.Range(0f, 360f);
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_state", Key = "wind_angle", FloatValue = randomAngle });
        }

        private float GetFallbackWeight(string from, string to, bool corrupted)
        {
            if (!corrupted)
            {
                if (from == "clear")
                {
                    if (to == "clear") return 50f;
                    if (to == "overcast") return 30f;
                    if (to == "windy") return 15f;
                    if (to == "fog") return 5f;
                }
                if (from == "overcast")
                {
                    if (to == "clear") return 35f;
                    if (to == "overcast") return 30f;
                    if (to == "rain") return 25f;
                    if (to == "fog") return 10f;
                }
                return 10f;
            }
            else
            {
                if (to == "blizzard") return 50f;
                if (to == "thunderstorm") return 30f;
                if (to == "windy") return 20f;
                return 0f;
            }
        }
    }
}
