using UnityEngine;
using Guishan.Box;
using Guishan.Brain.Decision.Core;
using Guishan.Brain.Narrative.Core;

namespace Guishan.Brain.Decision.Situation
{
    /// <summary>
    /// ① 情境理解器 (无状态逻辑服务)
    /// 提取感知和状态证据，运行指数衰减的情境概率累积状态机，并更新情境置信度
    /// </summary>
    public static class SituationInterpreter
    {
        public static void EvaluateSituation(
            DecisionState state,
            DecisionContext context,
            float deltaTime,
            float updateRate)
        {
            if (state == null || context == null) return;

            // 1. 初始化原始证据强度 (0.0 ~ 1.0)
            float[] evidences = new float[SituationIndices.Count];
            evidences[SituationIndices.Neutral] = 0.1f; // 基础中性底噪

            // 🌟 威胁证据：可见范围内是否存在怪物/敌对玩家，或自身血量濒死 (HP < 30f)
            if (context.HP < 30f)
            {
                evidences[SituationIndices.Threat] = 0.9f;
            }
            if (context.PerceptionSnap != null)
            {
                // 模拟感知到敌对
                foreach (var signal in context.PerceptionSnap.Signals)
                {
                    if (signal.Key == "threat" || signal.Key == "monster")
                    {
                        evidences[SituationIndices.Threat] = Mathf.Max(evidences[SituationIndices.Threat], 0.85f);
                    }
                }
            }

            // 🌟 社交证据：周围可见其他友好 NPC 且目前无高威胁
            if (context.PerceptionSnap != null && evidences[SituationIndices.Threat] < 0.5f)
            {
                foreach (var signal in context.PerceptionSnap.Signals)
                {
                    if (signal.Key == "character" || signal.Key == "social")
                    {
                        evidences[SituationIndices.Social] = Mathf.Max(evidences[SituationIndices.Social], 0.7f);
                    }
                }
            }

            // 🌟 环境威胁证据：极寒低温且潮湿值高
            if (context.Wetness > 60f || GlobalTiltTable.GetTilt("extreme_cold") > 0.5f)
            {
                evidences[SituationIndices.Environment] = Mathf.Max(evidences[SituationIndices.Environment], 0.75f);
            }

            // 🌟 异常情境：地块上存在诡异标签(如 shadow_fog)
            var graph = WorldGraphLocator.Active;
            if (graph != null && !string.IsNullOrEmpty(context.LocationId))
            {
                var locNode = graph.GetNode(context.LocationId);
                string tag = locNode?.GetStringProp("narrative_env_tag", "none") ?? "none";
                if (tag == "shadow_fog" || tag == "haunted_fog")
                {
                    evidences[SituationIndices.Anomaly] = 0.8f;
                }
            }

            // 2. 指数衰减加权更新：P_new = Lerp(P_old, Evidence, UpdateRate * deltaTime)
            float total = 0f;
            for (int i = 0; i < SituationIndices.Count; i++)
            {
                state.SituationProbabilities[i] = Mathf.Lerp(
                    state.SituationProbabilities[i],
                    evidences[i],
                    updateRate * deltaTime
                );
                total += state.SituationProbabilities[i];
            }

            // 3. 归一化并提取主导情境
            int primaryIndex = SituationIndices.Neutral;
            float primaryVal = 0f;
            int runnerUpIndex = SituationIndices.Neutral;
            float runnerUpVal = 0f;

            if (total > 0f)
            {
                for (int i = 0; i < SituationIndices.Count; i++)
                {
                    state.SituationProbabilities[i] /= total;

                    if (state.SituationProbabilities[i] > primaryVal)
                    {
                        runnerUpVal = primaryVal;
                        runnerUpIndex = primaryIndex;
                        primaryVal = state.SituationProbabilities[i];
                        primaryIndex = i;
                    }
                    else if (state.SituationProbabilities[i] > runnerUpVal)
                    {
                        runnerUpVal = state.SituationProbabilities[i];
                        runnerUpIndex = i;
                    }
                }
            }

            // 4. 计算置信度 (主导情境概率与次大情境概率的差值，反映决策聚焦强度)
            state.SituationConfidence = Mathf.Clamp01(primaryVal - runnerUpVal);
        }

        public static int GetPrimarySituation(DecisionState state)
        {
            int maxIdx = SituationIndices.Neutral;
            float maxVal = -1f;
            for (int i = 0; i < SituationIndices.Count; i++)
            {
                if (state.SituationProbabilities[i] > maxVal)
                {
                    maxVal = state.SituationProbabilities[i];
                    maxIdx = i;
                }
            }
            return maxIdx;
        }
    }
}
