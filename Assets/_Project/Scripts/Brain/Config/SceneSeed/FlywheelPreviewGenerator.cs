using System;
using System.Collections.Generic;
using System.Text;
using Guishan.View.PrefabBinding;

namespace Guishan.Brain.SceneSeed
{
    public static class FlywheelPreviewGenerator
    {
        public static string GeneratePreview(SceneSeedAsset asset, ValidationReport result)
        {
            var sb = new StringBuilder();

            // 标题与基本信息
            sb.AppendLine($"# 🎬 场景预览报告: {asset.scene_id ?? "未命名场景"}");
            sb.AppendLine($"- **版本**: {asset.schema_version ?? "1.0"}");
            sb.AppendLine($"- **种子值**: {asset.seed_value}");
            sb.AppendLine($"- **节点总数**: {asset.nodes?.Count ?? 0}");
            sb.AppendLine($"- **连边总数**: {asset.edges?.Count ?? 0}");
            sb.AppendLine();

            // 1. 场景快照
            sb.AppendLine("## 📊 场景实体快照 (Scene Entity Snapshot)");
            var expandedNodes = SceneSeedValidator.ExpandNodes(asset);
            if (expandedNodes.Count > 0)
            {
                foreach (var node in expandedNodes.Values)
                {
                    sb.AppendLine($"### 📦 {node.node_id} (类型: {node.node_type})");
                    sb.AppendLine($"- **位置**: ({node.position.x}, {node.position.y}, {node.position.z})");
                    if (node.tags.Count > 0)
                    {
                        sb.AppendLine($"- **标签**: {string.Join(", ", node.tags)}");
                    }
                    if (node.numeric_props.Count > 0)
                    {
                        sb.AppendLine("- **数值属性**:");
                        foreach (var prop in node.numeric_props)
                        {
                            sb.AppendLine($"  - `{prop.Key}`: {prop.Value}");
                        }
                    }
                    if (node.string_props.Count > 0)
                    {
                        sb.AppendLine("- **文本属性**:");
                        foreach (var prop in node.string_props)
                        {
                            sb.AppendLine($"  - `{prop.Key}`: \"{prop.Value}\"");
                        }
                    }
                    if (!string.IsNullOrEmpty(node.prefab_id))
                    {
                        string path = PrefabRegistry.TryResolve(node.prefab_id, out var resolvedPath) ? resolvedPath : "未绑定或无法解析";
                        sb.AppendLine($"- **预制体绑定**: {node.prefab_id} ({path})");
                    }
                    sb.AppendLine();
                }
            }
            else
            {
                sb.AppendLine("*无定义实体*");
                sb.AppendLine();
            }

            // 2. 能力摘要
            sb.AppendLine("## 🔑 实体能力摘要 (Object Capabilities)");
            bool hasCapabilities = false;
            foreach (var node in expandedNodes.Values)
            {
                var caps = new List<string>();
                foreach (var tag in node.tags)
                {
                    if (tag.StartsWith("tag_"))
                    {
                        caps.Add(tag);
                    }
                }
                if (caps.Count > 0)
                {
                    sb.AppendLine($"- **{node.node_id}** 具备能力: {string.Join(", ", caps)}");
                    hasCapabilities = true;
                }
            }
            if (!hasCapabilities)
            {
                sb.AppendLine("*无具备 tag_* 能力的实体*");
            }
            sb.AppendLine();

            // 3. 可能交互
            sb.AppendLine("## 🤝 可能的物理/玩法交互 (Potential Interactions)");
            // 基于 Object Capability Contract 简单推测可能动作
            foreach (var node in expandedNodes.Values)
            {
                if (node.tags.Contains("tag_food") || node.tags.Contains("tag_consumable"))
                {
                    sb.AppendLine($"- [食用/消耗] 任何村民角色都可以消耗 **{node.node_id}** 获得营养。");
                }
                if (node.tags.Contains("tag_bed"))
                {
                    sb.AppendLine($"- [睡眠/避寒] 任何村民角色都可以躺在 **{node.node_id}** 上恢复精力与温度。");
                }
                if (node.tags.Contains("tag_pickable"))
                {
                    sb.AppendLine($"- [拾取/携带] 村民或玩家可以把 **{node.node_id}** 放入背包。");
                }
                if (node.tags.Contains("tag_structure"))
                {
                    sb.AppendLine($"- [庇护/防风] **{node.node_id}** 作为建筑结构提供室内温度加成与阻隔风力。");
                }
            }
            sb.AppendLine();

            // 4. 错误/警告列表
            sb.AppendLine("## ⚠️ 校验问题与诊断列表");
            if (result.issues.Count == 0)
            {
                sb.AppendLine("✨ *完美！没有检测到任何错误或警告。*");
            }
            else
            {
                var errors = result.issues.FindAll(i => i.is_error);
                var warnings = result.issues.FindAll(i => !i.is_error);

                if (errors.Count > 0)
                {
                    sb.AppendLine("### 🛑 错误列表 (Errors):");
                    foreach (var err in errors)
                    {
                        sb.AppendLine($"- ❌ [{err.code}] {err.message}");
                    }
                }
                if (warnings.Count > 0)
                {
                    sb.AppendLine("### ⚠️ 警告列表 (Warnings):");
                    foreach (var warn in warnings)
                    {
                        sb.AppendLine($"- ⚠️ [{warn.code}] {warn.message}");
                    }
                }
            }
            sb.AppendLine();

            // 5. 是否允许进入装填
            sb.AppendLine("## 🏁 装填结论 (Loader Conclusion)");
            if (result.is_valid)
            {
                sb.AppendLine("> **🟢 允许进入装填**：该 SceneSeed 配置通过了所有安全边界校验。");
            }
            else
            {
                sb.AppendLine("> **🔴 禁止装填**：该 SceneSeed 存在关键错误，系统已锁死装填入口。");
            }

            return sb.ToString();
        }
    }
}
