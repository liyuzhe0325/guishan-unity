using System;
using System.Collections.Generic;
using UnityEngine;
using Guishan.Box;
using Guishan.Execution;
using Guishan.Brain.Feedback.Core;

namespace Guishan.Brain.Epidemiology
{
    // =============================================================================
    // 模块定位：脑 / 认知传染（流言漂移）
    // 职责：混沌近义池 + 地块邻接；提供 Propagate 服务。Initialize 只装池，≠传染已在转。
    // 关联：GameBootstrap.InitializeEpidemiology → GossipPropagateService →（调用方）传播写反馈/图。
    // 扩展：新流言标签进混沌池；邻接拓朴保证 GOAP 可退路。
    // 红线：Initialize≠传染在转；传播写箱须走正式通道，禁止静默半成功。
    // 文档：ARCHITECTURE_MAP.md（流行病学相关）
    // =============================================================================
    public class GossipPropagateService
    {
        private static GossipPropagateService _instance;
        public static GossipPropagateService Instance => _instance ?? (_instance = new GossipPropagateService());

        // 外部可序列化的混沌漂移近义池
        private Dictionary<int, List<int>> _chaosPools = new Dictionary<int, List<int>>();
        // 地块相邻拓扑连通字典 (防寻路卡死)
        private Dictionary<string, List<string>> _neighborLocations = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        public void Initialize()
        {
            LoadDefaultChaosPools();
        }

        private void LoadDefaultChaosPools()
        {
            _chaosPools.Clear();
            _neighborLocations.Clear();

            // 1. 初始化预设混沌池（Danger 标签池: Danger=100, Poison=101, Miasma=102, Ghost=103）
            var dangerPool = new List<int> { 100, 101, 102, 103 };
            foreach (var hash in dangerPool)
            {
                _chaosPools[hash] = dangerPool;
            }

            // 2. 初始化地块连通拓扑，保证流言位置只能在相邻地块漂移，GOAP 永远有路可退！
            _neighborLocations["loc_well"] = new List<string> { "loc_forge", "loc_shrine" };
            _neighborLocations["loc_forge"] = new List<string> { "loc_well", "loc_village_entrance" };
            _neighborLocations["loc_shrine"] = new List<string> { "loc_well" };
            _neighborLocations["loc_village_entrance"] = new List<string> { "loc_forge" };
        }

        public void RegisterChaosPool(List<int> tagHashes)
        {
            if (tagHashes == null) return;
            foreach (var hash in tagHashes)
            {
                _chaosPools[hash] = tagHashes;
            }
        }

        public void RegisterNeighbors(string locId, List<string> neighbors)
        {
            if (string.IsNullOrEmpty(locId)) return;
            _neighborLocations[locId] = neighbors;
        }

        public void PropagateGossip(NPCMindData from, NPCMindData to, InfoBlackboard fromBB, InfoBlackboard toBB)
        {
            if (from == null || to == null || fromBB == null || toBB == null) return;

            // 1. 防火墙检测 (NPC心智隔离)
            if (toBB.IsFull) return;

            // 2. 挑选 active 猎奇流言
            InfoEntity candidate = fromBB.GetRandomActiveInfo();
            if (candidate.Id == 0 && string.IsNullOrEmpty(candidate.SubjectEntityId))
            {
                return; // 无流言可传
            }

            // 3. 隔离过滤判定
            if (IsIsolated(to, candidate))
            {
                return; // 被接收端防火墙拦截
            }

            // 4. 计算传播置信度因子 (人际关系偏导 A-002)
            // 查找 from 对 to 的关系信任值（动态字典）
            float trustWeight = to.WorldTrust; // 用 WorldTrust 作为基础，后续可挂接 relationship_to 边
            float spreadBase = trustWeight * 0.8f;

            // 置信度阈值判定
            if (candidate.Confidence * spreadBase < 0.2f)
            {
                return; // 能量太低被吞掉
            }

            // 5. 发生语义形变与位置漂移
            InfoEntity mutated = ApplyDistortion(candidate, from, to);

            // 6. 接收写入内存黑板
            toBB.AddInfo(mutated);

            // 7. 副作用投射心智：若流言可信度极高且关于 Danger，触发决策层避险动机
            if (mutated.Confidence > 0.6f && mutated.SemanticTagHash == 100) // Danger Hash = 100
            {
                // 写入 has_goal 动机边同步至图数据库
                SystemEventDispatcher.ApplySystemChange("epidemiology.gossip_propagation", new WorldChange
                {
                    Type = ChangeType.AddEdge,
                    SourceId = to.NpcId,
                    TargetId = mutated.LocationId,
                    Relation = "avoid_danger_zone",
                    EdgeCategory = "avoid_danger_zone"
                }, WorldGraphLocator.Active);
            }
        }

        public bool IsIsolated(NPCMindData npc, InfoEntity info)
        {
            // 悲伤疯癫者硬隔离 (如寡妇，Grieving 状态下 WorldTrust < 0.15)
            if (npc.IsEnemyToAll || npc.WorldTrust < 0.15f)
            {
                return true;
            }

            // 天真免疫 (如小虎 npc_xiaohu，免疫 Danger & Ghost 标签)
            if (string.Equals(npc.NpcId, "npc_xiaohu", StringComparison.OrdinalIgnoreCase))
            {
                if (info.SemanticTagHash == 100 || info.SemanticTagHash == 103) // Danger(100) 或 Ghost(103)
                {
                    return true; // 纯真拦截，心智不受污染
                }
            }

            return false;
        }

        private InfoEntity ApplyDistortion(InfoEntity original, NPCMindData from, NPCMindData to)
        {
            InfoEntity mutated = original;

            // 形变概率取决于传播者 Corruption + 接收者 Tension (战场创伤张力)
            float distortionRate = Mathf.Clamp(from.CurrentCorruption * 0.5f + to.TensionPool * 0.01f, 0.1f, 0.9f);

            if (UnityEngine.Random.value < distortionRate)
            {
                // 1. 置信度自然衰减
                mutated.Confidence *= 0.85f;

                // 2. 标签混沌漂移 (Chaos Drift)
                if (_chaosPools.TryGetValue(original.SemanticTagHash, out var pool))
                {
                    int randIdx = UnityEngine.Random.Range(0, pool.Count);
                    mutated.SemanticTagHash = pool[randIdx];
                }

                // 3. 地块级相邻漂移 (防卡死寻路)
                if (!string.IsNullOrEmpty(original.LocationId) && _neighborLocations.TryGetValue(original.LocationId, out var neighbors))
                {
                    int randLoc = UnityEngine.Random.Range(0, neighbors.Count);
                    mutated.LocationId = neighbors[randLoc];
                }

                mutated.DistortionLevel++;
            }

            // 4. 都市传说污染惩罚：传话形变过大，加深污染
            if (mutated.DistortionLevel >= 3)
            {
                to.CurrentCorruption = Mathf.Min(1.0f, to.CurrentCorruption + 0.05f);
            }

            return mutated;
        }
    }
}
