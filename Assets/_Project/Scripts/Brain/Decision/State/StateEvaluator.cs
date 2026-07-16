using UnityEngine;
using Guishan.Brain.Decision.Core;
using Guishan.Brain.Feedback.Core;
using Guishan.Brain.Narrative.Core;

namespace Guishan.Brain.Decision.State
{
    /// <summary>
    /// ③ 状态评估器 (无状态逻辑服务)
    /// 计算生理、情绪及执念的紧迫度得分，提取当前的主导需求
    /// </summary>
    public static class StateEvaluator
    {
        public static void EvaluateUrgency(
            DecisionContext context,
            NPCMindData mindData,
            out float physUrgency,
            out float emoUrgency,
            out float obsUrgency,
            out string dominantNeed)
        {
            physUrgency = 0f;
            emoUrgency = 0f;
            obsUrgency = 0f;
            dominantNeed = "none";

            // 1. 生理紧迫度评估 (生理健康度、Stamina 与低温受冻、饥饿)
            // Stamina 越低，感知紧迫度非线性增加 (低于 30f 时疲劳感指数飙升)
            float staminaUrgency = 0f;
            if (context.Stamina < 40f)
            {
                staminaUrgency = Mathf.Pow((40f - context.Stamina) / 40f, 2f); // 二次爆发
            }
            else
            {
                staminaUrgency = Mathf.Clamp01((100f - context.Stamina) / 100f) * 0.15f; // 精力充足时感知极低
            }

            // 潮湿值与外界低温综合折算受冻紧迫
            float coldIntensity = GlobalTiltTable.GetTilt("extreme_cold", 0f);
            float coldUrgency = Mathf.Clamp01((context.Wetness * coldIntensity) / 100f);

            // 饥饿值评估：引入非线性感知曲线，防止低饥饿度频繁找食，高饥饿度指数级上升
            float hungerUrgency = 0f;
            if (context.Hunger > 50f)
            {
                hungerUrgency = Mathf.Pow((context.Hunger - 50f) / 50f, 2f); // 二次爆发
            }
            else
            {
                hungerUrgency = (context.Hunger / 100f) * 0.1f; // 低饥饿时只产生极微弱的背景意愿
            }

            physUrgency = Mathf.Max(staminaUrgency, coldUrgency, hungerUrgency);

            if (physUrgency > 0.1f)
            {
                if (hungerUrgency >= staminaUrgency && hungerUrgency >= coldUrgency)
                {
                    dominantNeed = "hunger";
                }
                else
                {
                    dominantNeed = (staminaUrgency >= coldUrgency) ? "stamina" : "warmth";
                }
            }

            // 2. 情绪紧迫度评估
            if (mindData != null)
            {
                // 蓄力池高度、崩溃程度以及五维信心低落综合算作愤怒/恐惧的情绪紧迫
                float tension = mindData.TensionPool;

                // 寻找最低信心值
                float minConfidence = Mathf.Min(
                    mindData.CombatConfidence,
                    mindData.GatherConfidence,
                    mindData.SocialConfidence,
                    mindData.MoveConfidence,
                    mindData.CraftConfidence
                );
                float confidenceUrgency = Mathf.Clamp01(1f - minConfidence);

                emoUrgency = Mathf.Max(tension, confidenceUrgency);

                // 如果情绪更紧迫，更新主导需求
                if (emoUrgency > physUrgency)
                {
                    dominantNeed = (tension >= confidenceUrgency) ? "vent_tension" : "recover_confidence";
                }
            }

            // 3. 执念紧迫度评估 (心魔执念、任务紧迫)
            if (mindData != null && mindData.CorruptionValue > 0.1f)
            {
                // 心魔污染越大，执念宣泄的紧迫度呈指数递增
                obsUrgency = mindData.CorruptionValue * 0.9f;

                if (obsUrgency > physUrgency && obsUrgency > emoUrgency)
                {
                    dominantNeed = "obsession";
                }
            }
        }
    }
}
