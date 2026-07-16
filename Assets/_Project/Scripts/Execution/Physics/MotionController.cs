using UnityEngine;

namespace Guishan.Execution
{
    /// <summary>
    /// 物理运动控制器
    /// 包含 Smooth-Step 速度曲线加速/减速规划、目标超前预测及紧急停止控制
    /// </summary>
    public class MotionController
    {
        private readonly PhysicsConfig config;

        public Vector2 CurrentVelocity { get; set; } = Vector2.zero;
        public float CurrentAngularVelocity { get; set; } = 0f;

        public MotionController(PhysicsConfig config)
        {
            this.config = config ?? new PhysicsConfig();
        }

        /// <summary>
        /// 平滑步进（Smooth-Step）更新物理位置和速度
        /// </summary>
        public Vector2 UpdateMovement(Vector2 currentPos, Vector2 targetPos, float deltaTime, float speedMultiplier = 1.0f)
        {
            Vector2 toTarget = targetPos - currentPos;
            float distance = toTarget.magnitude;

            if (distance < 0.05f)
            {
                CurrentVelocity = Vector2.zero;
                return currentPos;
            }

            Vector2 dir = toTarget.normalized;
            float maxSpeed = config.MaxSpeed * speedMultiplier;

            // 1. 速度停靠曲线规划 (逼近 1.5 米半径内时开始平滑减速)
            float targetSpeed = maxSpeed;
            float decelRadius = 1.5f;
            if (distance < decelRadius)
            {
                float ratio = distance / decelRadius;
                targetSpeed = maxSpeed * ratio; // 线性平滑降速
            }

            // 2. 利用加速度/减速度物理逼近目标速度
            float currentSpeed = CurrentVelocity.magnitude;
            float accelRate = (targetSpeed > currentSpeed) ? config.Acceleration : config.Deceleration;

            float newSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, accelRate * deltaTime);
            CurrentVelocity = dir * newSpeed;

            // 3. 计算位移并返回新位置
            return currentPos + CurrentVelocity * deltaTime;
        }

        /// <summary>
        /// 目标未来位置预测 (防呆，避免追影子)
        /// </summary>
        public Vector2 PredictTargetPosition(Vector2 targetPos, Vector2 targetVelocity, float predictionTime = 0.5f)
        {
            return targetPos + targetVelocity * predictionTime;
        }

        /// <summary>
        /// 独立于主循环的紧急停止通道，直接对物理执行清零
        /// </summary>
        public void EmergencyStop()
        {
            CurrentVelocity = Vector2.zero;
            CurrentAngularVelocity = 0f;
        }
    }
}
