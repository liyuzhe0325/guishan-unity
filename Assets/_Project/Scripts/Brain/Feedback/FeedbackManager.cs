using System.Collections.Generic;
using UnityEngine;
using Guishan.Box;
using Guishan.Brain.Feedback.Core;
using Guishan.Brain.Feedback.Config;
using Guishan.Brain.Feedback.Filter;
using Guishan.Brain.Feedback.Parser;
using Guishan.Brain.Feedback.Distorter;
using Guishan.Brain.Feedback.Updater;
using Guishan.Brain.Heartbeat;

namespace Guishan.Brain.Feedback
{
    // =============================================================================
    // 模块定位：脑 / 规则③ 反馈层（七层栈 · 心智工作记忆）
    // 职责：维护 NPCMindData；心跳上衰减/更新心智字段并与 WorldPhysicsState 对齐。
    // 关联：Heartbeat → FeedbackManager → NPCMindData；上游 Decision/Planning，下游叙事/传染可读。
    // 扩展：新心智字段走 NPCMindConfig/注册表；社交玩法勿绕过本层直改记忆边。
    // 红线：反馈层不 ApplyChange；流言/剧情后果仍走批准写箱路径。
    // 文档：brain-rule-entry-directory §1 ③ · deepseek_evolution_context（七层细节）
    // =============================================================================
    public class FeedbackManager : IHeartbeatReceiver
    {
        #region == IHeartbeatReceiver 接口实现 ==

        public TickLevel GetDesiredLevel() => TickLevel.Standard;
        public bool IsReady => WorldGraphLocator.HasActive;

        public void OnPulse(TickLevel currentLevel, long gameTimeSeconds)
        {
            UpdateMinds(WorldGraphLocator.Active, (float)gameTimeSeconds, 5.0f);
        }

        #endregion
        private static FeedbackManager instance;
        public static FeedbackManager Instance => instance ?? (instance = new FeedbackManager());

        private readonly Dictionary<string, NPCMindData> allNpcMinds = new Dictionary<string, NPCMindData>();

        private FeedbackManager() {}

        public void RegisterNPC(string npcId, NPCMindConfig config = null)
        {
            if (!allNpcMinds.ContainsKey(npcId))
            {
                allNpcMinds[npcId] = new NPCMindData(npcId, config);
                // 🌟 注册至物理状态扁平内存块中，分配高速连续 struct 空间
                WorldPhysicsState.Instance.RegisterNPC(npcId);
            }
        }

        public NPCMindData GetMind(string npcId)
        {
            return allNpcMinds.TryGetValue(npcId, out var mind) ? mind : null;
        }

        public NPCMindData GetNPCMindData(string npcId)
        {
            return GetMind(npcId);
        }

        public void Clear()
        {
            allNpcMinds.Clear();
        }

        /// <summary>
        /// 反馈层核心处理入口 (全链路流水线)
        /// </summary>
        public void ProcessActionFeedback(
            WorldGraph graph,
            string npcId,
            string actionId,
            string actionType,
            bool rawSuccess,
            string targetId,
            string locationId,
            float spentStamina,
            bool interrupted,
            List<string> extraEvents,
            float currentTime)
        {
            if (!allNpcMinds.TryGetValue(npcId, out var mind))
            {
                // 自动注册
                RegisterNPC(npcId);
                mind = allNpcMinds[npcId];
            }

            // 同步最新的污染度缓存
            GraphNode node = graph.GetNode(npcId);
            if (node != null)
            {
                mind.CurrentCorruption = node.GetNumericProp("corruption", 0f);
            }

            // ===== 第0层：事件筛选与评级 =====
            EventUrgencyLevel urgencyLevel;
            bool shouldProcess = EventFilter.ShouldProcessEvent(actionType, interrupted, spentStamina, currentTime, out urgencyLevel);
            if (!shouldProcess)
            {
                Debug.Log($"[FeedbackManager] NPC {npcId} 事件 {actionId} (L3/L4) 被风暴保护机制或低关注度过滤丢弃。");
                return;
            }

            // ===== 第1层：客观事实解析 (池化事实包组装) =====
            FeedbackFact fact = FactParser.ParseFact(
                actionId,
                actionType,
                rawSuccess,
                targetId,
                locationId,
                spentStamina,
                interrupted,
                extraEvents,
                currentTime
            );

            // ===== 第2层：情感与意义赋值 =====
            float emotionalValence;
            float emotionalIntensity;
            float meaningWeight;
            float tensionInjection;

            AffectionEvaluator.EvaluateAffectionAndMeaning(
                mind,
                fact,
                out emotionalValence,
                out emotionalIntensity,
                out meaningWeight,
                out tensionInjection
            );

            // ===== 分支入口与第3层：资质路由器 & 认知扭曲执行器 =====
            bool isFullPipeline = BranchGateway.RoutePipeline(mind);
            bool distorted = false;
            FeedbackResult distResult = null;

            if (isFullPipeline)
            {
                // 走完整链路进行扭曲判定
                CognitiveDistorter.ProcessTensionAndDistortion(
                    mind,
                    tensionInjection,
                    fact,
                    currentTime,
                    out distorted,
                    out distResult
                );
            }

            // ===== 第4层：信心更新与认知闭环 =====
            FeedbackResult finalResult = null;
            ConfidenceUpdater.UpdateConfidenceAndTrust(
                mind,
                fact,
                emotionalValence,
                emotionalIntensity,
                meaningWeight,
                distorted,
                distResult,
                currentTime,
                out finalResult
            );

            // ===== 第5层：信号分发与路由 =====
            OutputDistributor.DistributeSignals(graph, finalResult, mind);

            // 🌟 释放回收池化对象，消灭 GC 分配压力！
            FeedbackPool.ReleaseFact(fact);
            FeedbackPool.ReleaseResult(finalResult);
        }

        /// <summary>
        /// 集中式时钟心跳 (每帧在主线程 Update 中轮询，执行衰减、后悔待办触发)
        /// </summary>
        public void UpdateMinds(WorldGraph graph, float currentTime, float deltaTime)
        {
            foreach (var mind in allNpcMinds.Values)
            {
                // 1. 蓄力池自然衰减 (每 10 秒衰减一次)
                if (currentTime - mind.LastTensionDecayTime >= mind.Config.TensionDecayInterval && mind.TensionPool > 0f)
                {
                    // 衰减不能低于 20% 执念残余
                    float threshold = Mathf.Max(1.0f, mind.Config.BaseTensionThreshold - (mind.CurrentCorruption * 4.0f));
                    float minResidue = threshold * 0.20f;

                    mind.TensionPool = Mathf.Max(minResidue, mind.TensionPool - mind.Config.TensionDecayStep);
                    mind.LastTensionDecayTime = currentTime;
                }

                // 2. 后悔修正待办检查与执行 (时间到达且污染未持续高位 <= 0.8)
                if (mind.HasPendingRegret && currentTime >= mind.RegretTriggerTime)
                {
                    if (mind.CurrentCorruption <= 0.8f)
                    {
                        // 执行信心值向物理事实靠拢的回调
                        float currentConf = 0.5f;
                        string dim = mind.RegretDimension;

                        switch (dim)
                        {
                            case "combat": currentConf = mind.CombatConfidence; break;
                            case "gather": currentConf = mind.GatherConfidence; break;
                            case "social": currentConf = mind.SocialConfidence; break;
                            case "move": currentConf = mind.MoveConfidence; break;
                            case "craft": currentConf = mind.CraftConfidence; break;
                        }

                        // 后悔修正：向事实反方向修正 10% 到 30% (即回调原 Delta 的 20%)
                        // 如果原来是负变化 (原本客观成功但认知为失败导致信心下降)，后悔时就要加上部分变化量
                        float correction = -1.0f * mind.RegretOriginalDelta * mind.Config.RegretRecoveryRatio;
                        float newConf = Mathf.Clamp(currentConf + correction, 0.05f, 0.95f);

                        switch (dim)
                        {
                            case "combat": mind.CombatConfidence = newConf; break;
                            case "gather": mind.GatherConfidence = newConf; break;
                            case "social": mind.SocialConfidence = newConf; break;
                            case "move": mind.MoveConfidence = newConf; break;
                            case "craft": mind.CraftConfidence = newConf; break;
                        }

                        // 同步持久化回图数据库
                        graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = mind.NpcId, Key = dim + "_confidence", FloatValue = newConf });
                        Debug.Log($"[Feedback/RegretScheduler] NPC {mind.NpcId} 触发后悔修正！维度 {dim} 信心由 {currentConf:F2} 回调修正为 {newConf:F2} (幅比: {mind.Config.RegretRecoveryRatio * 100}%)。");
                    }
                    else
                    {
                        Debug.LogWarning($"[Feedback/RegretScheduler] NPC {mind.NpcId} 因污染过高 ({mind.CurrentCorruption:F2} > 0.8)，拒绝执行后悔修正！扭曲彻底固化！");
                    }
                    mind.HasPendingRegret = false;
                }

                // 3. 情感余韵衰减 (无事件超过 30 秒归零计数器)
                if (currentTime - mind.LastEventTimestamp >= 30.0f && (mind.ConsecutivePositiveEvents > 0 || mind.ConsecutiveNegativeEvents > 0))
                {
                    mind.ConsecutivePositiveEvents = 0;
                    mind.ConsecutiveNegativeEvents = 0;
                    Debug.Log($"[FeedbackManager] NPC {mind.NpcId} 情绪余韵冷凝消散。");
                }
            }
        }

        /// <summary>
        /// 玩家干预安抚解除崩溃连锁状态
        /// </summary>
        public void ResolveBreakdownByPlayer(WorldGraph graph, string npcId)
        {
            if (allNpcMinds.TryGetValue(npcId, out var mind))
            {
                mind.IsCowering = false;
                mind.CoweringDimension = "";
                mind.DimensionFailStreak = 0;
                mind.IsEnemyToAll = false;

                // 信任度强制拉回安全线以上 0.35f
                mind.WorldTrust = Mathf.Max(0.35f, mind.WorldTrust);

                // 更新持久化至图
                graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = npcId, Key = "is_cowering", FloatValue = 0f });
                graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = npcId, Key = "is_enemy_to_all", FloatValue = 0f });
                graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = npcId, Key = "world_trust", FloatValue = mind.WorldTrust });

                Debug.LogWarning($"[Feedback/PlayerIntervention] 玩家安抚干预起效！NPC {npcId} 的畏缩与万物皆敌危机已成功解除！");
            }
        }

        /// <summary>
        /// 轮回重置时，清空非持久化状态，只在图中保留信心和信任沉淀
        /// </summary>
        public void OnEpochReset(WorldGraph graph)
        {
            foreach (var mind in allNpcMinds.Values)
            {
                // 清空运行时非持久化状态
                mind.TensionPool = 0f;
                mind.LastTensionDecayTime = 0f;
                mind.LastEventTimestamp = 0f;
                mind.LastEmotionalValence = 0f;
                mind.ConsecutivePositiveEvents = 0;
                mind.ConsecutiveNegativeEvents = 0;
                mind.HasPendingRegret = false;
                mind.IsCowering = false;
                mind.CoweringDimension = "";
                mind.DimensionFailStreak = 0;
                mind.IsEnemyToAll = false;

                // 持久化属性写入图
                graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = mind.NpcId, Key = "is_cowering", FloatValue = 0f });
                graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = mind.NpcId, Key = "is_enemy_to_all", FloatValue = 0f });
            }
            Debug.Log("[Feedback/EpochReset] 轮回重置反馈层状态清空完毕。");
        }
    }
}
