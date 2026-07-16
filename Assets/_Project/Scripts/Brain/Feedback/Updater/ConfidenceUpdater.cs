using System;
using UnityEngine;
using Guishan.Brain.Feedback.Core;

namespace Guishan.Brain.Feedback.Updater
{
    /// <summary>
    /// 第4层：信心更新与认知闭环 (无状态逻辑服务)
    /// 更新五维信心与世界信任度，管理后悔修正待办，检查畏缩与万物皆敌崩溃连锁
    /// </summary>
    public static class ConfidenceUpdater
    {
        public static void UpdateConfidenceAndTrust(
            NPCMindData mind,
            FeedbackFact fact,
            float emotionalValence,
            float emotionalIntensity,
            float meaningWeight,
            bool distorted,
            FeedbackResult distResult,
            float currentTime,
            out FeedbackResult finalResult)
        {
            // 索取或复用扭曲输出包
            if (distResult != null)
            {
                finalResult = distResult;
            }
            else
            {
                finalResult = FeedbackPool.GetResult();
                finalResult.NpcId = mind.NpcId;
                finalResult.ActionType = fact.ActionType;
                finalResult.Distorted = false;
            }

            // 1. 确定对应的五维信心属性
            string dimension = fact.ActionType ?? "gather";
            float currentConf = 0.5f;

            switch (dimension)
            {
                case "combat": currentConf = mind.CombatConfidence; break;
                case "gather": currentConf = mind.GatherConfidence; break;
                case "social": currentConf = mind.SocialConfidence; break;
                case "move": currentConf = mind.MoveConfidence; break;
                case "craft": currentConf = mind.CraftConfidence; break;
                default: currentConf = mind.GatherConfidence; dimension = "gather"; break;
            }

            // 2. 判定主观成败 (如果发生扭曲且结果被反转，物理成功在主观中视为失败)
            bool subjectiveSuccess = (fact.Result == FeedbackResultState.Success || fact.Result == FeedbackResultState.PartialSuccess);

            if (distorted)
            {
                // 结果被强行翻转
                subjectiveSuccess = !subjectiveSuccess;
            }

            // 3. 计算信心变化量 (基于配置解耦公式)
            float change = 0f;
            if (subjectiveSuccess)
            {
                change = emotionalIntensity * meaningWeight * (1.0f - currentConf) * mind.Config.ConfidenceGainMultiplier;
            }
            else
            {
                change = -1.0f * emotionalIntensity * meaningWeight * (1.0f + currentConf) * mind.Config.ConfidenceLossMultiplier;
            }

            // 污染度对变动幅度的放大调制
            if (mind.CurrentCorruption > 0.3f)
            {
                change *= (mind.CurrentCorruption > 0.8f) ? 2.0f : 1.2f;
            }

            // 写入更新
            float originalConf = currentConf;
            float newConf = Mathf.Clamp(currentConf + change, 0.05f, 0.95f);
            float actualDelta = newConf - originalConf;

            switch (dimension)
            {
                case "combat": mind.CombatConfidence = newConf; break;
                case "gather": mind.GatherConfidence = newConf; break;
                case "social": mind.SocialConfidence = newConf; break;
                case "move": mind.MoveConfidence = newConf; break;
                case "craft": mind.CraftConfidence = newConf; break;
            }

            finalResult.ConfidenceDelta = actualDelta;

            // 4. 更新世界信任度
            float originalTrust = mind.WorldTrust;
            float trustChange = 0f;

            if (distorted)
            {
                // 发生扭曲使得对物理世界的信任大幅度崩溃
                trustChange = -1.0f * emotionalIntensity * 0.1f;
            }
            else
            {
                if (mind.ConsecutivePositiveEvents >= 3)
                {
                    trustChange = 0.03f; // 连续无扭曲成功上升
                }
                else if (mind.ConsecutiveNegativeEvents >= 3)
                {
                    trustChange = -0.05f; // 连续失败下降
                }
            }

            // 特殊不可理解打断导致信任下降
            if (fact.Interrupted)
            {
                trustChange -= 0.05f;
            }

            mind.WorldTrust = Mathf.Clamp(mind.WorldTrust + trustChange, 0f, 1.0f);
            finalResult.WorldTrustDelta = mind.WorldTrust - originalTrust;

            // 5. 崩溃连锁判定与更新
            // 畏缩判定：信心跌破阈值且在该领域连续失败 3 次
            if (newConf < mind.Config.CoweringThreshold && mind.ConsecutiveNegativeEvents >= 3)
            {
                if (!mind.IsCowering)
                {
                    mind.IsCowering = true;
                    mind.CoweringDimension = dimension;
                    finalResult.TriggeredCowering = true;
                    if (FeedbackVoice.UseHeavenlyDaoNarration(mind.NpcId))
                    {
                        Debug.Log($"[天道] 行人 {mind.NpcId} 心志畏缩（换轨摩擦）。维度: {dimension}");
                    }
                    else
                    {
                        Debug.LogWarning($"[ConfidenceUpdater] NPC {mind.NpcId} 触发【畏缩】崩溃状态！维度: {dimension}");
                    }
                }
            }

            // 万物皆敌判定：信任度低于崩溃线
            if (mind.WorldTrust < mind.Config.WorldTrustCollapseThreshold)
            {
                if (!mind.IsEnemyToAll)
                {
                    mind.IsEnemyToAll = true;
                    finalResult.TriggeredEnemyToAll = true;
                    if (FeedbackVoice.UseHeavenlyDaoNarration(mind.NpcId))
                    {
                        // Hygiene B：保留态，旁白主语=天道；禁匿名危机 LogError
                        Debug.Log($"[天道] 行人 {mind.NpcId} 世界信任崩解（换轨征兆）。信任度: {mind.WorldTrust}");
                    }
                    else
                    {
                        Debug.LogError($"[ConfidenceUpdater] NPC {mind.NpcId} 触发【万物皆敌】极限崩溃状态！信任度: {mind.WorldTrust}");
                    }
                }
            }

            // 6. 注册后悔修正待办 (仅对发生扭曲、且污染不是持续高位 > 0.8 的 NPC 注册)
            if (distorted && mind.CurrentCorruption <= 0.8f)
            {
                mind.HasPendingRegret = true;

                // 随机延迟后悔
                float regretDelay = UnityEngine.Random.Range(mind.Config.RegretMinSeconds, mind.Config.RegretMaxSeconds);
                mind.RegretTriggerTime = currentTime + regretDelay;
                mind.RegretDimension = dimension;
                mind.RegretOriginalDelta = actualDelta;
                mind.RegretIntensity = emotionalIntensity;
                mind.RegretWeight = meaningWeight;

                Debug.Log($"[ConfidenceUpdater] NPC {mind.NpcId} 注册后悔修正定时：将在 {regretDelay:F1}秒 后处理。");
            }
        }
    }
}
