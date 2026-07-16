using System;
using UnityEngine;
using Guishan.Brain.Feedback.Core;

namespace Guishan.Brain.Feedback.Parser
{
    /// <summary>
    /// 第2层：情感与意义评估器 (无状态逻辑服务)
    /// 计算动作的情感极性强度、情感惯性余韵平滑过滤，评估意义权重并对有资质 NPC 进行张力注能
    /// </summary>
    public static class AffectionEvaluator
    {
        public static void EvaluateAffectionAndMeaning(
            NPCMindData mind,
            FeedbackFact fact,
            out float emotionalValence,      // 情感极性 (-1.0f 到 1.0f)
            out float emotionalIntensity,    // 情感强度 (0.1f 到 1.0f)
            out float meaningWeight,          // 意义权重 (0.3f 到 2.0f)
            out float tensionInjection)      // 张力注能量
        {
            float currentTime = fact.Timestamp;

            // 1. 基础极性判定 (成功为正, 失败为负, 部分成功为中性偏正)
            float baseValence = 0f;
            if (fact.Result == FeedbackResultState.Success)
            {
                baseValence = 1.0f;
            }
            else if (fact.Result == FeedbackResultState.PartialSuccess)
            {
                baseValence = 0.3f;
            }
            else
            {
                baseValence = -1.0f;
            }

            // 2. 情感极性与强度的污染度调制
            float corruption = mind.CurrentCorruption;
            float corruptionMultiplier = 1.0f;

            if (corruption > 0.2f && corruption <= 0.5f)
            {
                corruptionMultiplier = 1.2f;
            }
            else if (corruption > 0.5f && corruption <= 0.7f)
            {
                corruptionMultiplier = 1.5f;
            }
            else if (corruption > 0.7f && corruption <= 0.9f)
            {
                corruptionMultiplier = 2.0f;
            }
            else if (corruption > 0.9f)
            {
                corruptionMultiplier = 2.0f;
                // 🌟 极高污染疯狂状态：50% 概率极性强行取反！(疯狂扭曲)
                if (UnityEngine.Random.value > 0.5f)
                {
                    baseValence *= -1.0f;
                }
            }

            // 3. 情感惯性修正 (余韵平滑，防止瞬间逆转)
            if (currentTime - mind.LastEventTimestamp < 3.0f && mind.LastEventTimestamp > 0f)
            {
                // 与上一次余韵进行平滑插值插值
                baseValence = Mathf.Lerp(mind.LastEmotionalValence, baseValence, 0.4f);
            }

            // 保存工作内存
            mind.LastEmotionalValence = baseValence;
            mind.LastEventTimestamp = currentTime;

            if (baseValence > 0.1f)
            {
                mind.ConsecutivePositiveEvents++;
                mind.ConsecutiveNegativeEvents = 0;
            }
            else if (baseValence < -0.1f)
            {
                mind.ConsecutiveNegativeEvents++;
                mind.ConsecutivePositiveEvents = 0;
            }

            emotionalValence = Mathf.Clamp(baseValence, -1.0f, 1.0f);

            // 4. 情感强度阈值判定 (非纯乘积，模拟主观跳跃性)
            float intensity = 0.2f;
            if (fact.Result == FeedbackResultState.Failure && fact.SpentStamina > 50f)
            {
                intensity = UnityEngine.Random.Range(0.85f, 1.00f); // 强投入却失败
            }
            else if (corruption > 0.6f && !string.IsNullOrEmpty(fact.TargetId))
            {
                intensity = UnityEngine.Random.Range(0.80f, 0.95f); // 高污染交互事件
            }
            else if (fact.Result == FeedbackResultState.PartialSuccess && fact.SpentStamina > 30f)
            {
                intensity = UnityEngine.Random.Range(0.60f, 0.80f); // 中强部分成功
            }
            else if (fact.Result == FeedbackResultState.Success)
            {
                intensity = UnityEngine.Random.Range(0.40f, 0.60f); // 普通成功中等
            }
            else
            {
                intensity = UnityEngine.Random.Range(0.10f, 0.30f); // 日常小事件
            }

            // 污染度乘数放大
            emotionalIntensity = Mathf.Clamp(intensity * corruptionMultiplier, 0.1f, 1.0f);

            // 5. 意义权重评估
            // 判定动作类型与当前 NPC 偏好 (这里以 actionId 包含关键前缀作简易关联)
            float weight = 1.0f;
            if (fact.ActionType == "gather" || fact.ActionType == "combat")
            {
                weight = 1.5f; // 主动关联度高
            }
            else if (fact.ActionType == "move")
            {
                weight = 0.3f; // 纯物理寻路关联度底
            }

            meaningWeight = weight;

            // 6. 认知张力注能计算 (仅对有资质者输出注能量)
            if (mind.HasDemonQualification)
            {
                tensionInjection = emotionalIntensity * meaningWeight * (1.0f + corruption * 0.5f);
            }
            else
            {
                tensionInjection = 0f;
            }
        }
    }
}
