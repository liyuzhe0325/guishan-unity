using System;
using System.Collections.Generic;
using UnityEngine;
using Guishan.Box;
using Guishan.Execution;
using Guishan.Shared;

namespace Guishan.Brain.Causality
{
    public class CausalEffectApplier
    {
        private static CausalEffectApplier _instance;
        public static CausalEffectApplier Instance => _instance ?? (_instance = new CausalEffectApplier());

        public class ApplyResult
        {
            public bool success;
            public string action_type;
            public List<string> errors = new List<string>();
        }

        private static void ApplyCausalChange(ExecutionContext ctx, string action, WorldChange change)
        {
            string markerId = ctx != null ? ctx.MarkerId : "";
            string source = string.IsNullOrWhiteSpace(markerId)
                ? $"causality.{action}"
                : $"causality.{action}.{markerId}";

            SystemEventDispatcher.ApplySystemChange(source, change, WorldGraphLocator.Active);
        }

        public ApplyResult ApplyEffect(CausalResponse resp, ExecutionContext ctx, GameEvent triggerEvent)
        {
            var res = new ApplyResult { success = true, action_type = resp.action };
            var p = resp.GetParams();

            try
            {
                // 解析动态 target，比如 "{trigger_target}"
                string targetId = resp.target;
                if (!string.IsNullOrEmpty(targetId) && targetId.Contains("{trigger_target}") && ctx.Variables.TryGetValue("trigger_target", out var targetVal))
                {
                    targetId = targetId.Replace("{trigger_target}", targetVal);
                }

                switch (resp.action.ToLower())
                {
                    case "update_entity_property":
                    case "update_world_state":
                        {
                            // 参数: property (strValue), change (numValue)
                            string prop = p.ContainsKey("property") ? p["property"].ToString() : "";
                            float change = p.ContainsKey("change") ? Convert.ToSingle(p["change"]) : 0f;

                            string realNodeId = (resp.action.ToLower() == "update_world_state") ? "world_state" : targetId;
                            var node = WorldGraphLocator.Active.GetNode(realNodeId);
                            if (node == null)
                            {
                                res.success = false;
                                res.errors.Add($"找不到目标写入属性节点: {realNodeId}");
                                break;
                            }

                            float curVal = node.GetNumericProp(prop);
                            ApplyCausalChange(ctx, resp.action, new WorldChange
                            {
                                Type = ChangeType.ModifyNumericProp,
                                NodeId = realNodeId,
                                Key = prop,
                                FloatValue = curVal + change
                            });
                        }
                        break;

                    case "spawn_entity":
                        {
                            // 参数: template_id (string), x, y
                            string templateId = p.ContainsKey("template_id") ? p["template_id"].ToString() : "";
                            ApplyCausalChange(ctx, resp.action, new WorldChange
                            {
                                Type = ChangeType.AddNode,
                                NodeId = targetId,
                                NodeType = "Object",
                                Category = "object"
                            });
                            // 附加 tag
                            ApplyCausalChange(ctx, resp.action, new WorldChange
                            {
                                Type = ChangeType.AddTag,
                                NodeId = targetId,
                                Tag = templateId
                            });
                        }
                        break;

                    case "despawn_entity":
                        {
                            ApplyCausalChange(ctx, resp.action, new WorldChange
                            {
                                Type = ChangeType.RemoveNode,
                                NodeId = targetId
                            });
                        }
                        break;

                    case "inject_goal":
                        {
                            // 创伤蓄力池路由优化：不篡改执行缓存，注入内疚心魔蓄力
                            // 参数: goal_type (string), tension_boost (float)
                            float tensionBoost = p.ContainsKey("tension_boost") ? Convert.ToSingle(p["tension_boost"]) : 30f;
                            var node = WorldGraphLocator.Active.GetNode(targetId);
                            if (node != null)
                            {
                                float curTension = node.GetNumericProp("tension");
                                ApplyCausalChange(ctx, resp.action, new WorldChange
                                {
                                    Type = ChangeType.ModifyNumericProp,
                                    NodeId = targetId,
                                    Key = "tension",
                                    FloatValue = curTension + tensionBoost
                                });

                                // 注入 trauma_flashback 因果标记边，代表触发幸存者内疚回忆
                                ApplyCausalChange(ctx, resp.action, new WorldChange
                                {
                                    Type = ChangeType.AddEdge,
                                    SourceId = targetId,
                                    TargetId = "world_state",
                                    Relation = "trauma_flashback",
                                    EdgeCategory = "trauma_flashback"
                                });
                            }
                            else
                            {
                                res.success = false;
                                res.errors.Add($"动机注入找不到 NPC 节点: {targetId}");
                            }
                        }
                        break;

                    case "trigger_event":
                        {
                            // 触发衍生连发事件，并注入同位素 marker_id 标记完成级联追踪！
                            string evType = p.ContainsKey("event_type") ? p["event_type"].ToString() : "";
                            var newEvt = new GameEvent(evType, targetId);
                            newEvt.Parameters["marker_id"] = ctx.MarkerId; // 强制遗传继承同位素标记
                            newEvt.Parameters["source"] = "causality_director";

                            EventHub.Instance.Dispatch(newEvt);
                        }
                        break;

                    case "modify_relationship":
                        {
                            // 修改人际关系
                            // 参数: relation_type (string), change (float)
                            string relType = p.ContainsKey("relationship_type") ? p["relationship_type"].ToString() : "friendship";
                            float change = p.ContainsKey("change") ? Convert.ToSingle(p["change"]) : 0f;
                            string sourceNpc = targetId;
                            string destTarget = p.ContainsKey("destination") ? p["destination"].ToString() : "";

                            // 直接加增关系节点数值
                            ApplyCausalChange(ctx, resp.action, new WorldChange
                            {
                                Type = ChangeType.ModifyNumericProp,
                                NodeId = sourceNpc,
                                Key = relType + "_" + destTarget,
                                FloatValue = change
                            });
                        }
                        break;

                    case "add_memory":
                        {
                            // 增加记忆碎片
                            string memText = p.ContainsKey("memory_text") ? p["memory_text"].ToString() : "";
                            ApplyCausalChange(ctx, resp.action, new WorldChange
                            {
                                Type = ChangeType.ModifyStringProp,
                                NodeId = targetId,
                                Key = "memory_flash",
                                StringValue = memText
                            });
                        }
                        break;

                    case "play_narrative":
                        {
                            string text = p.ContainsKey("narrative_text") ? p["narrative_text"].ToString() : "";
                            Debug.Log($"🎬 [剧情表现: {ctx.MarkerId}] NPC [{targetId}] 头顶冒出气泡独白: \"{text}\"");
                        }
                        break;

                    case "log_message":
                        {
                            string msg = p.ContainsKey("message") ? p["message"].ToString() : "";
                            Debug.Log($"[因果系统日志: {ctx.MarkerId}] {msg}");
                        }
                        break;

                    default:
                        res.success = false;
                        res.errors.Add($"未识别的效果应用动作类型: {resp.action}");
                        break;
                }
            }
            catch (Exception ex)
            {
                res.success = false;
                res.errors.Add($"应用效果发生异常: {ex.Message}\n{ex.StackTrace}");
            }

            return res;
        }
    }
}
