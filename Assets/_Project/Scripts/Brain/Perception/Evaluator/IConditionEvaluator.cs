using System.Collections.Generic;
using Guishan.Box;
using Guishan.Shared;

namespace Guishan.Brain.Perception
{
    /// <summary>
    /// 条件评估器接口
    /// </summary>
    public interface IConditionEvaluator
    {
        string ConditionType { get; }

        /// <summary>
        /// 评估该条件节点在当前快照和目标节点下是否满足
        /// </summary>
        bool Evaluate(IReadOnlyWorldGraph graph, GraphNode conditionNode, PerceptionSnapshot perceiverSnapshot, GraphNode targetNode);
    }

    /// <summary>
    /// 条件评估器注册中心与评估分发引擎
    /// </summary>
    public static class ConditionEvaluatorFactory
    {
        private static readonly Dictionary<string, IConditionEvaluator> evaluators = new Dictionary<string, IConditionEvaluator>();

        static ConditionEvaluatorFactory()
        {
            Register(new TimeEvaluator());
            Register(new LocationEvaluator());
            Register(new StateEvaluator());
        }

        public static void Register(IConditionEvaluator evaluator)
        {
            if (evaluator != null)
            {
                evaluators[evaluator.ConditionType.ToLower()] = evaluator;
            }
        }

        public static IConditionEvaluator Get(string conditionType)
        {
            if (string.IsNullOrEmpty(conditionType)) return null;
            evaluators.TryGetValue(conditionType.ToLower(), out var evaluator);
            return evaluator;
        }

        /// <summary>
        /// 递归树状条件判定引擎。支持 AND/OR 任意深度嵌套。
        /// 通过一条 perceivable_when 边连接条件节点链。
        /// </summary>
        public static bool EvaluateCondition(IReadOnlyWorldGraph graph, string condNodeId, PerceptionSnapshot snapshot, GraphNode targetNode)
        {
            if (string.IsNullOrEmpty(condNodeId) || !graph.NodeExists(condNodeId)) return true;

            GraphNode condNode = graph.GetNode(condNodeId);
            string op = condNode.GetStringProp("operator", "AND");

            // 获取该条件指向的子条件边
            var childEdges = graph.GetOutEdges(condNodeId, "perceivable_when");

            if (childEdges.Count > 0)
            {
                if (op.ToUpper() == "OR")
                {
                    foreach (var edge in childEdges)
                    {
                        if (EvaluateCondition(graph, edge.TargetId, snapshot, targetNode)) return true;
                    }
                    return false;
                }
                else // AND
                {
                    foreach (var edge in childEdges)
                    {
                        if (!EvaluateCondition(graph, edge.TargetId, snapshot, targetNode)) return false;
                    }
                }
            }

            // 评估当前节点的叶子条件属性
            string condType = condNode.GetStringProp("cond_type", null);
            if (!string.IsNullOrEmpty(condType))
            {
                var evaluator = Get(condType);
                if (evaluator != null)
                {
                    return evaluator.Evaluate(graph, condNode, snapshot, targetNode);
                }
            }

            return true;
        }
    }
}
