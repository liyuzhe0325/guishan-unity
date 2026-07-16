using System;
using System.Collections.Generic;
using UnityEngine;
using Guishan.Box;
using Guishan.Shared;

namespace Guishan.Brain
{
    // =============================================================================
    // 模块定位：脑 / legacy 图定位壳（非② tick 正身）
    // 职责：绑定 WorldGraph 供遗留 IsReady/读图；可选 EventHub 分发仅当 RegisterRule 非空。
    // 关联：GameBootstrap.Initialize → 绑图；② 物理正身 = PhaseRuleEngine + PhaseRuleBridge。
    // 扩展：新被动物理只挂 PhaseRuleEngine；生产路径禁止 RegisterRule（BL-010 / 试卷除外）。
    // 红线：勿再当客观物理正门；取图走 WorldGraphLocator（CR-045 / EL-011）。
    // LOCK: EL-010 · 生产禁 RegisterRule → 旧壳 · 开锁级 never（退役走 contract/DEC）
    // LOCK: EL-013 · 空表不订 EventHub · 账本 engineering-locks-ledger.md#el-010 / #el-013
    // 文档：docs/how-to/plans/se-1-audit-annex.md · docs/how-to/workflow/engineering-locks-ledger.md
    // =============================================================================

    public class RuleEngine : MonoBehaviour
    {
        private static RuleEngine instance;
        public static RuleEngine Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = FindFirstObjectByType<RuleEngine>();
                    if (instance == null)
                    {
                        GameObject go = new GameObject("RuleEngine");
                        instance = go.AddComponent<RuleEngine>();
                        DontDestroyOnLoad(go);
                    }
                }
                return instance;
            }
        }

        // 注册在引擎中的所有因果规则列表（按优先级降序排序）
        private List<IRule> registeredRules = new List<IRule>();
        private bool eventHubSubscribed;

        // 对只读与写入图数据库的内部引用（委托 WorldGraphLocator；字段仅作兜底）
        private WorldGraph worldGraph;
        public WorldGraph WorldGraph => WorldGraphLocator.Active ?? worldGraph;

        /// <summary>默认 Bootstrap 路径应为 0；仅 BoxVerification / Tests 注册非空。</summary>
        public int RegisteredRuleCount => registeredRules.Count;

        public int CurrentWeather
        {
            get
            {
                GraphNode worldState = WorldGraph != null ? WorldGraph.GetNode("world_state") : null;
                string weather = worldState != null ? worldState.GetStringProp("weather", "clear") : "clear";
                switch (weather)
                {
                    case "rain":
                    case "rainy":
                        return 1;
                    case "snow":
                    case "blizzard":
                    case "storm":
                        return 2;
                    default:
                        return 0;
                }
            }
        }

        private void Awake()
        {
            if (instance == null)
            {
                instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else if (instance != this)
            {
                Destroy(gameObject);
            }
        }

        /// <summary>
        /// 绑图定位。默认不订 EventHub（空规则表无消费者）；试卷 RegisterRule 后才挂监听。
        /// ② tick 正身请用 PhaseRuleEngine。
        /// </summary>
        public void Initialize(WorldGraph graph)
        {
            this.worldGraph = graph;
            WorldGraphLocator.Bind(graph);
            RefreshEventHubSubscription();

            Debug.Log(
                $"[RuleEngine] Graph locator ready (legacy shell; not ② tick). " +
                $"registeredRules={registeredRules.Count}; eventHubSubscribed={eventHubSubscribed}.");
        }

        private void OnDestroy()
        {
            UnsubscribeEventHub();
        }

        // 注册新因果规则（生产 Bootstrap 禁止调用；仅试卷/Tests — BL-010）
        public void RegisterRule(IRule rule)
        {
            if (rule != null && !registeredRules.Contains(rule))
            {
                registeredRules.Add(rule);

                // 每次注册新规则，重新按 Priority 进行降序排列（确保高优先级最先被执行评估）
                registeredRules.Sort((a, b) => b.Priority.CompareTo(a.Priority));

                RefreshEventHubSubscription();
                Debug.Log($"[RuleEngine] 成功注册规则: {rule.Id} (监听类型: {rule.TriggerEventType}, 优先级: {rule.Priority})");
            }
        }

        // 卸载注销规则
        public void UnregisterRule(string ruleId)
        {
            registeredRules.RemoveAll(r => r.Id == ruleId);
            RefreshEventHubSubscription();
        }

        // 卸载所有规则
        public void ClearAllRules()
        {
            registeredRules.Clear();
            RefreshEventHubSubscription();
        }

        private void RefreshEventHubSubscription()
        {
            if (registeredRules.Count > 0)
            {
                SubscribeEventHub();
            }
            else
            {
                UnsubscribeEventHub();
            }
        }

        private void SubscribeEventHub()
        {
            if (EventHub.Instance == null) return;
            if (eventHubSubscribed)
            {
                EventHub.Instance.Unsubscribe("*", OnGlobalEventReceived);
            }
            EventHub.Instance.Subscribe("*", OnGlobalEventReceived);
            eventHubSubscribed = true;
        }

        private void UnsubscribeEventHub()
        {
            if (EventHub.Instance != null && eventHubSubscribed)
            {
                EventHub.Instance.Unsubscribe("*", OnGlobalEventReceived);
            }
            eventHubSubscribed = false;
        }

        // 全局事件接收与因果连锁结算入口（仅注册表非空时挂接）
        private void OnGlobalEventReceived(GameEvent evt)
        {
            if (worldGraph == null || evt == null) return;

            // 1. 筛选出与当前事件类型匹配的所有规则（包含通用监听 "*" 的规则）
            List<IRule> matchingRules = new List<IRule>();
            for (int i = 0; i < registeredRules.Count; i++)
            {
                var rule = registeredRules[i];
                if (rule.TriggerEventType == evt.EventType || rule.TriggerEventType == "*")
                {
                    matchingRules.Add(rule);
                }
            }

            // 2. 依次进行 Evaluate 评估判定与 Execute 执行
            for (int i = 0; i < matchingRules.Count; i++)
            {
                var rule = matchingRules[i];

                // 2.1. 强类型只读安全判定，绝不产生副作用
                if (rule.Evaluate(worldGraph, evt))
                {
                    Debug.Log($"[RuleEngine] 规则匹配成功: {rule.Id} (事件: {evt.EventType})，开始执行因果修改...");

                    // 进入元脑活跃规则追踪上下文
                    if (MetaBrain.Instance != null)
                    {
                        MetaBrain.Instance.BeginRuleContext(rule.Id, evt);
                    }

                    // 2.2. 执行因果动作改写图状态，并获取流控制指令
                    RuleFlowControl flow = rule.Execute(worldGraph, evt);

                    // 退出元脑活跃规则追踪上下文
                    if (MetaBrain.Instance != null)
                    {
                        MetaBrain.Instance.EndRuleContext();
                    }

                    // 2.3. 事件流拦截检查，如果为 Intercept 则直接吞掉事件，阻止后续评估
                    if (flow == RuleFlowControl.Intercept)
                    {
                        Debug.Log($"[RuleEngine] 规则 {rule.Id} 拦截了事件流，后续规则分发已中断。");
                        break;
                    }
                }
            }
        }
    }
}
