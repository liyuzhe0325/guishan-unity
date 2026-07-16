using UnityEngine;

namespace Guishan.Execution
{
    public enum InterruptPriority
    {
        L0_Damage = 0,      // 伤害打断 (受击硬直) - 最高优先级
        L1_Threat = 1,      // 威胁响应 (警戒拉回)
        L2_Sound = 2,       // 听觉打断 (转向警惕)
        L3_Normal = 3       // 常规状态 - 最低优先级
    }

    /// <summary>
    /// 紧急打断响应通道
    /// 基于优先级（L0 > L1 > L2 > L3）进行动作强制截断、速度清零与动画重置
    /// </summary>
    public class EmergencyChannel
    {
        private readonly MotionController motionController;
        private readonly ExecutionBuffer executionBuffer;

        public InterruptPriority CurrentState { get; private set; } = InterruptPriority.L3_Normal; // 默认常规状态

        public EmergencyChannel(MotionController motion, ExecutionBuffer buffer)
        {
            this.motionController = motion;
            this.executionBuffer = buffer;
        }

        /// <summary>
        /// 请求一次紧急打断响应，若请求的优先级值小于当前状态值（即优先级高于当前），打断生效
        /// </summary>
        public bool RequestInterrupt(InterruptPriority requestedPriority)
        {
            // 数值越小代表优先级越高 (L0_Damage = 0 是最高优先级)。
            // 只有当 requestedPriority < CurrentState 时，打断才会发生！
            if (requestedPriority < CurrentState)
            {
                Debug.Log($"[EmergencyChannel] 紧急打断生效！由 {CurrentState} 打断切换为 {requestedPriority}。");

                // 1. 物理速度清零
                if (motionController != null)
                {
                    motionController.EmergencyStop();
                }

                // 2. 清空指令队列，挂起当前行为
                if (executionBuffer != null)
                {
                    executionBuffer.Clear();
                }

                // 3. 更新当前紧急打断状态
                CurrentState = requestedPriority;
                return true;
            }

            Debug.Log($"[EmergencyChannel] 打断请求被拒绝：请求 {requestedPriority} 优先级低于当前 {CurrentState}。");
            return false;
        }

        /// <summary>
        /// 动作恢复，解除打断锁定状态，恢复常规
        /// </summary>
        public void ResetToNormal()
        {
            CurrentState = InterruptPriority.L3_Normal;
        }
    }
}
