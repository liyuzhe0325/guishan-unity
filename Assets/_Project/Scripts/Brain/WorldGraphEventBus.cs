using System;
using System.Collections.Generic;
using UnityEngine;
using Guishan.Box;

namespace Guishan.Brain
{
    // ===================================================================
    // 【箱层重构】WorldGraph 响应式 Pub/Sub 事件订阅扩展
    //
    // 解决痛点：原先脑层（如 DecisionManager）在每次评估时通过
    // GetNumericProp("has_tool_pickaxe") 盲目拉取图数据库属性，
    // 如果玩家这帧突然砸毁了镐子，脑层在当前帧甚至数帧内
    // 仍以"我有镐子"的过期状态做出错误决策，引发行为穿帮。
    //
    // 新设计：在 WorldGraph 的 ApplyChange 完成后，
    // 通过 WorldGraphEventBus 向订阅者实时推送 PropertyChanged 与
    // EdgeChanged 通知，脑层管理器在 RegisterNPC 时订阅关心的属性，
    // 数据变更时瞬时拉齐本地缓存，实现响应式单向事实一致性绑定。
    //
    // 注意：本类不包含任何物理计算，仅作事件总线桥接。
    // ===================================================================

    /// <summary>
    /// 图属性变更通知数据包
    /// </summary>
    public struct GraphPropertyChangedEvent
    {
        public string NodeId;
        public string PropertyKey;
        public float NumericValue;
        public string StringValue;
        public bool IsNumeric;
    }

    /// <summary>
    /// 图拓扑边变更通知数据包
    /// </summary>
    public struct GraphEdgeChangedEvent
    {
        public string FromNodeId;
        public string ToNodeId;
        public string EdgeType;
        public bool Added; // true = 新增边, false = 删除边
    }

    /// <summary>
    /// WorldGraph 响应式 Pub/Sub 事件总线
    /// （注意：WorldGraph.ApplyChange 执行完毕后，需在末尾调用本总线的 Dispatch 方法）
    /// </summary>
    public static class WorldGraphEventBus
    {
        // ---------------------------------------------------------------
        // ▶ 属性变更通知（节点属性修改时触发）
        // 订阅格式：按 "nodeId::propertyKey" 精确订阅，或 "*::propertyKey" 通配节点
        // ---------------------------------------------------------------
        private static readonly Dictionary<string, List<Action<GraphPropertyChangedEvent>>> propertyListeners
            = new Dictionary<string, List<Action<GraphPropertyChangedEvent>>>();

        // ---------------------------------------------------------------
        // ▶ 边拓扑变更通知（新增/删除边时触发）
        // ---------------------------------------------------------------
        private static readonly Dictionary<string, List<Action<GraphEdgeChangedEvent>>> edgeListeners
            = new Dictionary<string, List<Action<GraphEdgeChangedEvent>>>();

        // ---------------------------------------------------------------
        // ▶ 订阅接口
        // ---------------------------------------------------------------

        /// <summary>
        /// 订阅特定节点的属性变更通知
        /// </summary>
        /// <param name="nodeId">节点 ID（传 "*" 代表监听所有节点）</param>
        /// <param name="propertyKey">属性 Key（传 "*" 代表监听所有属性）</param>
        public static void Subscribe(string nodeId, string propertyKey, Action<GraphPropertyChangedEvent> callback)
        {
            string key = $"{nodeId}::{propertyKey}";
            if (!propertyListeners.ContainsKey(key))
                propertyListeners[key] = new List<Action<GraphPropertyChangedEvent>>();
            propertyListeners[key].Add(callback);
        }

        public static void Unsubscribe(string nodeId, string propertyKey, Action<GraphPropertyChangedEvent> callback)
        {
            string key = $"{nodeId}::{propertyKey}";
            if (propertyListeners.TryGetValue(key, out var list))
                list.Remove(callback);
        }

        /// <summary>
        /// 订阅边拓扑变更通知
        /// </summary>
        public static void SubscribeEdge(string edgeType, Action<GraphEdgeChangedEvent> callback)
        {
            if (!edgeListeners.ContainsKey(edgeType))
                edgeListeners[edgeType] = new List<Action<GraphEdgeChangedEvent>>();
            edgeListeners[edgeType].Add(callback);
        }

        public static void UnsubscribeEdge(string edgeType, Action<GraphEdgeChangedEvent> callback)
        {
            if (edgeListeners.TryGetValue(edgeType, out var list))
                list.Remove(callback);
        }

        // ---------------------------------------------------------------
        // ▶ 分发接口（由 WorldGraph.ApplyChange 在写入完成后调用）
        // ---------------------------------------------------------------

        public static void DispatchPropertyChanged(string nodeId, string propertyKey, float numericVal, string stringVal, bool isNumeric)
        {
            var evt = new GraphPropertyChangedEvent
            {
                NodeId = nodeId,
                PropertyKey = propertyKey,
                NumericValue = numericVal,
                StringValue = stringVal,
                IsNumeric = isNumeric
            };

            // 精确匹配
            TryDispatchProperty($"{nodeId}::{propertyKey}", evt);
            // 通配节点匹配
            TryDispatchProperty($"*::{propertyKey}", evt);
            // 通配全部匹配
            TryDispatchProperty("*::*", evt);
        }

        public static void DispatchEdgeChanged(string fromNode, string toNode, string edgeType, bool added)
        {
            var evt = new GraphEdgeChangedEvent
            {
                FromNodeId = fromNode,
                ToNodeId = toNode,
                EdgeType = edgeType,
                Added = added
            };

            if (edgeListeners.TryGetValue(edgeType, out var list))
            {
                for (int i = 0; i < list.Count; i++)
                {
                    try { list[i](evt); }
                    catch (Exception ex)
                    {
                        Debug.LogError($"[WorldGraphEventBus] 边变更通知异常 ({edgeType}): {ex.Message}");
                    }
                }
            }
        }

        private static void TryDispatchProperty(string key, GraphPropertyChangedEvent evt)
        {
            if (!propertyListeners.TryGetValue(key, out var list)) return;
            for (int i = 0; i < list.Count; i++)
            {
                try { list[i](evt); }
                catch (Exception ex)
                {
                    Debug.LogError($"[WorldGraphEventBus] 属性变更通知异常 ({key}): {ex.Message}");
                }
            }
        }

        public static void Clear()
        {
            propertyListeners.Clear();
            edgeListeners.Clear();
        }
    }
}
