using System.Collections.Generic;
using Guishan.Box;
using Guishan.Brain.Perception;
using Guishan.Brain.Feedback.Core;
using Guishan.Brain.Decision.Core;
using Guishan.Brain.Decision.Situation;
using Guishan.Brain.Decision.Memory;
using Guishan.Brain.Decision.State;
using Guishan.Brain.Decision.Motivation;
using Guishan.Brain.Decision.Arbiter;
using Guishan.Brain.Planning;
using Guishan.Brain.Heartbeat;

namespace Guishan.Brain.Decision
{
    // =============================================================================
    // 模块定位：脑 / 规则③ 决策层（七层栈 · 决策相）
    // 职责：维护 NPC DecisionState；心跳上聚合情境/动机并驱动规划侧输入。
    // 关联：Heartbeat → DecisionManager → PlanningManager；读 Perception/图，不直写箱。
    // 扩展：新 NPC 动机/情境走 RegisterNPC + 配置；玩法域逻辑勿塞本层当捷径。
    // 红线：玩家点击正门不经本层；正式写箱仍 ActionScheduler；取图经 WorldGraphLocator（CR-045）。
    // 文档：brain-rule-entry-directory §1 ③ · ARCHITECTURE_MAP §3.2
    // =============================================================================
    public class DecisionManager : IHeartbeatReceiver
    {
        #region == IHeartbeatReceiver 接口实现 ==

        public TickLevel GetDesiredLevel() => TickLevel.Standard;
        public bool IsReady => WorldGraphLocator.HasActive;

        public void OnPulse(TickLevel currentLevel, long gameTimeSeconds)
        {
            UpdateDecision(WorldGraphLocator.Active, 5.0f, 5.0f);
        }

        #endregion
        private static DecisionManager instance;
        public static DecisionManager Instance => instance ?? (instance = new DecisionManager());

        private readonly Dictionary<string, DecisionState> allStates = new Dictionary<string, DecisionState>();
        private readonly DecisionContext cachedContext = new DecisionContext(); // 池化单例，零 GC 开销

        private DecisionManager() {}

        // 🌟 响应式属性本地高速缓存（代替每次决策轮询 GetProp 图检索）
        private readonly Dictionary<string, bool> npcHasPickaxeCache = new Dictionary<string, bool>();

        public void RegisterNPC(string npcId)
        {
            if (!allStates.ContainsKey(npcId))
            {
                allStates[npcId] = new DecisionState(npcId);
                WorldPhysicsState.Instance.RegisterNPC(npcId);

                // 🌟 响应式事件绑定：监听 NPC 节点的 has_tool_pickaxe 属性变更
                npcHasPickaxeCache[npcId] = false;
                WorldGraphEventBus.Subscribe(npcId, "has_tool_pickaxe", evt =>
                {
                    npcHasPickaxeCache[npcId] = (evt.NumericValue > 0.5f);
                    UnityEngine.Debug.Log($"[DecisionManager] 响应式状态对齐！NPC {npcId} 本地 pickaxe 状态更新为: {npcHasPickaxeCache[npcId]}");
                });
            }
        }

        public DecisionState GetDecisionState(string npcId)
        {
            return allStates.TryGetValue(npcId, out var state) ? state : null;
        }

        public void Clear()
        {
            allStates.Clear();
            cachedContext.Clear();
            npcHasPickaxeCache.Clear();
        }

        /// <summary>
        /// 集中式决策心跳：评估 NPC 动机并将其下发给规划层 (Goal 愿望引擎)
        /// </summary>
        public void UpdateDecision(WorldGraph graph, float deltaTime, float updateRate = 2.0f)
        {
            var characters = graph.QueryNodesByTag("character");

            foreach (var ch in characters)
            {
                string npcId = ch.Id;
                RegisterNPC(npcId);
                DecisionState state = allStates[npcId];

                // 🌟 [防御注入优先]：如果 NPC 目前图属性中被写入了外部强制说明，代表被剧情节拍器或特殊动机劫持了自自主选择
                string explanatory = ch.GetStringProp("explanatory_motivation", "none");
                if (explanatory != "none" && !string.IsNullOrEmpty(explanatory))
                {
                    // 节拍器已经通过 PlanningManager 强下发了 999 目标，自主决策直接挂起，跳过
                    state.WillLockTimeRemaining = 0f;
                    state.CurrentLockedMotiveId = "forced_by_director";
                    continue;
                }

                // 1. 池化组装合并决策只读上下文 (DecisionContext)
                cachedContext.Clear();
                cachedContext.NpcId = npcId;
                cachedContext.HP = ch.GetNumericProp("hp");
                if (cachedContext.HP <= 0f) cachedContext.HP = 100f; // 兜底
                cachedContext.Stamina = ch.GetNumericProp("stamina");
                if (cachedContext.Stamina <= 0f) cachedContext.Stamina = 100f; // 兜底
                cachedContext.Wetness = ch.GetNumericProp("wetness");
                cachedContext.Hunger = ch.GetNumericProp("hunger");
                cachedContext.LocationId = ch.GetStringProp("loc_id", "loc_well");

                // 拉取感知层 snapshot (直接调取感知层池)
                cachedContext.PerceptionSnap = PerceptionPool.GetSnapshot(npcId); // 简易池

                // 2. 记忆检索器根据当前情境过滤提取
                int primarySit = SituationInterpreter.GetPrimarySituation(state);
                MemoryRetriever.RetrieveRelatedMemories(cachedContext, primarySit, cachedContext.RetrievedMemories);

                // 3. 情境理解状态机概率演进
                SituationInterpreter.EvaluateSituation(state, cachedContext, deltaTime, updateRate);

                // 4. 生理/情绪/执念紧迫评估
                // 为联调方便，我们获取 Feedback 中该 NPC 的 MindData (如果有)
                NPCMindData mindData = Feedback.FeedbackManager.Instance?.GetNPCMindData(npcId);

                float physUrgency, emoUrgency, obsUrgency;
                string dominantNeed;
                Guishan.Brain.Decision.State.StateEvaluator.EvaluateUrgency(cachedContext, mindData, out physUrgency, out emoUrgency, out obsUrgency, out dominantNeed);

                // 5. 动机候选生成
                List<MotiveCandidate> candidates = new List<MotiveCandidate>();
                MotivationGenerator.GenerateCandidates(cachedContext, mindData, physUrgency, emoUrgency, obsUrgency, dominantNeed, candidates);

                // 6. 动机排序、意志锁定与回退仲裁
                Goal chosenGoal = MotivationArbiter.ArbitrateMotive(state, mindData, candidates, deltaTime);

                // 7. 对比当前规划层的 Goal，若不符则下发打断，重新进行 GOAP 规划
                var planMem = PlanningManager.Instance.GetPlanMemory(npcId);
                if (planMem == null || planMem.CurrentGoal == null || planMem.CurrentGoal.GoalId != chosenGoal.GoalId)
                {
                    UnityEngine.Debug.Log($"[DecisionManager] NPC {npcId} 自主决策切换目标: {(planMem?.CurrentGoal?.GoalId ?? "none")} -> {chosenGoal.GoalId}，优先级: {chosenGoal.Priority}。");

                    // 🌟 拦截播种：在同位素追踪器中注册该新主意图动机
                    var marker = Guishan.Brain.Trace.Manager.TraceManager.Instance.RegisterNewMotive(
                        npcId,
                        chosenGoal.GoalId,
                        $"自主生成动机 {chosenGoal.GoalId}",
                        planMem?.LastReplanTime ?? 0f
                    );

                    PlanningManager.Instance.SetGoal(npcId, chosenGoal);
                }
            }
        }
    }
}
