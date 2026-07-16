using System;
using System.Collections.Generic;

namespace Guishan.Brain.Config
{
    // ===================================================================
    // 《归山：清河村》大一统 NPC 心智配置模板
    // 本文件是一个纯数据配置容器，所有字段均可被 JSON 序列化
    // 策划只需填写本模板，即可完整定义一个 NPC 的性格、能力与物理属性
    // ===================================================================

    [Serializable]
    public class NPCTemplate
    {
        // ---------------------------------------------------------------
        // ▶ 基础身份 (Identity)
        // ---------------------------------------------------------------

        /// <summary>NPC 唯一类型标识符，作为索引键</summary>
        public string npc_type;

        /// <summary>NPC 显示名称（调试与策划面板用）</summary>
        public string display_name;

        /// <summary>NPC 在图数据库中的初始位置节点 ID</summary>
        public string spawn_location_id;

        // ---------------------------------------------------------------
        // ▶ 第 1 层：执行与运动 (Execution & Movement)
        // ---------------------------------------------------------------

        /// <summary>基础移动速度（米/秒）</summary>
        public float base_movement_speed = 4.5f;

        /// <summary>大路偏好权重（0=走直线, 1=尽量走大路绕远）</summary>
        public float road_preference_weight = 0.3f;

        /// <summary>ORCA 物理避碰优先级（高值会让低值的 NPC 主动避让）</summary>
        public int collision_avoidance_priority = 2;

        /// <summary>连续寻路失败多少次后，强制 Teleport 瞬移纠正位置（防死锁）</summary>
        public int teleport_fail_threshold = 5;

        // ---------------------------------------------------------------
        // ▶ 第 2 层：感知 (Perception)
        // ---------------------------------------------------------------

        /// <summary>视觉/听觉感知半径（米）</summary>
        public float perception_radius = 15.0f;

        /// <summary>听觉灵敏度修正（1.0 = 正常, 2.0 = 极敏锐，在雨/风中仍能感知）</summary>
        public float hearing_sensitivity = 1.0f;

        /// <summary>危险情境触发恐惧逃跑的感知证据强度阈值（0.0 ~ 1.0）</summary>
        public float flee_threshold = 0.7f;

        // ---------------------------------------------------------------
        // ▶ 第 3 层：记忆 (Memory)
        // ---------------------------------------------------------------

        /// <summary>记忆遗忘速率（λ 值，记忆强度 M = M₀ × e^(-λt)，越大遗忘越快）</summary>
        public float memory_forgetting_rate = 0.05f;

        /// <summary>轮回重置后记忆残留比例（0.0=全忘, 1.0=全保留）</summary>
        public float residue_retention_ratio = 0.3f;

        /// <summary>单次决策时最多检索多少条历史记忆</summary>
        public int memory_retrieval_limit = 5;

        // ---------------------------------------------------------------
        // ▶ 第 4 层：决策 (Decision Layer)
        // ---------------------------------------------------------------

        /// <summary>情境概率演进的指数平滑 Lerp 系数（越大响应越快，越容易被情绪带跑）</summary>
        public float situation_update_rate = 2.0f;

        /// <summary>意志锁定最低持续时间（秒）——防止目标频繁震荡抖动</summary>
        public float will_lock_duration = 4.0f;

        /// <summary>打破意志锁定所需的权重优势门槛（如 0.2 代表新动机需比旧动机强 20% 才能抢占）</summary>
        public float will_lock_preempt_threshold = 0.2f;

        /// <summary>连续行动失败多少次后，开始逐级降级回退到上一层动机</summary>
        public int motive_fail_streak_limit = 2;

        /// <summary>四维紧迫度性格偏置权重（生理, 情绪, 执念, 资源）</summary>
        public float[] urgency_personality_bias = { 1.0f, 1.0f, 1.0f, 1.0f };

        /// <summary>情境初始概率分布（威胁, 社交, 环境, 异常, 中立）</summary>
        public float[] initial_situation_probabilities = { 0.0f, 0.0f, 0.0f, 0.0f, 1.0f };

        /// <summary>抗压强度（0=易崩溃, 1=极强硬），影响对"万物皆敌"崩溃的抗拒力</summary>
        public float willpower_stat = 0.5f;

        // ---------------------------------------------------------------
        // ▶ 第 5 层：规划 GOAP (Planning)
        // ---------------------------------------------------------------

        /// <summary>触发重新规划（Replan）的最短冷却时间（秒）</summary>
        public float replan_cooldown = 3.0f;

        /// <summary>GOAP 反向 A* 最大搜索深度（超出则判定无解）</summary>
        public int search_depth_limit = 10;

        /// <summary>GOAP 每个节点最大展开动作数量（广度剪枝，防组合爆炸）</summary>
        public int search_breadth_limit = 5;

        /// <summary>单个计划允许的最大动作步骤数</summary>
        public int max_plan_length = 8;

        /// <summary>NPC 可用动作类别白名单（"movement", "production", "social", "combat"...）</summary>
        public List<string> available_action_categories = new List<string> { "movement", "production" };

        /// <summary>各动作的个人成本修正乘数（如 {"mine_iron": 0.7} 代表采矿成本打 7 折）</summary>
        public Dictionary<string, float> action_cost_modifiers = new Dictionary<string, float>();

        /// <summary>偏好动作列表（规划时会隐性降低其启发估价 H，引导生成此类方案）</summary>
        public List<string> preferred_actions = new List<string>();

        /// <summary>回避动作列表（规划时会隐性提高其估价 H）</summary>
        public List<string> avoided_actions = new List<string>();

        // ---------------------------------------------------------------
        // ▶ 第 6 层：心脑反馈与认知扭曲 (Feedback Layer)
        // ---------------------------------------------------------------

        /// <summary>是否拥有心魔资质（无资质则无法触发认知扭曲，受苦但"清醒"）</summary>
        public bool has_demon_qualification = false;

        /// <summary>张力蓄力池的扭曲触发阈值（满池泄洪时触发心魔扭曲）</summary>
        public float base_tension_threshold = 5.0f;

        /// <summary>张力蓄力池每秒自然衰退间隔（秒）</summary>
        public float tension_decay_interval = 10.0f;

        /// <summary>张力池每次衰退减少的能量值</summary>
        public float tension_decay_step = 0.1f;

        /// <summary>成功反馈信心上升系数</summary>
        public float confidence_gain_multiplier = 0.3f;

        /// <summary>失败反馈信心下降系数</summary>
        public float confidence_loss_multiplier = 0.4f;

        /// <summary>各动作维度信心变动的独立性格乘数（Combat, Gather, Social, Move, Craft）</summary>
        public float[] confidence_dimension_factors = { 1.0f, 1.0f, 1.0f, 1.0f, 1.0f };

        /// <summary>后悔延迟触发的时间下限（秒）</summary>
        public float regret_cooldown_min = 5.0f;

        /// <summary>后悔延迟触发的时间上限（秒）</summary>
        public float regret_cooldown_max = 15.0f;

        /// <summary>后悔触发时信心回调的比例（0.2 = 回调 20%）</summary>
        public float regret_recovery_ratio = 0.2f;

        /// <summary>初始世界信任度</summary>
        public float world_trust_base = 0.8f;

        /// <summary>触发畏缩（Cowering）的信心低线（低于此值进入维度畏缩）</summary>
        public float cowering_threshold = 0.2f;

        /// <summary>触发"万物皆敌"精神崩溃的世界信任度下限</summary>
        public float world_trust_collapse_threshold = 0.15f;

        /// <summary>恢复"万物皆敌"状态的世界信任度上线</summary>
        public float world_trust_recover_threshold = 0.3f;

        // ---------------------------------------------------------------
        // ▶ 第 7 层：叙事节拍 (Narrative)
        // ---------------------------------------------------------------

        /// <summary>导演引导敏感度（1.0=正常, 2.0=极易被氛围引导, 0.0=完全免疫引导）</summary>
        public float beat_susceptibility = 1.0f;

        /// <summary>是否免疫强制叙事指令（true = 999 优先级强制动机对该 NPC 无效）</summary>
        public bool ignore_forced_beats = false;
    }
}
