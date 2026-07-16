using System.Text;
using System.Collections.Generic;
using Guishan.Brain.Trace.Core;

namespace Guishan.Brain.Trace.Debug
{
    /// <summary>
    /// 可视化辅助面板 (导出因果树与扭曲对比图 ASCII)
    /// </summary>
    public static class TraceVisualizer
    {
        public static string ExportTraceTree(List<IsotopeMarker> markers)
        {
            var sb = new StringBuilder();
            sb.AppendLine("=== 同位素标记因果流向树 (ASCII Trace Tree) ===");

            // 1. 提取根节点 (Parent = 0)
            List<IsotopeMarker> roots = markers.FindAll(m => m.ParentMarkerId == 0UL);
            foreach (var root in roots)
            {
                RenderNode(root, markers, 0, sb);
            }

            return sb.ToString();
        }

        private static void RenderNode(IsotopeMarker node, List<IsotopeMarker> all, int indent, StringBuilder sb)
        {
            string prefix = new string(' ', indent * 4) + "└── ";
            string contamStr = node.IsContaminated ? " [⚠ 心魔认知扭曲变异]" : "";

            sb.AppendLine($"{prefix}M-{node.MarkerId} (Type:{node.IntentType}, PhaseIndex:{node.BranchIndex}){contamStr} -> \"{node.SourceExplanation}\"");

            if (node.IsContaminated)
            {
                string indentSpace = new string(' ', (indent + 1) * 4);
                sb.AppendLine($"{indentSpace}├── [客观事实]: {node.ObjectiveDetail}");
                sb.AppendLine($"{indentSpace}└── [主观错觉]: {node.SubjectiveDetail}");
            }

            // 寻找子节点并递归渲染
            List<IsotopeMarker> children = all.FindAll(m => m.ParentMarkerId == node.MarkerId);
            foreach (var child in children)
            {
                RenderNode(child, all, indent + 1, sb);
            }
        }
    }
}
