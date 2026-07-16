using System;
using UnityEngine;

namespace Guishan.Execution
{
    public static class InterruptManager
    {
        public static void Interrupt(IActionProcess process, InterruptReason reason)
        {
            if (process == null || reason == null) return;

            Debug.Log($"[InterruptManager] Interrupting process {process.ActionId} ({process.TraceId}) due to {reason.Code} from {reason.Source}. Priority: {reason.Priority}");

            // C-13: Interrupt 必须传递 InterruptReason
            process.Interrupt(reason);

            // C-14: InterruptManager 不直接发送失败报告，失败报告由 ActionScheduler 统一发送
            // (在 ActionScheduler.Tick 轮询中检查到 IsComplete 后会自动调用 FinalizeProcess 发送 ReportActionFailed)
        }

        // C-15: L0 打断必须中断所有 active process 并重置调度器
        public static void InterruptAll(InterruptReason reason)
        {
            if (reason == null) return;

            Debug.LogWarning($"[InterruptManager] L0 HARD INTERRUPT ALL triggered: {reason.Code}. Resetting scheduler.");

            ActionScheduler.Instance.CancelAllActiveProcesses(reason);
        }
    }
}
