using System;
using System.Collections.Generic;

namespace Guishan.Brain.Config
{
    // ===================================================================
    // 《归山：清河村》大一统世界物理常数配置表
    // 本文件定义了整个大世界的物理公式参数与天道时序调度节奏
    // ===================================================================

    [Serializable]
    public class WorldPhysicsConfig
    {
        // ---------------------------------------------------------------
        // ▶ 天道时序调度 (Time Scheduler - 机)
        // ---------------------------------------------------------------

        /// <summary>现实 N 秒 = 游戏 1 刻钟（时辰节拍器基准）</summary>
        public float real_seconds_per_ke = 5.0f;

        /// <summary>五相调度 Tick 间隔（秒）——Phase 0: 气候天气输入</summary>
        public float tick_rate_weather = 2.0f;

        /// <summary>五相调度 Tick 间隔（秒）——Phase 1: 地脉环境传导（温度、水汽）</summary>
        public float tick_rate_environment = 1.0f;

        /// <summary>五相调度 Tick 间隔（秒）——Phase 2: NPC 生理代谢结算（受冻、失血）</summary>
        public float tick_rate_npc_physiology = 1.0f;

        /// <summary>五相调度 Tick 间隔（秒）——Phase 3: NPC 脑层感知/决策/规划（最消耗 CPU）</summary>
        public float tick_rate_npc_mind = 0.2f;

        /// <summary>五相调度 Tick 间隔（秒）——Phase 4: 运动执行/状态同步投影（每帧）</summary>
        public float tick_rate_execution = 0.016f;

        // ---------------------------------------------------------------
        // ▶ 温度物理 (Temperature Physics)
        // ---------------------------------------------------------------

        /// <summary>室内庇护所保温加成（°C）</summary>
        public float indoor_shelter_temperature_bonus = 12.0f;

        /// <summary>热辐射随距离的衰减系数 α（e^(-α*d) 指数衰减）</summary>
        public float heat_radiation_decay_rate = 0.15f;

        /// <summary>潮湿风寒因子（Wetness × factor = 体感温度降低量）</summary>
        public float wet_wind_chill_factor = 0.15f;

        /// <summary>冻伤 HP 扣减速率（体感温度低于 0°C 时，每度每秒扣血量）</summary>
        public float frostbite_hp_decay_multiplier = 0.08f;

        // ---------------------------------------------------------------
        // ▶ 金生水：冷凝水汽 (Condensation)
        // ---------------------------------------------------------------

        /// <summary>金属冷凝产水汽的速率常数（金属量 × 温差 × 时间 × 此常数 = 湿度增量）</summary>
        public float metal_condensation_rate = 0.05f;

        /// <summary>冷凝触发的温度上限（超过此温度则不再冷凝）</summary>
        public float condensation_temperature_cap = 10.0f;

        // ---------------------------------------------------------------
        // ▶ 天雷：引雷与避雷针 (Lightning)
        // ---------------------------------------------------------------

        /// <summary>避雷针对地块内普通实体的引雷吸收保护系数（0.98 = 减少 98% 引雷概率）</summary>
        public float lightning_rod_absorption_factor = 0.98f;

        /// <summary>雷暴天气基础引雷概率（每 Tick 地块级触发检测概率）</summary>
        public float base_lightning_strike_probability = 0.1f;

        // ---------------------------------------------------------------
        // ▶ 信号扩散：声音与毒瘴 (Signal Dispersion)
        // ---------------------------------------------------------------

        /// <summary>声音信号每扩散一格的基础衰减率（BFS 每步减少强度）</summary>
        public float sound_distance_decay_rate = 0.2f;

        /// <summary>气体/毒瘴信号每扩散一格的基础衰减率</summary>
        public float gas_distance_decay_rate = 0.05f;

        /// <summary>顺/逆风对声音强度的修正权重</summary>
        public float sound_wind_bias_weight = 0.12f;

        /// <summary>顺/逆风对气体漂移距离的修正权重</summary>
        public float gas_wind_drift_weight = 0.25f;

        /// <summary>木屋墙壁的声音隔断率（0.8 = 隔绝 80% 声音强度）</summary>
        public float wall_acoustic_muffle_rate = 0.80f;

        // ---------------------------------------------------------------
        // ▶ 采矿与熔炼 (Mining & Smelting)
        // ---------------------------------------------------------------

        // TODO: 待设计后补充

        // ---------------------------------------------------------------
        // ▶ 腐败与尸体 (Corpse Decay)
        // ---------------------------------------------------------------

        // TODO: 待设计后补充

        // ---------------------------------------------------------------
        // ▶ 叙事导演系统 (Narrative Governor)
        // ---------------------------------------------------------------

        /// <summary>最大同时激活的引导节拍数量</summary>
        public int max_active_guided_beats = 5;

        /// <summary>同位素快照滑窗缓冲上限（超出则滚动淘汰最早的帧）</summary>
        public int snapshot_rolling_buffer_limit = 120;
    }
}
