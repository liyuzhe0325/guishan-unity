using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using UnityEngine;

namespace Guishan.Brain.HybridEngine
{
    [Serializable]
    public class ACECondition
    {
        public string left_path;      // 点分式路径，例如 target.hp, actor.custom.stamina
        public string op;             // 比较算子: >, <, ==, >=, <=, contains, not_contains
        public string right_value;    // 右值 (若为数值则解析为 float，若为 tags 检测则为 string 标签)
    }

    [Serializable]
    public class ACECost
    {
        public string left_path;      // 消耗的目标属性，例如 actor.custom.stamina
        public string op;             // subtract 或 set
        public float val;             // 消耗值
    }

    [Serializable]
    public class ACEEffect
    {
        public string type;           // modify_property, spawn_item, dispatch_event
        public string path;           // 针对 modify_property
        public string op;             // set, add, subtract, multiply
        public string value_formula;  // 右值或公式 (可为具体数字，或点分式路径如 actor.custom.attack_power)

        public string template_id;    // 针对 spawn_item
        public int count = 1;
        public string position_reference; // target 或 actor

        public string event_name;     // 针对 dispatch_event
        public string param_reference;
    }

    [Serializable]
    public class ACEAction
    {
        public string action_id;
        public string name;
        public List<ACECondition> preconditions = new List<ACECondition>();
        public List<ACECost> costs = new List<ACECost>();
        public List<ACEEffect> effects = new List<ACEEffect>();
    }

    // =============================================================================
    // 模块定位：脑 / Hybrid 统一物理交互引擎（旁路能力 · 非 M4 点击正门）
    // 职责：注册/执行 ACEAction（条件·消耗·效果）；发 OnActionEventDispatched 供监听。
    // 关联：Bootstrap.InitializeHybridEngine → ACEngine；与 PlayerCommandRouter 链并行，默认不抢点击。
    // 扩展：新 Hybrid 动作加 ACE 配置；模板出生走 ItemTemplateRegistry；勿把 ACE 当 Golden 9 正门。
    // 红线：EnableLegacyAceClickBypass 已移除（L5）；点击写箱正门仍 Router→Scheduler；禁止 View 直调 ACE 写图。
    // 文档：brain-rule-entry-directory §1 ④ Hybrid 备忘 · Runtime_Wiring_Map W7
    // =============================================================================
    public static class ACEngine
    {
        private static readonly ConcurrentDictionary<string, ACEAction> _actions = new ConcurrentDictionary<string, ACEAction>(StringComparer.OrdinalIgnoreCase);

        // 事件中继站，供外部系统监听 ACE 发出的信号
        public static event Action<string, HybridEntity, HybridEntity> OnActionEventDispatched;

        public static void Initialize()
        {
            LoadDefaultActions();
        }

        private static void LoadDefaultActions()
        {
            _actions.Clear();

            // 1. 注册采矿矿采动作 mine_iron_ore
            var mineAction = new ACEAction
            {
                action_id = "mine_iron_ore",
                name = "采掘铁矿",
                preconditions = new List<ACECondition>
                {
                    new ACECondition { left_path = "actor.tags", op = "contains", right_value = "tag_has_pickaxe" },
                    new ACECondition { left_path = "target.hp", op = ">", right_value = "0" }
                },
                costs = new List<ACECost>
                {
                    new ACECost { left_path = "actor.custom.stamina", op = "subtract", val = 10f }
                },
                effects = new List<ACEEffect>
                {
                    new ACEEffect { type = "modify_property", path = "target.hp", op = "subtract", value_formula = "20" },
                    new ACEEffect { type = "spawn_item", template_id = "iron_ore", count = 1, position_reference = "target" }
                }
            };
            _actions[mineAction.action_id] = mineAction;
        }

        public static void Register(ACEAction action)
        {
            if (action == null || string.IsNullOrEmpty(action.action_id)) return;
            _actions[action.action_id] = action;
        }

        public static ACEAction Get(string actionId)
        {
            if (string.IsNullOrEmpty(actionId)) return null;
            _actions.TryGetValue(actionId, out var action);
            return action;
        }

        /// <summary>
        /// 遍历所有已注册的 ACE 动作，寻找第一个对该 Actor 与 Target 满足前置条件的合法动作
        /// </summary>
        public static string FindBestAction(HybridEntity actor, HybridEntity target)
        {
            foreach (var kvp in _actions)
            {
                var action = kvp.Value;
                if (EvaluateConditions(action.preconditions, actor, target))
                {
                    return action.action_id;
                }
            }
            return null;
        }

        // ==========================================
        // [核心流] 标准执行 (Precondition -> Cost -> Effect)
        // ==========================================
        public static bool Execute(string actionId, HybridEntity actor, HybridEntity target)
        {
            var action = Get(actionId);
            if (action == null) return false;

            // 1. 校验前置条件
            if (!EvaluateConditions(action.preconditions, actor, target))
            {
                return false;
            }

            // 2. 校验并执行扣减 Costs
            if (!ApplyCosts(action.costs, actor, target))
            {
                return false;
            }

            // 3. 执行应用 Effects
            ApplyEffects(action.effects, actor, target);
            return true;
        }

        // ==========================================
        // [核心流] 特权强制执行 (因果导演/剧情拦截专用)
        // ==========================================
        public static void ForceExecute(string actionId, HybridEntity actor, HybridEntity target, bool bypassPreconditions = true)
        {
            var action = Get(actionId);
            if (action == null) return;

            if (!bypassPreconditions && !EvaluateConditions(action.preconditions, actor, target))
            {
                return;
            }

            // 特权执行不扣除 costs
            ApplyEffects(action.effects, actor, target);
        }

        // ==========================================
        // 条件评估器 (ConditionEvaluator)
        // ==========================================
        public static bool EvaluateConditions(List<ACECondition> conditions, HybridEntity actor, HybridEntity target)
        {
            if (conditions == null) return true;

            foreach (var cond in conditions)
            {
                // 检测是否为 tags 包含型判定
                if (cond.op.Equals("contains", StringComparison.OrdinalIgnoreCase) ||
                    cond.op.Equals("not_contains", StringComparison.OrdinalIgnoreCase))
                {
                    if (!PathResolver.ResolveBoolean(cond.left_path, target, actor, cond.op, cond.right_value))
                    {
                        return false;
                    }
                    continue;
                }

                // 数值大小判定
                float left = PathResolver.ResolveNumeric(cond.left_path, target, actor);
                float right = float.TryParse(cond.right_value, out float rVal) ? rVal : PathResolver.ResolveNumeric(cond.right_value, target, actor);

                switch (cond.op)
                {
                    case ">": if (left <= right) return false; break;
                    case "<": if (left >= right) return false; break;
                    case "==": if (Mathf.Abs(left - right) > 0.0001f) return false; break;
                    case ">=": if (left < right) return false; break;
                    case "<=": if (left > right) return false; break;
                    default: return false;
                }
            }

            return true;
        }

        // ==========================================
        // 消耗扣减器 (CostExecutor)
        // ==========================================
        private static bool ApplyCosts(List<ACECost> costs, HybridEntity actor, HybridEntity target)
        {
            if (costs == null) return true;

            // 1. 预读并预估是否足够 (避免中途扣减不足导致事务部分失败)
            foreach (var cost in costs)
            {
                float currentVal = PathResolver.ResolveNumeric(cost.left_path, target, actor);
                if (cost.op.Equals("subtract", StringComparison.OrdinalIgnoreCase))
                {
                    if (currentVal < cost.val) return false; // 资源不足，拒绝动作
                }
            }

            // 2. 扣减
            foreach (var cost in costs)
            {
                PathResolver.WriteNumeric(cost.left_path, target, actor, cost.op, cost.val);
            }

            return true;
        }

        // ==========================================
        // 效果应用器 (EffectApplier)
        // ==========================================
        public static void ApplyEffects(List<ACEEffect> effects, HybridEntity actor, HybridEntity target)
        {
            if (effects == null) return;

            foreach (var effect in effects)
            {
                if (effect.type.Equals("modify_property", StringComparison.OrdinalIgnoreCase))
                {
                    // 评估公式右值
                    float val = float.TryParse(effect.value_formula, out float parsed) ? parsed : PathResolver.ResolveNumeric(effect.value_formula, target, actor);
                    PathResolver.WriteNumeric(effect.path, target, actor, effect.op, val);
                }
                else if (effect.type.Equals("spawn_item", StringComparison.OrdinalIgnoreCase))
                {
                    var refEntity = effect.position_reference.Equals("actor", StringComparison.OrdinalIgnoreCase) ? actor : target;
                    Vector3 pos = refEntity != null ? refEntity.GetPosition() : Vector3.zero;

                    for (int i = 0; i < effect.count; i++)
                    {
                        var spawned = ItemTemplateRegistry.CreateEntity(effect.template_id);
                        if (spawned != null)
                        {
                            spawned.SetPosition(pos);
                            // 默认进入外部地块缓冲，由 Spawner 接管注册到主图上
                            OnActionEventDispatched?.Invoke("spawn_item", spawned, refEntity);
                        }
                    }
                }
                else if (effect.type.Equals("dispatch_event", StringComparison.OrdinalIgnoreCase))
                {
                    OnActionEventDispatched?.Invoke(effect.event_name, actor, target);
                }
            }
        }
    }
}
