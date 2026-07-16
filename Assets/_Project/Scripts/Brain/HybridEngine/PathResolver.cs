using System;
using UnityEngine;

namespace Guishan.Brain.HybridEngine
{
    public static class PathResolver
    {
        public static float ResolveNumeric(string path, HybridEntity target, HybridEntity actor)
        {
            if (string.IsNullOrEmpty(path)) return 0f;

            string[] parts = path.Split('.');
            if (parts.Length < 2) return 0f;

            string source = parts[0].ToLower();
            string key = parts[1].ToLower();

            HybridEntity entity = (source == "target") ? target : (source == "actor" ? actor : null);

            if (entity == null)
            {
                // 环境参数映射，策划可通过 environment.xxx 提取天气/时间
                if (source == "environment")
                {
                    if (key == "time")
                    {
                        return TimeManager.Instance != null ? (float)TimeManager.Instance.CurrentTime.ToTotalKe() : 0f;
                    }
                    if (key == "weather")
                    {
                        // 假设 0=晴, 1=雨, 2=暴雪
                        return (float)RuleEngine.Instance.CurrentWeather;
                    }
                }
                return 0f;
            }

            // 1. 强类型物理底盘直接提取，零哈希检索开销
            if (key == "hp") return entity.hp;
            if (key == "temperature" || key == "temp") return entity.temperature;
            if (key == "wetness" || key == "wet") return entity.wetness;
            if (key == "growth_progress") return entity.growth_progress;

            // 2. 二级子属性 custom 字典提取
            if (key == "custom" && parts.Length >= 3)
            {
                string dictKey = parts[2];
                if (entity.custom.TryGetValue(dictKey, out float val))
                {
                    return val;
                }
            }

            // 3. Fallback: 直接在 custom 字典里找第一级
            if (entity.custom.TryGetValue(key, out float fallbackVal))
            {
                return fallbackVal;
            }

            return 0f;
        }

        public static bool ResolveBoolean(string path, HybridEntity target, HybridEntity actor, string op, string rightValue)
        {
            if (string.IsNullOrEmpty(path)) return false;

            string[] parts = path.Split('.');
            if (parts.Length < 2) return false;

            string source = parts[0].ToLower();
            string key = parts[1].ToLower();

            HybridEntity entity = (source == "target") ? target : (source == "actor" ? actor : null);

            if (entity == null) return false;

            // 判定 tags 或 custom_tags
            if (key == "tags" || key == "custom_tags")
            {
                var collection = (key == "tags") ? entity.tags : entity.custom_tags;
                if (op.Equals("contains", StringComparison.OrdinalIgnoreCase))
                {
                    return collection.Contains(rightValue);
                }
                if (op.Equals("not_contains", StringComparison.OrdinalIgnoreCase))
                {
                    return !collection.Contains(rightValue);
                }
            }

            return false;
        }

        public static void WriteNumeric(string path, HybridEntity target, HybridEntity actor, string op, float value)
        {
            if (string.IsNullOrEmpty(path)) return;

            string[] parts = path.Split('.');
            if (parts.Length < 2) return;

            string source = parts[0].ToLower();
            string key = parts[1].ToLower();

            HybridEntity entity = (source == "target") ? target : (source == "actor" ? actor : null);
            if (entity == null) return;

            // 执行修改逻辑
            if (key == "hp")
            {
                entity.hp = ApplyOperation(entity.hp, op, value);
                return;
            }
            if (key == "temperature" || key == "temp")
            {
                entity.temperature = ApplyOperation(entity.temperature, op, value);
                return;
            }
            if (key == "wetness" || key == "wet")
            {
                entity.wetness = ApplyOperation(entity.wetness, op, value);
                return;
            }
            if (key == "growth_progress")
            {
                entity.growth_progress = ApplyOperation(entity.growth_progress, op, value);
                return;
            }

            // 写入 custom 字典
            if (key == "custom" && parts.Length >= 3)
            {
                string dictKey = parts[2];
                entity.custom.TryGetValue(dictKey, out float curVal);
                entity.custom[dictKey] = ApplyOperation(curVal, op, value);
                return;
            }

            // 直接写入 custom 第一级
            entity.custom.TryGetValue(key, out float fallbackVal);
            entity.custom[key] = ApplyOperation(fallbackVal, op, value);
        }

        private static float ApplyOperation(float current, string op, float val)
        {
            switch (op.ToLower())
            {
                case "set": return val;
                case "add": return current + val;
                case "subtract": return current - val;
                case "multiply": return current * val;
                default: return val;
            }
        }
    }
}
