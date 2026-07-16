using System;
using System.Collections.Generic;
using UnityEngine;
using Guishan.Execution;

namespace Guishan.Brain.Translation
{
    // 见 SemanticTranslationManager 模块头（④ 下行转译）
    public class IntentCommand
    {
        public string CommandId;
        public string CommandType;
        public string ActorId;
        public string TargetEntityId;
        public Vector3 TargetPosition;
        public Dictionary<string, float> CommandParams = new Dictionary<string, float>();
        public int Priority;
        public string InterruptMode; // immediate, graceful
        public float Timeout;
        public string SourceRule;
    }

    public class CommandFeedback
    {
        public string CommandId;
        public string FeedbackType; // Completed, Failed, Interrupted
        public string ResultCode; // success, target_occupied, timeout, cannot_execute
        public string ErrorMessage;
    }

    public class DownwardTranslator
    {
        private List<ActionCommandMapping> commandMappings = new List<ActionCommandMapping>();

        // 脑层决策与反馈闭环的回调委托
        public event Action<CommandFeedback> OnCommandFeedback;

        // 模拟外部为 NPC 提供 ExecutionBuffer 的注册表 (ActorId -> ExecutionBuffer)
        private readonly Dictionary<string, ExecutionBuffer> executionBuffers = new Dictionary<string, ExecutionBuffer>();

        public void LoadMappings(List<ActionCommandMapping> mappings)
        {
            if (mappings != null)
            {
                commandMappings = mappings;
            }
        }

        public void RegisterExecutionBuffer(string actorId, ExecutionBuffer buffer)
        {
            if (string.IsNullOrEmpty(actorId) || buffer == null) return;
            executionBuffers[actorId] = buffer;
        }

        public void ReceiveIntent(IntentCommand cmd)
        {
            if (cmd == null) return;

            // 1. 基础验证
            if (string.IsNullOrEmpty(cmd.ActorId) || string.IsNullOrEmpty(cmd.CommandType))
            {
                SendFeedback(cmd.CommandId, "Failed", "cannot_execute", "Invalid command format");
                return;
            }

            // 2. 执行前提检查
            if (!CheckPreconditions(cmd, out string errCode, out string errMsg))
            {
                SendFeedback(cmd.CommandId, "Failed", errCode, errMsg);
                return;
            }

            // 3. 查询原子动作映射并执行策略选择 (Strategy Matcher)
            List<PhysicalActionConfig> selectedActions = ResolveActions(cmd);
            if (selectedActions == null || selectedActions.Count == 0)
            {
                SendFeedback(cmd.CommandId, "Failed", "cannot_execute", "No action strategy matched");
                return;
            }

            // 4. 解析物理命令序列并送入对应 NPC 的指令缓冲区
            if (executionBuffers.TryGetValue(cmd.ActorId, out var buffer))
            {
                if (cmd.InterruptMode == "immediate")
                {
                    buffer.Clear(); // 动作打断，清空缓冲区
                }

                foreach (var actionConfig in selectedActions)
                {
                    if (Enum.TryParse<ActionType>(actionConfig.type, out var actionType))
                    {
                        var physCmd = new PhysicsCommand
                        {
                            CommandId = cmd.CommandId,
                            Type = actionType,
                            TargetId = cmd.TargetEntityId,
                            Position = new Vector2(cmd.TargetPosition.x, cmd.TargetPosition.z)
                        };
                        buffer.Enqueue(physCmd);
                    }
                }

                // 派发成功开始反馈
                SendFeedback(cmd.CommandId, "Progress", "success", "Command pushed to buffer");
            }
            else
            {
                SendFeedback(cmd.CommandId, "Failed", "cannot_execute", $"No execution buffer registered for actor: {cmd.ActorId}");
            }
        }

        private bool CheckPreconditions(IntentCommand cmd, out string errorCode, out string errorMessage)
        {
            errorCode = "success";
            errorMessage = "";

            if (!string.IsNullOrEmpty(cmd.TargetEntityId))
            {
                // 查询上下文池中的目标实体
                var targetCtx = ContextPool.Instance.GetEntity(cmd.TargetEntityId);
                if (targetCtx == null)
                {
                    errorCode = "target_missing";
                    errorMessage = "Target entity not registered in ContextPool";
                    return false;
                }

                if (targetCtx.IsOccupied)
                {
                    errorCode = "target_occupied";
                    errorMessage = "Target entity is occupied";
                    return false;
                }
            }

            return true;
        }

        private List<PhysicalActionConfig> ResolveActions(IntentCommand cmd)
        {
            ActionCommandMapping matchedMapping = commandMappings.Find(c => c.command_type == cmd.CommandType);
            if (matchedMapping == null) return null;

            // 进行条件策略匹配 (Strategy Matcher)
            foreach (var strategy in matchedMapping.strategies)
            {
                if (EvaluateStrategyCondition(strategy.condition, cmd.TargetEntityId))
                {
                    return strategy.actions;
                }
            }

            // 兜底默认动作
            return matchedMapping.default_actions;
        }

        private bool EvaluateStrategyCondition(string condition, string targetId)
        {
            if (string.IsNullOrEmpty(condition) || condition.Trim() == "") return true;

            // 支持形式: target.tags.contains('xxx')
            if (condition.StartsWith("target.tags.contains"))
            {
                string tag = ExtractParenthesisQuoteVal(condition);
                var targetCtx = ContextPool.Instance.GetEntity(targetId);
                if (targetCtx != null)
                {
                    return targetCtx.Tags.Contains(tag);
                }
            }

            return false;
        }

        private string ExtractParenthesisQuoteVal(string str)
        {
            int start = str.IndexOf('\'');
            if (start == -1) start = str.IndexOf('"');
            int end = str.LastIndexOf('\'');
            if (end == -1) end = str.LastIndexOf('"');

            if (start != -1 && end != -1 && end > start)
            {
                return str.Substring(start + 1, end - start - 1);
            }
            return "";
        }

        private void SendFeedback(string commandId, string feedbackType, string code, string errorMsg)
        {
            var feedback = new CommandFeedback
            {
                CommandId = commandId,
                FeedbackType = feedbackType,
                ResultCode = code,
                ErrorMessage = errorMsg
            };
            OnCommandFeedback?.Invoke(feedback);
        }
    }
}
