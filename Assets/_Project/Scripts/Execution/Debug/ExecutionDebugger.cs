using System.Text;
using UnityEngine;

namespace Guishan.Execution
{
    /// <summary>
    /// 执行层明细诊断调试工具
    /// </summary>
    public static class ExecutionDebugger
    {
        public static string GenerateDiagnosticReport(
            string npcId,
            ActionData activeAction,
            PathResult activePath,
            MotionController motion,
            EmergencyChannel emergency,
            string details = "")
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine($"=== NPC {npcId} 执行层诊断明细 ===");

            // 动作选择
            if (activeAction != null)
            {
                sb.AppendLine($"- 活跃动作: {activeAction.ActionId} (类型: {activeAction.Type})");
                sb.AppendLine($"  目标: {activeAction.TargetId}, 基础分: {activeAction.BaseScore}, 结算分: {activeAction.FinalScore:F2}");
                sb.AppendLine($"  选择原因: {activeAction.SelectedReason}");
            }
            else
            {
                sb.AppendLine("- 活跃动作: [NONE]");
            }

            // 寻路路点
            if (activePath != null)
            {
                sb.AppendLine($"- 路径规划: 总路点数 {activePath.Waypoints.Count}, 经过地块数: {activePath.TraversedLocationIds.Count}");
                sb.AppendLine($"  当前路点索引: {activePath.CurrentIndex}/{activePath.Waypoints.Count} (已完成: {activePath.IsFinished})");
                if (!activePath.IsFinished)
                {
                    sb.AppendLine($"  当前目标点坐标: {activePath.CurrentTarget}");
                }
            }

            // 物理运动
            if (motion != null)
            {
                sb.AppendLine($"- 物理运动: 当前速度向量: {motion.CurrentVelocity} (速率: {motion.CurrentVelocity.magnitude:F2})");
            }

            // 紧急通道
            if (emergency != null)
            {
                sb.AppendLine($"- 紧急通道打断状态: {emergency.CurrentState}");
            }

            if (!string.IsNullOrEmpty(details))
            {
                sb.AppendLine($"- 额外详情: {details}");
            }

            return sb.ToString();
        }
    }
}
