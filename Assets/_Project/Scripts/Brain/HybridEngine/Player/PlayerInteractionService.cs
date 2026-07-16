using System;
using System.Collections.Generic;
using UnityEngine;
using Guishan.View;
using Guishan.Brain.Translation;

namespace Guishan.Brain.HybridEngine.Player
{
    // =============================================================================
    // 模块定位：脑 / Hybrid 显式 ACE 交互（L5 已退役点击旁路）
    // 职责：经 SimulateInputSignal / TryInteractWith 显式调用 ACE；不订阅 OnInputSignalCaptured。
    // 关联：ACEngine.FindBestAction/Execute；测卷 BoxVerification 直调 SimulateInputSignal。
    // 扩展：新 Hybrid 交互加 ACE 配置；正式玩法点击仍走 PlayerCommandRouter 正门。
    // 红线：禁止 OnEnable 订阅 WorldViewSync 点击铃；禁止恢复 `+=` 旁路（见 Runtime_Wiring_Map W7）。
    // 文档：docs/reference/Runtime_Wiring_Map.md · three-layer-closure-plan §阶段2
    // =============================================================================
    public class PlayerInteractionService : MonoBehaviour
    {
        public static PlayerInteractionService Instance { get; private set; }

        [Header("最大交互物理距离")]
        public float MaxInteractionDistance = 4.0f;

        private HybridEntity playerEntity;

        // 用于测试的回调，验证动作是否成功执行 (ActionId, IsSuccess)
        public event Action<string, bool> OnInteractionExecuted;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
            }
        }

        public void Initialize(HybridEntity entity)
        {
            playerEntity = entity;
        }

        /// <summary>
        /// 测卷/沙盒显式入口：不经 View 点击铃，不抢 formal root。
        /// </summary>
        public void SimulateInputSignal(InputSignal signal)
        {
            HandleInputSignal(signal);
        }

        private void HandleInputSignal(InputSignal signal)
        {
            if (playerEntity == null) return;

            // 我们处理 EntityClick 信号 (通过 Raycast 命中实体后派发)
            if (signal.Type == SignalType.MouseClick && signal.Key == "EntityClick")
            {
                if (signal.Parameters != null && signal.Parameters.TryGetValue("entity_id", out string targetId))
                {
                    TryInteractWith(targetId);
                }
            }
        }

        /// <summary>
        /// 尝试与特定实体进行万物统一 ACE 交互
        /// </summary>
        public bool TryInteractWith(string targetId)
        {
            if (playerEntity == null) return false;

            // 1. 在 Spawner 中寻找目标物理实体
            var targetEntity = Lifecycle.Spawner.Instance.ActiveEntities.Find(e => e.entity_id == targetId);
            if (targetEntity == null)
            {
                Debug.LogWarning($"[PlayerInteractionService] 交互目标 {targetId} 不存在或已被回收！");
                OnInteractionExecuted?.Invoke("", false);
                return false;
            }

            // 2. 距离检查
            float dist = Vector3.Distance(playerEntity.GetPosition(), targetEntity.GetPosition());
            if (dist > MaxInteractionDistance)
            {
                Debug.LogWarning($"[PlayerInteractionService] 距离目标 {targetId} 过远！距离: {dist:F2}米，最大限制: {MaxInteractionDistance:F2}米");
                OnInteractionExecuted?.Invoke("", false);
                return false;
            }

            // 3. 通用动作匹配：在 ACEngine 中寻找能在 targetEntity 上对 player 适用的第一个合法动作
            string matchedActionId = ACEngine.FindBestAction(playerEntity, targetEntity);
            if (string.IsNullOrEmpty(matchedActionId))
            {
                Debug.LogWarning($"[PlayerInteractionService] 目标 {targetId} 目前没有可执行的合法动作！");
                OnInteractionExecuted?.Invoke("", false);
                return false;
            }

            // 4. 执行动作
            bool success = ACEngine.Execute(matchedActionId, playerEntity, targetEntity);
            Debug.Log($"[PlayerInteractionService] 玩家对目标 {targetId} 执行动作 {matchedActionId} 结果: {success}");

            OnInteractionExecuted?.Invoke(matchedActionId, success);
            return success;
        }
    }
}
