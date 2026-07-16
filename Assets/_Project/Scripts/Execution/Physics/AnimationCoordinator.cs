using UnityEngine;

namespace Guishan.Execution
{
    /// <summary>
    /// 动画协调器 (物理与表现同步)
    /// 驱动 Walk/Run 动画混合，并在多 NPC 时提供 LOD 性能自适应降低更新频率
    /// </summary>
    public class AnimationCoordinator
    {
        private readonly PhysicsConfig config;

        // 测试诊断状态
        public string CurrentAnimationState { get; private set; } = "Idle";
        public float LastUpdateFrame { get; private set; } = 0;

        private int frameCount = 0;

        public AnimationCoordinator(PhysicsConfig config)
        {
            this.config = config ?? new PhysicsConfig();
        }

        /// <summary>
        /// 更新动画参数与 LOD 降采样控制
        /// </summary>
        public void UpdateAnimationState(float distanceToPlayer, float currentSpeed, Animator animator = null)
        {
            frameCount++;

            // 1. LOD 性能预算管理 (LOD 2: 30米外完全停止动画参数更新)
            if (distanceToPlayer > config.Lod1Radius)
            {
                CurrentAnimationState = "LOD_Sleep";
                return;
            }

            // 2. LOD 1: 10~30米半帧率降采样
            if (distanceToPlayer > config.Lod0Radius)
            {
                if (frameCount % 2 != 0)
                {
                    return; // 隔帧跳过更新，保留上帧状态
                }
            }

            // 3. LOD 0: 10米内高画质满帧更新，混合计算
            LastUpdateFrame = frameCount;

            if (currentSpeed < 0.1f)
            {
                CurrentAnimationState = "Idle";
                if (animator != null) animator.SetFloat("Speed", 0f);
            }
            else if (currentSpeed <= 1.5f)
            {
                CurrentAnimationState = "Walk";
                if (animator != null) animator.SetFloat("Speed", currentSpeed);
            }
            else
            {
                CurrentAnimationState = "Run";
                if (animator != null) animator.SetFloat("Speed", currentSpeed);
            }
        }
    }
}
