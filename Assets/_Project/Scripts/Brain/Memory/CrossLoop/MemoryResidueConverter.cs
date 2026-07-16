using System.Collections.Generic;
using UnityEngine;
using Guishan.Box;
using Guishan.Shared;

namespace Guishan.Brain.Memory
{
    // 见 MemoryProvider 模块头（⑥ 轮回残余蒸馏 · 跨 Loop 专用）
    public static class MemoryResidueConverter
    {
        public static void ProcessLoopReset(WorldGraph graph)
        {
            if (graph == null) return;

            // 查询所有的记忆节点
            List<GraphNode> memoryNodes = graph.QueryNodesByTag("memory");
            List<WorldChange> changes = new List<WorldChange>();

            foreach (var node in memoryNodes)
            {
                float strength = node.GetNumericProp("strength", 1.0f);

                if (strength >= 0.8f)
                {
                    // 1. 高保真残余 (High Fidelity Residue)
                    // 强度折算 50%
                    changes.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = node.Id, Key = "strength", FloatValue = strength * 0.5f });
                    changes.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = node.Id, Key = "is_residue", FloatValue = 1.0f });
                    changes.Add(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = node.Id, Key = "residue_quality", StringValue = "high" });
                }
                else if (strength >= 0.5f)
                {
                    // 2. 低保真残余 (Low Fidelity Residue)
                    // 强度折算 30%，清除上下文 Details 和普通分类 tags，只留情绪
                    changes.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = node.Id, Key = "strength", FloatValue = strength * 0.3f });
                    changes.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = node.Id, Key = "is_residue", FloatValue = 1.0f });
                    changes.Add(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = node.Id, Key = "residue_quality", StringValue = "low" });

                    // 清理 Details 上下文
                    changes.Add(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = node.Id, Key = "context", StringValue = "" });
                    changes.Add(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = node.Id, Key = "tags", StringValue = "" });
                }
                else if (strength >= 0.3f)
                {
                    // 3. 记忆碎片 (Fragment)
                    // 强度折算 15%，清除除最强情绪外的所有情绪，清除 Details & Tags
                    changes.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = node.Id, Key = "strength", FloatValue = strength * 0.15f });
                    changes.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = node.Id, Key = "is_residue", FloatValue = 1.0f });
                    changes.Add(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = node.Id, Key = "residue_quality", StringValue = "fragment" });

                    changes.Add(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = node.Id, Key = "context", StringValue = "" });
                    changes.Add(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = node.Id, Key = "tags", StringValue = "" });

                    // 寻找最强情绪标签
                    string maxEmotionKey = null;
                    float maxEmotionVal = -1f;
                    List<string> allEmotionKeys = new List<string>();

                    foreach (var key in node.GetAllNumericPropKeys())
                    {
                        if (key.StartsWith("emotion_"))
                        {
                            allEmotionKeys.Add(key);
                            float val = node.GetNumericProp(key);
                            if (val > maxEmotionVal)
                            {
                                maxEmotionVal = val;
                                maxEmotionKey = key;
                            }
                        }
                    }

                    // 仅保留最强那个情绪，其余情绪清理为 0
                    foreach (var emoKey in allEmotionKeys)
                    {
                        if (emoKey != maxEmotionKey)
                        {
                            changes.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = node.Id, Key = emoKey, FloatValue = 0f });
                        }
                        else
                        {
                            // 最强情绪按比例折算
                            changes.Add(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = node.Id, Key = emoKey, FloatValue = maxEmotionVal * 0.5f });
                        }
                    }
                }
                else
                {
                    // 4. 完全淡忘消解
                    changes.Add(new WorldChange { Type = ChangeType.RemoveNode, NodeId = node.Id });
                }
            }

            // 应用降级转换
            foreach (var change in changes)
            {
                graph.ApplyChange(change);
            }
        }
    }
}
