using System.Collections.Generic;
using Guishan.Brain.Decision.Core;
using Guishan.Brain.Decision.Motivation;
using Guishan.Brain.Decision.Situation;
using Guishan.Brain.Feedback.Core;

namespace Guishan.Brain.Decision.Arbiter
{
    /// <summary>
    /// 规则③ 决策内部 · 动机仲裁器（非规则⑤因果）。Eng-Clean CR-061。
    /// 管理意志锁定（Will Lock）抑制震荡，执行优先级加权排序，并提供防死锁的五级备选回退机制
    /// </summary>
    public static class MotivationArbiter
    {
        public static Goal ArbitrateMotive(
            DecisionState state,
            NPCMindData mindData,
            List<MotiveCandidate> candidates,
            float deltaTime)
        {
            if (state == null || candidates == null || candidates.Count == 0)
            {
                return new Goal("idle");
            }

            // ==========================================
            // 1. 意志锁定机制 (Will Lock) 检查与冷却
            // ==========================================
            if (state.WillLockTimeRemaining > 0f && !string.IsNullOrEmpty(state.CurrentLockedMotiveId))
            {
                state.WillLockTimeRemaining -= deltaTime;

                // 寻找新生成列表中是否存在比当前锁定动机优先级高出 0.2f 以上的突破性目标
                MotiveCandidate highest = GetHighestPriority(candidates);
                MotiveCandidate currentLocked = FindCandidate(candidates, state.CurrentLockedMotiveId);

                float currentLockedPriority = currentLocked != null ? currentLocked.BasePriority : 0f;

                if (highest != null && highest.BasePriority - currentLockedPriority < 0.20f)
                {
                    // 维持锁定
                    return new Goal(state.CurrentLockedMotiveId, (int)(currentLockedPriority * 10f));
                }
                else
                {
                    // 高出 0.2 以上或原锁定已无，解除锁定
                    state.WillLockTimeRemaining = 0f;
                }
            }

            // ==========================================
            // 2. 动机优先级重排序 (情境提权、性格倾斜)
            // ==========================================
            // 根据当前主导情境对不同类别的动机加权
            int primarySit = SituationInterpreter.GetPrimarySituation(state);

            foreach (var cand in candidates)
            {
                float score = cand.BasePriority;

                // 情境匹配提权 (0.3 权重)
                if (primarySit == SituationIndices.Threat && cand.GoalId == "flee_to_safety") score += 0.3f;
                if (primarySit == SituationIndices.Environment && cand.GoalId == "seek_warmth") score += 0.3f;
                if (primarySit == SituationIndices.Social && cand.GoalId == "socialize") score += 0.2f;

                // 强制崩溃万物皆敌覆盖
                if (cand.GoalId == "combat_threat") score = 0.99f;

                cand.FinalPriority = UnityEngine.Mathf.Clamp01(score);
            }

            // 降序排序
            candidates.Sort((a, b) => b.FinalPriority.CompareTo(a.FinalPriority));

            // ==========================================
            // 3. 五级回退可行性判定与兜底 (防止 GOAP 寻路死锁)
            // ==========================================
            foreach (var cand in candidates)
            {
                // 如果该动机之前没怎么连续失败，或者我们没有其它选择了
                if (state.CurrentMotiveFailStreak < 2 || candidates.Count == 1)
                {
                    state.CurrentLockedMotiveId = cand.GoalId;

                    // 意志锁重置 (默认 4.0 秒，除非是高频逃跑等临时打断)
                    state.WillLockTimeRemaining = 4.0f;

                    // 失败重置
                    state.CurrentMotiveFailStreak = 0;

                    return new Goal(cand.GoalId, (int)(cand.FinalPriority * 10f));
                }
                else
                {
                    // 连续失败超标，退让给下一个
                    UnityEngine.Debug.LogWarning($"[MotivationArbiter] NPC {state.NpcId} 的动机 {cand.GoalId} 连续失败/受阻，退让回退给备选目标...");
                }
            }

            // 五级兜底：Idle 安全发呆，清除锁定
            state.CurrentLockedMotiveId = "idle";
            state.WillLockTimeRemaining = 0f;
            state.CurrentMotiveFailStreak = 0;
            return new Goal("idle", 2);
        }

        private static MotiveCandidate GetHighestPriority(List<MotiveCandidate> list)
        {
            if (list == null || list.Count == 0) return null;
            MotiveCandidate max = list[0];
            for (int i = 1; i < list.Count; i++)
            {
                if (list[i].BasePriority > max.BasePriority) max = list[i];
            }
            return max;
        }

        private static MotiveCandidate FindCandidate(List<MotiveCandidate> list, string goalId)
        {
            return list.Find(c => c.GoalId == goalId);
        }
    }
}
