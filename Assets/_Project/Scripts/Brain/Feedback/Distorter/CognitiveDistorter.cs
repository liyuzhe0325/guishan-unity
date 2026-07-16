using System;
using UnityEngine;
using Guishan.Brain.Feedback.Core;

namespace Guishan.Brain.Feedback.Distorter
{
    /// <summary>
    /// 第3层：认知扭曲执行器 (无状态逻辑服务)
    /// 维护 NPCMindData 的扭曲蓄力池。当池满时，触发结果翻转、对象错认等四维扭曲，生成替代叙事与感知层幻觉标记
    /// </summary>
    public static class CognitiveDistorter
    {
        public static void ProcessTensionAndDistortion(
            NPCMindData mind,
            float injectionEnergy,
            FeedbackFact fact,
            float currentTime,
            out bool distorted,
            out FeedbackResult result)
        {
            distorted = false;
            result = null;

            if (!mind.HasDemonQualification)
            {
                return; // 无资质不扭曲
            }

            // 1. 注入张力能
            mind.TensionPool += injectionEnergy;

            // 2. 根据当前污染度计算动态触发阈值 (污染越高越容易敏感扭曲)
            float threshold = Mathf.Max(1.0f, mind.Config.BaseTensionThreshold - (mind.CurrentCorruption * 4.0f));

            if (mind.TensionPool >= threshold)
            {
                distorted = true;

                // 3. 泄洪：保留 20% 的残余能量 (滑坡效应)
                mind.TensionPool = mind.TensionPool * 0.20f;

                // 从对象池索取输出包
                result = FeedbackPool.GetResult();
                result.NpcId = mind.NpcId;
                result.ActionType = fact.ActionType;
                result.Distorted = true;

                // 4. 依据情感注能强度决定四维扭曲的选择数量 (强度大则扭曲多)
                int numDimensions = 1;
                if (injectionEnergy > 2.0f) numDimensions = 4;
                else if (injectionEnergy > 1.2f) numDimensions = 3;
                else if (injectionEnergy > 0.6f) numDimensions = 2;

                bool flipResult = false;
                bool misidentifyObject = false;
                bool attributionBias = false;

                if (numDimensions >= 1) flipResult = true;
                if (numDimensions >= 2) misidentifyObject = true;
                if (numDimensions >= 3) attributionBias = true;

                // 5. 组装具体的替代叙事与感知层幻觉标记
                string narrative = $"[NPC {mind.NpcId} 发生认知扭曲]: ";

                if (flipResult)
                {
                    // 结果翻转：把原本事实包里的 Success 认知为失败，或者相反
                    if (fact.Result == FeedbackResultState.Success || fact.Result == FeedbackResultState.PartialSuccess)
                    {
                        narrative += "虽然客观上完成了工作，但我深知这不过是欺骗的表象，我彻底失败了。";
                    }
                    else
                    {
                        narrative += "即便物理上停手了，但我的精神已经超脱，我胜利了！";
                    }
                }

                if (misidentifyObject && !string.IsNullOrEmpty(fact.TargetId))
                {
                    // 对象错认：把 A 错认成怪物心魔
                    result.HallucinationTargetId = fact.TargetId;
                    result.HallucinationDescription = "monster_inner_demon"; // 错认标识描述
                    result.HallucinationDuration = 10f; // 幻觉维持 10 秒

                    narrative += $" 我眼前的 {fact.TargetId} 根本不是人类/道具，它是从深渊爬出来的心魔怪物！";
                }

                if (attributionBias)
                {
                    narrative += " 这一切成功的背后，必定隐藏着那个小偷玩家的险恶阴谋。";
                }

                result.AlternativeNarrative = narrative;
                Debug.LogWarning($"[StateSync/CognitiveDistorter] {narrative}");

                // 🌟 拦截污染：在同位素追踪器中注册该意图发生的心脑扭曲
                var activeMarkers = Guishan.Brain.Trace.Manager.TraceManager.Instance.GetActiveMarkers(mind.NpcId);
                if (activeMarkers.Count > 0)
                {
                    ulong activeMarkerId = activeMarkers[activeMarkers.Count - 1].MarkerId;
                    Guishan.Brain.Trace.Manager.TraceManager.Instance.MarkContamination(
                        mind.NpcId,
                        activeMarkerId,
                        $"客观事实: {fact.Result.ToString()}",
                        $"主观认知: 扭曲结果翻转"
                    );
                }
            }
        }
    }
}
