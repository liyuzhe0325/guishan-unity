// =============================================================================
// 模块定位：脑 / 配置 · P3 弱自适应门闩（非开放进化）
// 职责：仅对 Design Registry 已 live 的白名单键做会话级界内热调；拒绝非法键/越界。
// 关联：PlanReplanner 读 Effective replan_cooldown；TC-enveloped-evolution-p3-runtime-adaptive
// 扩展：新键须 Registry live + 本表白名单 + 界；默认不落盘 SSOT。
// 红线：禁止 mutate→score 结构搜索；禁止把飞轮 evolution_* 拷进 Runtime；禁止 DTO/can_*。
// 文档：docs/how-to/cards/TC-enveloped-evolution-p3-runtime-adaptive.md
// =============================================================================
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Guishan.Brain.Config
{
    /// <summary>
    /// P3 AdaptiveTunableGate：会话覆盖已批准旋钮。默认不写种子/配置 SSOT。
    /// </summary>
    public static class AdaptiveTunableGate
    {
        public const string KeyReplanCooldown = "replan_cooldown";
        public const string KeyEvaporationMultiplier = "evaporation_multiplier";
        public const string KeyFireSpreadMultiplier = "fire_spread_multiplier";

        private struct Bound
        {
            public float Min;
            public float Max;
            public bool InclusiveMax;
        }

        private static readonly Dictionary<string, Bound> Whitelist = new Dictionary<string, Bound>
        {
            // Design_Config_Registry live · 规划重算频率
            { KeyReplanCooldown, new Bound { Min = 0.5f, Max = 30f, InclusiveMax = true } },
            // Design_Config_Registry live · 地块蒸发倍率（会话覆盖叠在地块 baseline 上）
            { KeyEvaporationMultiplier, new Bound { Min = 0.1f, Max = 5.0f, InclusiveMax = true } },
            // Design_Config_Registry live · 地块火势传播倍率（会话覆盖叠在地块 baseline 上）
            { KeyFireSpreadMultiplier, new Bound { Min = 0.1f, Max = 5.0f, InclusiveMax = true } },
        };

        private static readonly Dictionary<string, float> SessionOverrides = new Dictionary<string, float>();

        public static void ClearSession()
        {
            SessionOverrides.Clear();
            Debug.Log("[AdaptiveTunableGate] session cleared");
        }

        public static bool IsWhitelisted(string key)
        {
            return !string.IsNullOrEmpty(key) && Whitelist.ContainsKey(key);
        }

        /// <summary>
        /// 尝试设置会话覆盖。越界或非法键 → false，不写入。
        /// </summary>
        public static bool TrySetSessionOverride(string key, float value, out string reason)
        {
            if (string.IsNullOrEmpty(key) || !Whitelist.TryGetValue(key, out var bound))
            {
                reason = $"K_NOT_LIVE_OR_UNKNOWN:{key ?? "null"}";
                Debug.LogWarning($"[AdaptiveTunableGate] reject set: {reason}");
                return false;
            }

            bool inBounds = value >= bound.Min &&
                            (bound.InclusiveMax ? value <= bound.Max : value < bound.Max);
            if (!inBounds)
            {
                reason = $"K_OOB:{key}={value} not in [{bound.Min},{bound.Max}" +
                         (bound.InclusiveMax ? "]" : ")");
                Debug.LogWarning($"[AdaptiveTunableGate] reject set: {reason}");
                return false;
            }

            SessionOverrides[key] = value;
            reason = "none";
            Debug.Log($"[AdaptiveTunableGate] session override {key}={value}");
            return true;
        }

        public static bool TryClearKey(string key)
        {
            return SessionOverrides.Remove(key);
        }

        /// <summary>
        /// 有效值 = 会话覆盖（若有）否则 baseline。未知键直接返回 baseline。
        /// </summary>
        public static float GetEffective(string key, float baseline)
        {
            if (!string.IsNullOrEmpty(key) && SessionOverrides.TryGetValue(key, out var over))
            {
                return over;
            }

            return baseline;
        }

        public static bool HasSessionOverride(string key)
        {
            return !string.IsNullOrEmpty(key) && SessionOverrides.ContainsKey(key);
        }

        /// <summary>
        /// P3 Acceptance 自检：非法键 / 越界拒绝；界内写入后 GetEffective 生效；Clear 恢复。
        /// </summary>
        public static bool RunAcceptanceSelfCheck(out string report)
        {
            var sb = new StringBuilder();
            ClearSession();

            if (TrySetSessionOverride("cast_rain_power", 1f, out var r1))
            {
                report = "FAIL: illegal key should reject";
                ClearSession();
                return false;
            }

            sb.AppendLine($"illegal_reject={r1}");

            if (TrySetSessionOverride(KeyReplanCooldown, 0.1f, out var r2))
            {
                report = "FAIL: oob should reject";
                ClearSession();
                return false;
            }

            sb.AppendLine($"oob_reject={r2}");

            if (!TrySetSessionOverride(KeyReplanCooldown, 6f, out var r3) || r3 != "none")
            {
                report = $"FAIL: in-bounds set expected PASS, got {r3}";
                ClearSession();
                return false;
            }

            float effective = GetEffective(KeyReplanCooldown, 3f);
            if (Math.Abs(effective - 6f) > 0.001f)
            {
                report = $"FAIL: expected effective=6 got {effective}";
                ClearSession();
                return false;
            }

            sb.AppendLine($"inbounds_set=PASS effective={effective}");
            ClearSession();
            float restored = GetEffective(KeyReplanCooldown, 3f);
            if (Math.Abs(restored - 3f) > 0.001f)
            {
                report = $"FAIL: clear should restore baseline 3, got {restored}";
                return false;
            }

            sb.AppendLine("clear_restore=PASS");

            // 第二键 evaporation_multiplier
            if (TrySetSessionOverride(KeyEvaporationMultiplier, 0.05f, out var r4))
            {
                report = "FAIL: evaporation oob should reject";
                ClearSession();
                return false;
            }

            sb.AppendLine($"evap_oob_reject={r4}");

            if (!TrySetSessionOverride(KeyEvaporationMultiplier, 2.0f, out var r5) || r5 != "none")
            {
                report = $"FAIL: evaporation in-bounds set expected PASS, got {r5}";
                ClearSession();
                return false;
            }

            float evapEffective = GetEffective(KeyEvaporationMultiplier, 1.0f);
            if (Math.Abs(evapEffective - 2.0f) > 0.001f)
            {
                report = $"FAIL: expected evaporation effective=2 got {evapEffective}";
                ClearSession();
                return false;
            }

            sb.AppendLine($"evap_inbounds_set=PASS effective={evapEffective}");
            ClearSession();

            // 第三键 fire_spread_multiplier
            if (TrySetSessionOverride(KeyFireSpreadMultiplier, 0.05f, out var r6))
            {
                report = "FAIL: fire_spread oob should reject";
                ClearSession();
                return false;
            }

            sb.AppendLine($"fire_oob_reject={r6}");

            if (!TrySetSessionOverride(KeyFireSpreadMultiplier, 2.0f, out var r7) || r7 != "none")
            {
                report = $"FAIL: fire_spread in-bounds set expected PASS, got {r7}";
                ClearSession();
                return false;
            }

            float fireEffective = GetEffective(KeyFireSpreadMultiplier, 1.0f);
            if (Math.Abs(fireEffective - 2.0f) > 0.001f)
            {
                report = $"FAIL: expected fire_spread effective=2 got {fireEffective}";
                ClearSession();
                return false;
            }

            sb.AppendLine($"fire_inbounds_set=PASS effective={fireEffective}");
            ClearSession();
            sb.AppendLine("scaffold_gate=PASS");
            sb.AppendLine("P3_ACCEPTANCE=PASS");
            report = sb.ToString();
            return true;
        }
    }
}
