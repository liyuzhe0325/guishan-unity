using System;
using System.Collections.Generic;
using UnityEngine;
using Guishan.Box;
using Guishan.Shared;

namespace Guishan.Brain.Perception
{
    // =============================================================================
    // 模块定位：脑 / 规则③ 感知层（七层栈 · 信号传播）
    // 职责：地块级 GameSignal 注册/衰减/查询；为 Decision/GOAP 提供可感知事实输入。
    // 关联：规则②/事件 → SignalSystem → HybridPerceptionProvider / Evaluator → Decision。
    // 扩展：新可感知事件经 GameSignal 登记；勿把玩法域检测写成 View 直读私字段。
    // 红线：感知只读图/发信号，不 ApplyChange；DTO GameSignal/PerceptionSnapshot 不擅自改语义。
    // 文档：brain-rule-entry-directory §1 ③ · CONTRACT_SHORT（感知 DTO）
    // =============================================================================
    public class SignalSystem
    {
        private static SignalSystem instance;
        public static SignalSystem Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = new SignalSystem();
                }
                return instance;
            }
        }

        // 存储地块 ID 对应的活跃信号列表
        private readonly Dictionary<string, List<GameSignal>> activeSignals = new Dictionary<string, List<GameSignal>>();

        private SignalSystem() { }

        public void Clear()
        {
            activeSignals.Clear();
        }

        /// <summary>
        /// 获取地块内的所有活跃信号
        /// </summary>
        public List<GameSignal> GetSignalsAtLocation(string locId)
        {
            if (string.IsNullOrEmpty(locId)) return new List<GameSignal>();
            if (activeSignals.TryGetValue(locId, out var list))
            {
                return new List<GameSignal>(list);
            }
            return new List<GameSignal>();
        }

        /// <summary>
        /// 发射信号并根据风速、室内等物理屏障在大世界中向相邻地块传播扩散
        /// </summary>
        public void EmitSignal(IReadOnlyWorldGraph graph, GameSignal signal)
        {
            if (signal == null || string.IsNullOrEmpty(signal.LocationId)) return;

            // 1. 原地注册/堆叠信号
            AddOrStackSignal(signal.LocationId, signal);

            // 2. 如果强度足够，向相邻地块进行 BFS 物理扩散
            float baseDecayPerMeter = 1.0f; // 假设每米衰减 1 强度
            float defaultDistance = 10f; // 地块默认间距（10米）
            float baseDecay = baseDecayPerMeter * defaultDistance; // 默认地块间传播衰减 10f

            // 获取风场物理配置
            GraphNode worldState = graph.GetNode("world_state");
            float windForce = worldState != null ? worldState.GetNumericProp("wind_force", 0f) : 0f;
            float windAngle = worldState != null ? worldState.GetNumericProp("wind_angle", 0f) : 0f;

            // 队列 BFS
            Queue<(string currentLocId, float currentIntensity)> queue = new Queue<(string, float)>();
            HashSet<string> visited = new HashSet<string> { signal.LocationId };

            // 初始相邻地块入队
            var initialEdges = graph.GetOutEdges(signal.LocationId, "connected_to");
            foreach (var edge in initialEdges)
            {
                float decay = CalculatePropagationDecay(graph, signal.LocationId, edge.TargetId, signal.SignalType, baseDecay, windForce, windAngle);
                queue.Enqueue((edge.TargetId, signal.Intensity - decay));
            }

            while (queue.Count > 0)
            {
                var (currLocId, currIntensity) = queue.Dequeue();
                if (currIntensity <= 5f || visited.Contains(currLocId)) continue; // 强度低于 5f 视为完全消逝
                visited.Add(currLocId);

                // 物理阻断机制：室内声音隔音衰减 80%
                float actualIntensity = currIntensity;
                GraphNode locNode = graph.GetNode(currLocId);
                if (locNode != null && locNode.HasTag("indoor") && signal.SignalType == "sound")
                {
                    actualIntensity *= 0.2f;
                }

                if (actualIntensity <= 5f) continue;

                // 在目标地块生成信号克隆并注册/堆叠
                var propSignal = signal.CloneWithIntensity(currLocId, actualIntensity);
                AddOrStackSignal(currLocId, propSignal);

                // 继续向深层地块扩散
                var nextEdges = graph.GetOutEdges(currLocId, "connected_to");
                foreach (var edge in nextEdges)
                {
                    if (!visited.Contains(edge.TargetId))
                    {
                        float decay = CalculatePropagationDecay(graph, currLocId, edge.TargetId, signal.SignalType, baseDecay, windForce, windAngle);
                        queue.Enqueue((edge.TargetId, actualIntensity - decay));
                    }
                }
            }
        }

        /// <summary>
        /// 每个 time_tick_ke 驱动一次，信号寿命衰减，并计算毒瘴等气体信号随风向的位移漂移
        /// </summary>
        public void UpdateSignals(float elapsedKe)
        {
            WorldGraph graph = WorldGraphLocator.Active;
            GraphNode worldState = graph != null ? graph.GetNode("world_state") : null;
            float windForce = worldState != null ? worldState.GetNumericProp("wind_force", 0f) : 0f;
            float windAngle = worldState != null ? worldState.GetNumericProp("wind_angle", 0f) : 0f;

            List<string> keysToRemove = new List<string>();
            List<(string targetLocId, GameSignal signal)> driftedSignals = new List<(string, GameSignal)>();

            foreach (var kvp in activeSignals)
            {
                var list = kvp.Value;
                for (int i = list.Count - 1; i >= 0; i--)
                {
                    var sig = list[i];
                    sig.LifeTimeKe -= elapsedKe;

                    if (sig.LifeTimeKe <= 0f)
                    {
                        list.RemoveAt(i);
                        PerceptionPool.Release(sig); // 池化回收！
                        continue;
                    }

                    // 🌟 气体漂移物理 (Wind-Driven Drift)
                    if (graph != null && (sig.SignalType == "miasma" || sig.SignalType == "smell") && windForce > 1.0f)
                    {
                        GraphNode locNode = graph.GetNode(kvp.Key);
                        if (locNode != null && locNode.HasTag("outdoor"))
                        {
                            float driftChance = windForce * 0.15f; // 5级风 75% 概率漂移
                            if (UnityEngine.Random.value <= driftChance)
                            {
                                string bestNeighborId = FindMostDownwindNeighbor(graph, kvp.Key, windAngle);
                                if (!string.IsNullOrEmpty(bestNeighborId))
                                {
                                    float transferAmount = sig.Intensity * 0.5f;
                                    sig.Intensity -= transferAmount;

                                    // 从对象池获取信号
                                    GameSignal driftSig = PerceptionPool.GetSignal();
                                    driftSig.SignalId = sig.SignalId + "_drift_" + UnityEngine.Random.Range(100, 999);
                                    driftSig.EmitterId = sig.EmitterId;
                                    driftSig.LocationId = bestNeighborId;
                                    driftSig.SignalType = sig.SignalType;
                                    driftSig.Intensity = transferAmount;
                                    driftSig.ConditionNodeId = sig.ConditionNodeId;
                                    driftSig.LifeTimeKe = sig.LifeTimeKe;

                                    foreach (var payloadKvp in sig.Payload)
                                    {
                                        driftSig.Payload[payloadKvp.Key] = payloadKvp.Value;
                                    }

                                    driftedSignals.Add((bestNeighborId, driftSig));
                                    Debug.Log($"[Signal Drift] 风力漂移：类型 {sig.SignalType} 信号从地块 {kvp.Key} 随风漂移至 {bestNeighborId} (转移强度: {transferAmount})。");

                                    // 如果原信号强度已衰减极低，直接彻底移除
                                    if (sig.Intensity <= 5f)
                                    {
                                        list.RemoveAt(i);
                                        PerceptionPool.Release(sig);
                                    }
                                }
                            }
                        }
                    }
                }
                if (list.Count == 0)
                {
                    keysToRemove.Add(kvp.Key);
                }
            }

            // 将漂移产生的信号注册到系统中
            foreach (var item in driftedSignals)
            {
                AddOrStackSignal(item.targetLocId, item.signal);
            }

            foreach (var key in keysToRemove)
            {
                activeSignals.Remove(key);
            }
        }

        private string FindMostDownwindNeighbor(IReadOnlyWorldGraph graph, string locId, float windAngle)
        {
            var neighbors = graph.GetOutEdges(locId, "connected_to");
            if (neighbors.Count == 0) return null;

            GraphNode currentLocNode = graph.GetNode(locId);
            if (currentLocNode == null) return null;
            float srcX = currentLocNode.GetNumericProp("x", 0f);
            float srcY = currentLocNode.GetNumericProp("y", 0f);

            string bestNeighbor = null;
            float minDiff = 180f;

            foreach (var edge in neighbors)
            {
                GraphNode neighborNode = graph.GetNode(edge.TargetId);
                if (neighborNode == null) continue;

                float dstX = neighborNode.GetNumericProp("x", 0f);
                float dstY = neighborNode.GetNumericProp("y", 0f);

                float dx = dstX - srcX;
                float dy = dstY - srcY;
                float angleRad = Mathf.Atan2(dy, dx);
                float angleDeg = angleRad * Mathf.Rad2Deg;
                if (angleDeg < 0) angleDeg += 360f;

                float diff = Math.Abs(angleDeg - windAngle);
                if (diff > 180f) diff = 360f - diff;

                if (diff <= 60f && diff < minDiff) // 夹角差在 60 度以内且最接近顺风向
                {
                    minDiff = diff;
                    bestNeighbor = edge.TargetId;
                }
            }

            return bestNeighbor;
        }

        private void AddOrStackSignal(string locId, GameSignal signal)
        {
            if (!activeSignals.TryGetValue(locId, out var list))
            {
                list = new List<GameSignal>();
                activeSignals[locId] = list;
            }

            // 检查堆叠：相同发射源、相同类型的信号在同一个地块可堆叠合并
            GameSignal existing = list.Find(s => s.EmitterId == signal.EmitterId && s.SignalType == signal.SignalType);
            if (existing != null)
            {
                // 强度叠加
                existing.Intensity += signal.Intensity;
                // 寿命取最大值
                existing.LifeTimeKe = Math.Max(existing.LifeTimeKe, signal.LifeTimeKe);
            }
            else
            {
                list.Add(signal);
            }
        }

        private float CalculatePropagationDecay(IReadOnlyWorldGraph graph, string srcId, string dstId, string signalType, float baseDecay, float windForce, float windAngle)
        {
            float decay = baseDecay;

            // 声音传播受大风偏导影响
            if (signalType == "sound" && windForce > 0f)
            {
                GraphNode srcNode = graph.GetNode(srcId);
                GraphNode dstNode = graph.GetNode(dstId);

                if (srcNode != null && dstNode != null)
                {
                    float srcX = srcNode.GetNumericProp("x", 0f);
                    float srcY = srcNode.GetNumericProp("y", 0f);
                    float dstX = dstNode.GetNumericProp("x", 0f);
                    float dstY = dstNode.GetNumericProp("y", 0f);

                    // 计算传播向量角
                    float dx = dstX - srcX;
                    float dy = dstY - srcY;
                    float angleRad = Mathf.Atan2(dy, dx);
                    float angleDeg = angleRad * Mathf.Rad2Deg;
                    if (angleDeg < 0) angleDeg += 360f;

                    // 夹角差
                    float diff = Math.Abs(angleDeg - windAngle);
                    if (diff > 180f) diff = 360f - diff;

                    if (diff <= 45f)
                    {
                        // 顺风，传播顺畅，衰减减小 (随风力增加衰减越小)
                        float windReduction = Mathf.Clamp(windForce * 1.5f, 0f, baseDecay * 0.8f);
                        decay = Math.Max(1.0f, baseDecay - windReduction);
                    }
                    else if (diff >= 135f)
                    {
                        // 逆风，传播受阻，衰减增大
                        decay = baseDecay + (windForce * 2.0f);
                    }
                }
            }

            return decay;
        }
    }
}
