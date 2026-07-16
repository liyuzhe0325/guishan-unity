using System.Collections.Generic;
using UnityEngine;
using Guishan.Box;
using Guishan.Shared;

namespace Guishan.Brain
{
    public class NPCIdentity : MonoBehaviour
    {
        public string NpcNodeId;            // 绑定的图节点 ID（如 "npc_laotie"）

        // 动态动机优先级队列
        private List<Goal> goalQueue = new List<Goal>();

        private Goal currentGoal;
        public Goal CurrentGoal => currentGoal;

        // 🌟 意志锁定锁：防止频繁来回摆动/抽搐
        private GameTime commitmentEndTime; // 锁定结束的绝对时间
        private const int CommitmentDurationKe = 4; // 每次选择新动机，至少坚持 4 刻钟（1小时）
        private const int EmergencyPriorityThreshold = 50; // 除非新动机比当前动机高出 50 点，否则锁定期间不予切换

        // 注入新动机（来自日常作息或导演强行干预）
        public void InjectGoal(Goal newGoal)
        {
            if (newGoal == null) return;

            goalQueue.RemoveAll(g => g.Id == newGoal.Id);
            goalQueue.Add(newGoal);

            // 按优先级降序排序
            goalQueue.Sort((a, b) => b.Priority.CompareTo(a.Priority));

            EvaluateCurrentGoal();
        }

        // 移除失效动机
        public void RemoveGoal(string goalId)
        {
            goalQueue.RemoveAll(g => g.Id == goalId);
            EvaluateCurrentGoal();
        }

        // 评估并选择当前最优动机
        private void EvaluateCurrentGoal()
        {
            if (goalQueue.Count == 0)
            {
                currentGoal = null;
                UpdateGraphBehaviorState("idle");
                return;
            }

            Goal topGoal = goalQueue[0];

            // 🌟 意志锁定检查
            if (currentGoal != null && currentGoal.Id != topGoal.Id)
            {
                GameTime currentTime = TimeManager.Instance.CurrentTime;

                // 如果当前还处于锁定时间内
                if (currentTime < commitmentEndTime)
                {
                    // 只有当新动机是紧急危机（优先级差值大于 50）时，才允许强行打断
                    int priorityDiff = topGoal.Priority - currentGoal.Priority;
                    if (priorityDiff < EmergencyPriorityThreshold)
                    {
                        // 拒绝切换，继续坚持当前动机
                        return;
                    }
                }
            }

            // 切换动机，并重新设定意志锁定结束时间
            if (currentGoal == null || currentGoal.Id != topGoal.Id)
            {
                currentGoal = topGoal;
                commitmentEndTime = TimeManager.Instance.CurrentTime.AddKe(CommitmentDurationKe);
                OnGoalChanged(currentGoal);
            }
        }

        private void OnGoalChanged(Goal newGoal)
        {
            Debug.Log($"[NPC AI] {NpcNodeId} 的动机变更为: {newGoal.Id} (优先级: {newGoal.Priority})，意志锁定至 {commitmentEndTime}");
            UpdateGraphBehaviorState(newGoal.Id);
        }

        private void UpdateGraphBehaviorState(string state)
        {
            // 此处通常需要调用图数据库写接口，通知表现层播放动画。我们将在下一步联调中编写代理。
        }
    }
}
