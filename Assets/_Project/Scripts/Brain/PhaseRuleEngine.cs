using System;
using System.Collections.Generic;
using UnityEngine;
using Guishan.Box;
using Guishan.Shared;
using Guishan.Brain.Config;
using Guishan.Brain.Heartbeat;

namespace Guishan.Brain
{
    // =============================================================================
    // 模块定位：脑 / 规则① 天道分相拓扑引擎
    // 职责：按五相（天气→地脉→生理→心智→动作）在心跳上 Tick IPhaseRule；Standard vs Realtime 分订。
    // 关联：GameBootstrap.RegisterPhaseRule → PhaseRuleEngine → PhaseRuleBridge → IRule / 写箱。
    // 扩展：新客观规则封装为 IPhaseRule（或经 Bridge）并指定 RulePhase；勿在 Update 自驱动。
    // 红线：本引擎不替代 ActionScheduler 玩家正门；心智相产出须有正式消费者，勿假 Tick。
    // 文档：ARCHITECTURE_MAP.md · docs/how-to/plans/module-header-backlog.md
    // =============================================================================

    public enum RulePhase
    {
        /// <summary>第0相：气候天气大环境输入</summary>
        InputAndWeather = 0,

        /// <summary>第1相：地脉客观传导（温度冷凝、水汽扩散）</summary>
        EnvironmentSpread = 1,

        /// <summary>第2相：NPC 生理代谢结算（受冻、雨淋、Stamina）</summary>
        NPCObjectiveState = 2,

        /// <summary>第3相：NPC 脑层决策与规划（感知/动机/GOAP）</summary>
        NPCMentalDecision = 3,

        /// <summary>第4相：动作执行、ORCA避碰、状态同步写库</summary>
        ActionExecution = 4
    }

    public interface IPhaseRule
    {
        string Id { get; }
        RulePhase Phase { get; }
        int Priority { get; }
        void Tick(WorldGraph graph, WorldPhysicsState physicsState, float deltaTime);
    }

    public class PhaseRuleEngine : MonoBehaviour, IHeartbeatReceiver
    {
        private static PhaseRuleEngine instance;
        public static PhaseRuleEngine Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = FindFirstObjectByType<PhaseRuleEngine>();
                    if (instance == null)
                    {
                        var go = new GameObject("PhaseRuleEngine");
                        instance = go.AddComponent<PhaseRuleEngine>();
                        DontDestroyOnLoad(go);
                    }
                }
                return instance;
            }
        }

        private WorldGraph worldGraph;
        private WorldPhysicsState physicsState;
        private WorldPhysicsConfig config;

        private readonly List<IPhaseRule>[] phaseBuckets = new List<IPhaseRule>[5]
        {
            new List<IPhaseRule>(), // Phase 0
            new List<IPhaseRule>(), // Phase 1
            new List<IPhaseRule>(), // Phase 2
            new List<IPhaseRule>(), // Phase 3
            new List<IPhaseRule>()  // Phase 4
        };

        private bool isReady = false;
        public bool IsReady => isReady && worldGraph != null && physicsState != null;

        private PhaseRuleExecutionReceiver executionReceiver;

        private void Awake()
        {
            if (instance == null) { instance = this; DontDestroyOnLoad(gameObject); }
            else if (instance != this) { Destroy(gameObject); return; }
        }

        public void Initialize(WorldGraph graph, WorldPhysicsState physics, WorldPhysicsConfig cfg)
        {
            worldGraph = graph;
            physicsState = physics;
            config = cfg ?? new WorldPhysicsConfig();

            isReady = true;

            // 注册自身至 Standard 心跳 (L2) 级
            TimeManager.Instance.RegisterHeartbeat(this);

            // 注册 Execution 接收者至 Realtime 心跳 (L0) 级，保证高频平滑动作同步
            if (executionReceiver == null)
            {
                executionReceiver = new PhaseRuleExecutionReceiver(this);
            }
            TimeManager.Instance.RegisterHeartbeat(executionReceiver);

            Debug.Log("[PhaseRuleEngine] ✅ 时序心跳已接管分相拓扑规则引擎驱动。");
        }

        private void OnDestroy()
        {
            if (TimeManager.Instance != null)
            {
                TimeManager.Instance.UnregisterHeartbeat(this);
                if (executionReceiver != null)
                {
                    TimeManager.Instance.UnregisterHeartbeat(executionReceiver);
                }
            }
        }

        #region == IHeartbeatReceiver 接口实现 ==

        public TickLevel GetDesiredLevel() => TickLevel.Standard;

        public void OnPulse(TickLevel currentLevel, long gameTimeSeconds)
        {
            // Standard 节拍触发时，以 5.0 秒步长推进 Phase 0 - 3
            TickObjectiveAndMentalPhases(5.0f);
        }

        #endregion

        public void RegisterPhaseRule(IPhaseRule rule)
        {
            int phaseIdx = (int)rule.Phase;
            if (!phaseBuckets[phaseIdx].Contains(rule))
            {
                phaseBuckets[phaseIdx].Add(rule);
                phaseBuckets[phaseIdx].Sort((a, b) => b.Priority.CompareTo(a.Priority));
                Debug.Log($"[PhaseRuleEngine] 注册天道规则: {rule.Id} → Phase {rule.Phase} (Priority:{rule.Priority})");
            }
        }

        public void UnregisterPhaseRule(string ruleId)
        {
            for (int i = 0; i < 5; i++)
                phaseBuckets[i].RemoveAll(r => r.Id == ruleId);
        }

        public void ClearAll()
        {
            for (int i = 0; i < 5; i++) phaseBuckets[i].Clear();
        }

        /// <summary>
        /// 仅被 Standard 节拍调用，推进大自然与生理决策
        /// </summary>
        public void TickObjectiveAndMentalPhases(float deltaTime)
        {
            for (int phaseIdx = 0; phaseIdx <= 3; phaseIdx++)
            {
                TickPhase(phaseIdx, deltaTime);
            }
        }

        /// <summary>
        /// 仅被 Realtime 节拍调用，推进运动表现与数据同步
        /// </summary>
        public void TickExecutionPhase(float deltaTime)
        {
            TickPhase(4, deltaTime);
        }

        private void TickPhase(int phaseIdx, float deltaTime)
        {
            var bucket = phaseBuckets[phaseIdx];
            for (int i = 0; i < bucket.Count; i++)
            {
                try
                {
                    bucket[i].Tick(worldGraph, physicsState, deltaTime);
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[PhaseRuleEngine] Phase {phaseIdx} 规则 {bucket[i].Id} 执行异常: {ex.Message}\n{ex.StackTrace}");
                }
            }
        }
    }

    /// <summary>
    /// 辅助 Execution 心跳接收器，注册在 Realtime (L0) 层级，用于保证动作平滑插值与状态同步写库
    /// </summary>
    public class PhaseRuleExecutionReceiver : IHeartbeatReceiver
    {
        private readonly PhaseRuleEngine engine;
        public bool IsReady => engine != null && engine.IsReady;

        public PhaseRuleExecutionReceiver(PhaseRuleEngine engine)
        {
            this.engine = engine;
        }

        public TickLevel GetDesiredLevel() => TickLevel.Realtime;

        public void OnPulse(TickLevel currentLevel, long gameTimeSeconds)
        {
            if (engine != null && engine.IsReady)
            {
                engine.TickExecutionPhase(0.1f);
            }
        }
    }
}
