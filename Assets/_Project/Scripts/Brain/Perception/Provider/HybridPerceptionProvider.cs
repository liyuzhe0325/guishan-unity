using System.Collections.Generic;
using Guishan.Box;
using Guishan.Shared;
using Guishan.Brain.Memory;

namespace Guishan.Brain.Perception
{
    // 见 SignalSystem 模块头（③ 感知提供者）
    public class HybridPerceptionProvider : IPerceptionProvider
    {
        private readonly PerceptionCache perceptionCache = new PerceptionCache();
        private readonly MemoryProvider memoryProvider = new MemoryProvider();

        public void ClearCache()
        {
            perceptionCache.Clear();
        }

        public PerceptionResult GetPerception(string npcId)
        {
            return GetPerceptionInternal(WorldGraphLocator.Active, npcId, false);
        }

        public List<GraphNode> GetThreats(string npcId)
        {
            return GetPerception(npcId).Threats;
        }

        public List<GameSignal> GetClues(string npcId)
        {
            return GetPerception(npcId).PerceivedSignals;
        }

        public bool GetTarget(string npcId, string targetId)
        {
            var result = GetPerception(npcId);
            return result.PerceivedEntities.ContainsKey(targetId);
        }

        public bool IsAlerted(string npcId)
        {
            var result = GetPerception(npcId);
            return result.Threats.Count > 0;
        }

        /// <summary>
        /// 内部核心感知计算方法
        /// </summary>
        public PerceptionResult GetPerceptionInternal(WorldGraph graph, string npcId, bool forceQuery)
        {
            if (graph == null || !graph.NodeExists(npcId))
            {
                return new PerceptionResult();
            }

            // 1. 采集瞬时状态快照
            PerceptionSnapshot snapshot = new PerceptionSnapshot(graph, npcId);
            if (string.IsNullOrEmpty(snapshot.LocationId))
            {
                return new PerceptionResult();
            }

            float currentKe = TimeManager.Instance != null ? (float)TimeManager.Instance.CurrentTime.ToTotalKe() : 0f;

            // 2. 模式判定与 L1 缓存检索
            // 如果 NPC 处于战斗/警觉状态，或者地块内有大量信号，则退化为“全量查询模式”，跳过缓存
            bool isCombat = false;
            GraphNode npcNode = graph.GetNode(npcId);
            if (npcNode != null)
            {
                string state = npcNode.GetStringProp("behavior_state", null);
                isCombat = (state == "combat" || snapshot.AlertLevel > 50f);
            }

            int signalCount = SignalSystem.Instance.GetSignalsAtLocation(snapshot.LocationId).Count;
            bool runQuery = forceQuery || isCombat || signalCount > 5;

            if (!runQuery)
            {
                if (perceptionCache.TryGet(npcId, snapshot.LocationId, currentKe, out var cachedResult))
                {
                    return cachedResult;
                }
            }

            // 3. 全量评估计算 (查询模式)
            PerceptionResult result = PerceptionPool.GetResult();

            // 3.1 收集候选感知实体：当前地块的实体 + 邻近地块的实体
            HashSet<string> candidateEntityIds = new HashSet<string>();

            // 当前地块实体
            var localIncoming = graph.GetInEdges(snapshot.LocationId, "located_in");
            foreach (var edge in localIncoming)
            {
                if (edge.SourceId != npcId) // 排除自身
                {
                    candidateEntityIds.Add(edge.SourceId);
                }
            }

            // 如果视距足够远 (如 > 10米)，允许越过边界看相邻地块
            if (snapshot.VisionDistance > 10f)
            {
                var connectedLocations = graph.GetOutEdges(snapshot.LocationId, "connected_to");
                foreach (var locEdge in connectedLocations)
                {
                    var neighborIncoming = graph.GetInEdges(locEdge.TargetId, "located_in");
                    foreach (var edge in neighborIncoming)
                    {
                        candidateEntityIds.Add(edge.SourceId);
                    }
                }
            }

            // 3.2 评估实体条件判定
            foreach (var entityId in candidateEntityIds)
            {
                GraphNode targetNode = graph.GetNode(entityId);
                if (targetNode == null) continue;

                // 检查是否具备 perceivable_when 指向的感知条件
                var condEdges = graph.GetOutEdges(entityId, "perceivable_when");
                bool isPerceivable = true;

                if (condEdges.Count > 0)
                {
                    // 必须满足关联的主条件节点（内部用 AND/OR 运算符组织）
                    isPerceivable = ConditionEvaluatorFactory.EvaluateCondition(graph, condEdges[0].TargetId, snapshot, targetNode);
                }

                if (isPerceivable)
                {
                    // 判断是否在距离限制内
                    float dx = snapshot.X - targetNode.GetNumericProp("x", 0f);
                    float dy = snapshot.Y - targetNode.GetNumericProp("y", 0f);

                    // 如果不是地块，需要查找它所在的地块坐标
                    if (!targetNode.HasTag("location"))
                    {
                        var targetLocs = graph.GetOutEdges(entityId, "located_in");
                        if (targetLocs.Count > 0)
                        {
                            GraphNode targetLocNode = graph.GetNode(targetLocs[0].TargetId);
                            if (targetLocNode != null)
                            {
                                dx = snapshot.X - targetLocNode.GetNumericProp("x", 0f);
                                dy = snapshot.Y - targetLocNode.GetNumericProp("y", 0f);
                            }
                        }
                    }

                    float dist = UnityEngine.Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist <= snapshot.VisionDistance || dist <= snapshot.HearingDistance)
                    {
                        float threat = targetNode.GetNumericProp("threat_level", 0f);
                        bool isClue = targetNode.HasTag("clue") || targetNode.HasTag("narrative");
                        result.AddEntity(targetNode, threat, isClue);

                        // 🌟 优化：主动感官联想 (Stimulus Association)
                        TriggerMemoryAssociation(graph, npcId, targetNode, snapshot, result);
                    }
                }
            }

            // 3.3 评估地块内的信号
            var signals = SignalSystem.Instance.GetSignalsAtLocation(snapshot.LocationId);
            foreach (var signal in signals)
            {
                bool signalPerceived = true;
                if (!string.IsNullOrEmpty(signal.ConditionNodeId))
                {
                    signalPerceived = ConditionEvaluatorFactory.EvaluateCondition(graph, signal.ConditionNodeId, snapshot, null);
                }

                if (signalPerceived)
                {
                    result.AddSignal(signal);
                }
            }

            // 4. 更新 L1/L2 缓存
            perceptionCache.Set(npcId, snapshot.LocationId, currentKe, result);

            return result;
        }

        private void TriggerMemoryAssociation(WorldGraph graph, string npcId, GraphNode targetNode, PerceptionSnapshot snapshot, PerceptionResult result)
        {
            // 从记忆层检索该 NPC 关于 targetNode.Id 的全部历史记忆 (已按强度/新近度排好序)
            var memories = memoryProvider.GetMemories(npcId, targetNode.Id);
            if (memories.Count > 0)
            {
                var strongestMem = memories[0];
                if (strongestMem.Strength > 0.4f) // 非淡忘状态下的记忆可被瞬间唤醒
                {
                    // 从对象池获取信号
                    GameSignal cognitiveSignal = PerceptionPool.GetSignal();
                    cognitiveSignal.SignalId = $"sig_cog_{npcId}_{targetNode.Id}";
                    cognitiveSignal.EmitterId = strongestMem.Id;
                    cognitiveSignal.LocationId = snapshot.LocationId;
                    cognitiveSignal.SignalType = "cognitive"; // 认知唤醒信号
                    cognitiveSignal.Intensity = strongestMem.Strength * 100f; // 记忆越强，唤醒的情感信号强度越高
                    cognitiveSignal.LifeTimeKe = 1f;

                    cognitiveSignal.Payload["about_entity"] = targetNode.Id;
                    cognitiveSignal.Payload["verb_type"] = strongestMem.VerbType;
                    cognitiveSignal.Payload["context"] = strongestMem.Context;

                    result.AddSignal(cognitiveSignal);
                }
            }
        }
    }
}
