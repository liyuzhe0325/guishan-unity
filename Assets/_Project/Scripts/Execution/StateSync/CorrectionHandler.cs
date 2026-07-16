using System.Collections.Generic;
using UnityEngine;

namespace Guishan.Execution.StateSync
{
    /// <summary>
    /// 偏差校正处理器
    /// 处理失步校正。支持 SmoothDamp 平滑过渡，以及 10秒内超5次校正自动降级为硬切 (Teleport) 的防抖动机制
    /// </summary>
    public class CorrectionHandler
    {
        private readonly EventBuffer eventBuffer;
        private readonly DesyncDetector detector;

        // 记录最近 10 秒内的校正触发时间戳
        private readonly List<float> correctionTimestamps = new List<float>();

        private Vector2 smoothVelocity = Vector2.zero;

        public CorrectionHandler(EventBuffer buffer, DesyncDetector detector)
        {
            this.eventBuffer = buffer;
            this.detector = detector;
        }

        /// <summary>
        /// 执行校正计算，返回 NPC 下一帧的物理位置坐标
        /// </summary>
        public Vector2 ExecuteCorrection(
            string npcId,
            Vector2 unityCurrentPos,
            Vector2 cacheTargetPos,
            float deltaTime,
            float currentTimeSeconds,
            out bool isHardTeleport)
        {
            isHardTeleport = false;

            // 1. 清理 10 秒窗口外的陈旧时间戳
            correctionTimestamps.RemoveAll(t => (currentTimeSeconds - t) > 10.0f);

            // 2. 检测防抖动降级 (10 秒内触发超过 5 次)
            if (correctionTimestamps.Count >= 5)
            {
                isHardTeleport = true;
                Debug.LogWarning($"[CorrectionHandler] NPC {npcId} 十秒内校正超5次，防抖触发：强制执行硬切 (Teleport)！");

                // 硬切：直接归位
                smoothVelocity = Vector2.zero;
                return cacheTargetPos;
            }

            // 3. 生产 Correction 行为事件进入事件流
            if (Vector2.Distance(unityCurrentPos, cacheTargetPos) > detector.Config.DesyncThreshold)
            {
                // 如果这是本次失步的首次校正帧，记录时间戳并入队事件
                if (correctionTimestamps.Count == 0 || (currentTimeSeconds - correctionTimestamps[correctionTimestamps.Count - 1]) > 0.5f)
                {
                    correctionTimestamps.Add(currentTimeSeconds);

                    NPCBehaviorEvent cov = new NPCBehaviorEvent
                    {
                        EventId = $"evt_cor_{npcId}_{UnityEngine.Random.Range(100, 999)}",
                        NpcId = npcId,
                        Timestamp = currentTimeSeconds,
                        Type = NPCEventType.Correction,
                        CorrectionReason = "desync",
                        StartPos = unityCurrentPos,
                        EndPos = cacheTargetPos
                    };
                    eventBuffer.TryEnqueue(cov);
                }
            }

            // 4. SmoothDamp 平滑插值计算
            float smoothTime = detector.Config.CorrectionSmoothTime;
            return Vector2.SmoothDamp(unityCurrentPos, cacheTargetPos, ref smoothVelocity, smoothTime, float.MaxValue, deltaTime);
        }

        public void ClearHistory()
        {
            correctionTimestamps.Clear();
            smoothVelocity = Vector2.zero;
        }
    }
}
