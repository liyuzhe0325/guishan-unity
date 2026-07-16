using System;
using System.Collections.Generic;
using UnityEngine;
using Guishan.Box;
using Guishan.Shared;

namespace Guishan.Brain.Causality
{
    public class CausalConditionMatcher
    {
        private static CausalConditionMatcher _instance;
        public static CausalConditionMatcher Instance => _instance ?? (_instance = new CausalConditionMatcher());

        // 帧缓存：在同一个 FrameCount 中避免重复从数据库拉取属性
        private int _lastCachedFrame = -1;
        private Dictionary<string, float> _numericCache = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        private Dictionary<string, string> _stringCache = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        private void UpdateCacheIfNeeded()
        {
            int currentFrame = Time.frameCount;
            if (currentFrame == _lastCachedFrame) return;

            _lastCachedFrame = currentFrame;
            _numericCache.Clear();
            _stringCache.Clear();

            // 从 WorldGraph 中读取全局世界节点 (world_state) 的属性并预缓存
            var graph = WorldGraphLocator.Active;
            var worldNode = graph.GetNode("world_state");
            if (worldNode != null)
            {
                // 例如：seal_strength, temperature
                _numericCache["world.seal_strength"] = worldNode.GetNumericProp("seal_strength");
                _numericCache["world.temperature"] = worldNode.GetNumericProp("temperature");
            }
            else
            {
                // Fallback 用于测试环境
                _numericCache["world.seal_strength"] = 100f;
                _numericCache["world.temperature"] = 15f;
            }
        }

        public float GetCachedNumeric(string key)
        {
            UpdateCacheIfNeeded();
            if (_numericCache.TryGetValue(key, out float val)) return val;

            // 如果缓存中没有，尝试动态到数据库中抓取
            if (key.StartsWith("world.", StringComparison.OrdinalIgnoreCase))
            {
                return 0f;
            }

            // 例如 npc_laotie.corruption
            string[] parts = key.Split('.');
            if (parts.Length == 2)
            {
                var node = WorldGraphLocator.Active.GetNode(parts[0]);
                if (node != null)
                {
                    float val2 = node.GetNumericProp(parts[1]);
                    _numericCache[key] = val2;
                    return val2;
                }
            }

            return 0f;
        }

        public string GetCachedString(string key)
        {
            UpdateCacheIfNeeded();
            if (_stringCache.TryGetValue(key, out string val)) return val;

            string[] parts = key.Split('.');
            if (parts.Length == 2)
            {
                var node = WorldGraphLocator.Active.GetNode(parts[0]);
                if (node != null)
                {
                    string val2 = node.GetStringProp(parts[1]);
                    _stringCache[key] = val2;
                    return val2;
                }
            }
            return "";
        }

        /// <summary>
        /// 对因果条件做高效率短路计算
        /// </summary>
        public bool EvaluateChainConditions(CausalChainConfig chain, GameEvent triggerEvent, out string rejectReason)
        {
            rejectReason = "";
            if (chain == null) return false;

            if (string.IsNullOrEmpty(chain.trigger_conditions))
            {
                return true; // 没有配置条件则默认为满足
            }

            // 极速匹配常用条件表达式
            // 格式 A: "world.seal_strength < 50"
            // 格式 B: "npc.corruption > 0.7" ➔ 自动使用 triggerEvent.TargetId 替换 npc
            string expr = chain.trigger_conditions.Trim();

            // 预处理表达式中的 "npc."
            if (expr.Contains("npc.") && triggerEvent != null)
            {
                expr = expr.Replace("npc.", triggerEvent.TargetId + ".");
            }
            if (expr.Contains("player.") && triggerEvent != null)
            {
                expr = expr.Replace("player.", "player."); // 假定图数据库节点就叫 player
            }

            bool passed = EvaluateExpression(expr, out rejectReason);
            if (!passed)
            {
                rejectReason = $"因果链 [{chain.chain_id}] 条件评估未通过: 表达式 '{chain.trigger_conditions}' 判定失败。原因: {rejectReason}";
            }

            return passed;
        }

        public bool EvaluateExpression(string expr, out string rejectReason)
        {
            rejectReason = "";
            // 支持简单的操作符匹配： <, >, ==, <=, >=, !=
            string op = "";
            int opIdx = -1;

            string[] operators = new string[] { "<=", ">=", "==", "!=", "<", ">" };
            foreach (var o in operators)
            {
                opIdx = expr.IndexOf(o);
                if (opIdx != -1)
                {
                    op = o;
                    break;
                }
            }

            if (opIdx == -1)
            {
                rejectReason = $"未识别的条件比对算子，算子表达式为: {expr}";
                return false;
            }

            string left = expr.Substring(0, opIdx).Trim();
            string right = expr.Substring(opIdx + op.Length).Trim();

            // 1. 读取左侧变量值
            float leftNum = GetCachedNumeric(left);

            // 2. 解析右侧数值
            if (float.TryParse(right, out float rightNum))
            {
                bool compareResult = false;
                switch (op)
                {
                    case "<": compareResult = leftNum < rightNum; break;
                    case ">": compareResult = leftNum > rightNum; break;
                    case "<=": compareResult = leftNum <= rightNum; break;
                    case ">=": compareResult = leftNum >= rightNum; break;
                    case "==": compareResult = Mathf.Approximately(leftNum, rightNum); break;
                    case "!=": compareResult = !Mathf.Approximately(leftNum, rightNum); break;
                }

                if (!compareResult)
                {
                    rejectReason = $"比对失败: {left}(实际值:{leftNum}) {op} {rightNum}(设定值)";
                    return false;
                }
                return true;
            }
            else
            {
                // 字符串比对（仅支持 == 和 !=）
                string leftStr = GetCachedString(left);
                // 除去右侧多余单双引号
                string rightClean = right.Replace("'", "").Replace("\"", "").Trim();
                bool stringResult = false;
                if (op == "==") stringResult = string.Equals(leftStr, rightClean, StringComparison.OrdinalIgnoreCase);
                if (op == "!=") stringResult = !string.Equals(leftStr, rightClean, StringComparison.OrdinalIgnoreCase);

                if (!stringResult)
                {
                    rejectReason = $"比对失败: {left}(实际值:'{leftStr}') {op} '{rightClean}'(设定值)";
                    return false;
                }
                return true;
            }
        }
    }
}
