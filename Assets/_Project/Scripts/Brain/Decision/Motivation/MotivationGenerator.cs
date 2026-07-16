using System.Collections.Generic;
using Guishan.Box;
using Guishan.Brain.Decision.Core;
using Guishan.Brain.Feedback.Core;

namespace Guishan.Brain.Decision.Motivation
{
    /// <summary>
    /// ④ 动机生成器 (无状态逻辑服务)
    /// 合并六大动机源的条件触发，生产生成候选动机列表
    /// </summary>
    public static class MotivationGenerator
    {
        public static void GenerateCandidates(
            DecisionContext context,
            NPCMindData mindData,
            float physUrgency,
            float emoUrgency,
            float obsUrgency,
            string dominantNeed,
            List<MotiveCandidate> outCandidates)
        {
            outCandidates.Clear();

            // ==========================================
            // 1. 生理触发源 (Physiological Motives)
            // ==========================================
            if (dominantNeed == "stamina")
            {
                outCandidates.Add(new MotiveCandidate(
                    "gather_food",
                    physUrgency,
                    "physiology",
                    "体力匮乏，需要补充饱食能量"
                ));
            }
            else if (dominantNeed == "warmth")
            {
                outCandidates.Add(new MotiveCandidate(
                    "seek_warmth",
                    physUrgency * 1.1f,
                    "physiology",
                    "体感极为寒冷，需要寻找篝火或房屋避寒"
                ));
            }
            else if (dominantNeed == "hunger")
            {
                outCandidates.Add(new MotiveCandidate(
                    "find_food",
                    physUrgency,
                    "physiology",
                    "饥饿度过高，需要寻找并消耗食物"
                ));
            }

            // ==========================================
            // 2. 感知触发源 (Perceptual Motives)
            // ==========================================
            if (context.PerceptionSnap != null)
            {
                foreach (var sig in context.PerceptionSnap.Signals)
                {
                    if (sig.Key == "threat" || sig.Key == "monster")
                    {
                        // 发现威胁，生成逃避/战斗动机
                        float threatVal = sig.Value / 100f; // 缩放
                        outCandidates.Add(new MotiveCandidate(
                            "flee_to_safety",
                            threatVal * 0.95f,
                            "perception",
                            "感知到敌对怪物或严重生存威胁，需要紧急撤离"
                        ));
                    }
                }
            }

            // ==========================================
            // 3. 记忆触发源 (Memory-Driven Motives)
            // ==========================================
            foreach (var mem in context.RetrievedMemories)
            {
                string desc = mem.GetStringProp("description", "none");
                // 假如联想到历史被雨淋感冒的回忆
                if (desc.Contains("wet") || desc.Contains("cold"))
                {
                    outCandidates.Add(new MotiveCandidate(
                        "get_winter_clothing",
                        0.62f, // 记忆恐惧感知的警告提权
                        "memory",
                        "联想到过去被冻伤淋湿的记忆，必须提前准备御寒衣物"
                    ));
                }
            }

            // ==========================================
            // 4. 执念与心魔触发源 (Obsession Motives)
            // ==========================================
            if (dominantNeed == "obsession")
            {
                outCandidates.Add(new MotiveCandidate(
                    "get_winter_clothing", // 矿工/村民的执念也是获得御寒物
                    obsUrgency,
                    "obsession",
                    "心魔侵蚀和本能欲望要求占有御寒装备"
                ));
            }

            // ==========================================
            // 5. 情绪与崩溃触发源 (Emotional Motives)
            // ==========================================
            if (mindData != null)
            {
                // 如果世界信任度低于极小值 0.15f，触发崩溃万物皆敌：生成主动攻击动机
                if (mindData.WorldTrust < 0.15f)
                {
                    outCandidates.Add(new MotiveCandidate(
                        "combat_threat",
                        0.98f, // 极高崩溃覆盖性动机
                        "emotion",
                        "世界信任彻底崩溃崩溃，进入狂躁万物皆敌状态！"
                    ));
                }
            }

            // 兜底基础日常目标 (若没有其他紧急的，生成日常御寒准备)
            if (outCandidates.Count == 0)
            {
                outCandidates.Add(new MotiveCandidate(
                    "get_winter_clothing",
                    0.3f,
                    "physiology",
                    "日常安稳时的储备动机"
                ));
            }
        }
    }
}
