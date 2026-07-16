using System;
using Guishan.Box;
using Guishan.Shared;

namespace Guishan.Brain
{
    // =============================================================================
    // 模块定位：脑 / 旧 IRule → 分相引擎适配器
    // 职责：包装 IRule，构造伪 Tick GameEvent，在指定 RulePhase 调用 Evaluate/Execute；兼做图↔物理对齐。
    // 关联：GameBootstrap 注册 → PhaseRuleEngine.Tick → PhaseRuleBridge → 目标 IRule。
    // 扩展：迁规则时优先改 IPhaseRule 原生实现；Bridge 仅过渡旧公式。
    // 红线：正式写箱走 ApplyChange。Align* 数值同步经 ApplyNumericSync（CR-034 已关账）；禁再引入直 SetNumericProp。
    // 文档：docs/how-to/probes/code-read-findings.md（CR-034 closed）· se-1-audit-annex.md
    // =============================================================================

    public class PhaseRuleBridge : IPhaseRule
    {
        private readonly IRule targetRule;
        private readonly RulePhase phase;
        private GameTime? lastProcessedTime;

        public string Id => targetRule.Id;
        public RulePhase Phase => phase;
        public int Priority => targetRule.Priority;

        public PhaseRuleBridge(IRule rule, RulePhase phase)
        {
            this.targetRule = rule ?? throw new ArgumentNullException(nameof(rule));
            this.phase = phase;
        }

        /// <summary>
        /// 当分相心跳 Tick 到该阶段时，由 PhaseRuleEngine 主动调用
        /// 它将根据真实时间流逝来决定是否触发时辰/跨天等事件。
        /// </summary>
        public void Tick(WorldGraph graph, WorldPhysicsState physicsState, float deltaTime)
        {
            GameTime currentTime = graph.GetCurrentTime();

            bool shichenChanged = false;
            bool dayChanged = false;

            if (!lastProcessedTime.HasValue)
            {
                // 首次 Tick：触发一次以初始化状态
                shichenChanged = true;
                dayChanged = true;
            }
            else
            {
                shichenChanged = currentTime.Shichen != lastProcessedTime.Value.Shichen || currentTime.Day != lastProcessedTime.Value.Day;
                dayChanged = currentTime.Day != lastProcessedTime.Value.Day;
            }

            // Eng-Clean CR-032：时辰/跨天规则仅在真实变化时 Evaluate；非匹配拍跳过（勿用 update 冒充）
            string trigger = targetRule.TriggerEventType;
            string eventType;
            if (trigger == "*")
            {
                eventType = shichenChanged ? "time_tick_shichen" : "update";
            }
            else if (trigger == "time_tick_shichen")
            {
                if (!shichenChanged)
                {
                    lastProcessedTime = currentTime;
                    return;
                }
                eventType = "time_tick_shichen";
            }
            else if (trigger == "time_tick_day")
            {
                if (!dayChanged)
                {
                    lastProcessedTime = currentTime;
                    return;
                }
                eventType = "time_tick_day";
            }
            else
            {
                eventType = trigger;
            }

            GameEvent mockEvent = new GameEvent(eventType, "system", "world", deltaTime);
            mockEvent.Timestamp = currentTime;

            AlignPhysicsToGraph(graph, physicsState);

            if (targetRule.Evaluate(graph, mockEvent))
            {
                if (MetaBrain.Instance != null)
                {
                    MetaBrain.Instance.BeginRuleContext(targetRule.Id, mockEvent);
                }

                targetRule.Execute(graph, mockEvent);

                if (MetaBrain.Instance != null)
                {
                    MetaBrain.Instance.EndRuleContext();
                }

                AlignGraphToPhysics(graph, physicsState);
            }

            lastProcessedTime = currentTime;
        }

        /// <summary>
        /// 将 WorldPhysicsState 中的最新 Stamina/HP/Wetness 对齐更新到 WorldGraph 中
        /// </summary>
        private void AlignPhysicsToGraph(WorldGraph graph, WorldPhysicsState physics)
        {
            int count = physics.Count;
            for (int i = 0; i < count; i++)
            {
                ref var state = ref physics.GetStateByIndex(i);
                var npcNode = graph.GetNode(state.NpcId);
                if (npcNode != null)
                {
                    ApplyNumericSync(graph, state.NpcId, "stamina", state.Stamina);
                    ApplyNumericSync(graph, state.NpcId, "hp", state.HP);
                    ApplyNumericSync(graph, state.NpcId, "wetness", state.Wetness);
                    ApplyNumericSync(graph, state.NpcId, "temperature", state.TileTemperature);
                }
            }
        }

        private static void ApplyNumericSync(WorldGraph graph, string nodeId, string key, float value)
        {
            graph.ApplyChange(new WorldChange
            {
                Type = ChangeType.ModifyNumericProp,
                NodeId = nodeId,
                Key = key,
                FloatValue = value
            });
        }

        /// <summary>
        /// 反向对齐：将旧物理规则在图里改完的最新 hp/stamina 拉回 WorldPhysicsState
        /// </summary>
        private void AlignGraphToPhysics(WorldGraph graph, WorldPhysicsState physics)
        {
            int count = physics.Count;
            for (int i = 0; i < count; i++)
            {
                ref var state = ref physics.GetStateByIndex(i);
                var npcNode = graph.GetNode(state.NpcId);
                if (npcNode != null)
                {
                    state.Stamina = npcNode.GetNumericProp("stamina", state.Stamina);
                    state.HP = npcNode.GetNumericProp("hp", state.HP);
                    state.Wetness = npcNode.GetNumericProp("wetness", state.Wetness);
                    state.TileTemperature = npcNode.GetNumericProp("temperature", state.TileTemperature);
                }
            }
        }
    }
}
