using System;
using System.Collections.Generic;
using UnityEngine;

namespace Guishan.Brain.Epidemiology
{
    public enum InfoType
    {
        Location,
        Item,
        NPC_State,
        Event_History
    }

    [Serializable]
    public struct InfoEntity
    {
        public int Id;                     // 流言全局唯一ID
        public string SubjectEntityId;     // 情报主语节点ID
        public InfoType Type;              // 情报类别
        public int SemanticTagHash;        // 事实事实标签哈希
        public float Confidence;           // 可信度 (0.0~1.0)
        public byte DistortionLevel;       // 扭曲形变跳数 (0~5)
        public string LocationId;          // 关联地块ID，地块级降维防卡死
        public string SourceAgentId;       // 证据链源头NPC ID，支持辟谣博弈
        public float EvidenceLevel;        // 证据级别 (1.0=目击, 0.5=转述)
        public uint TimestampTick;         // 时效Tick数
    }

    // 零 GC 预池化粒子管理器，避免托管堆垃圾回收卡顿
    public class InfoEntityPool
    {
        private static InfoEntityPool _instance;
        public static InfoEntityPool Instance => _instance ?? (_instance = new InfoEntityPool());

        private readonly Stack<int> _availableIds = new Stack<int>();
        private readonly InfoEntity[] _pool = new InfoEntity[500];
        private int _nextId = 1;

        public InfoEntityPool()
        {
            for (int i = 0; i < 500; i++)
            {
                _availableIds.Push(i);
            }
        }

        public InfoEntity Spawn(string subjectId, InfoType type, int tagHash, float confidence, string locationId, string sourceAgentId, float evidenceLevel)
        {
            int idx = _availableIds.Count > 0 ? _availableIds.Pop() : -1;
            if (idx == -1)
            {
                // 超限轮转复用
                idx = UnityEngine.Random.Range(0, 500);
            }

            _pool[idx] = new InfoEntity
            {
                Id = idx,
                SubjectEntityId = subjectId,
                Type = type,
                SemanticTagHash = tagHash,
                Confidence = confidence,
                DistortionLevel = 0,
                LocationId = locationId,
                SourceAgentId = sourceAgentId,
                EvidenceLevel = evidenceLevel,
                TimestampTick = TimeManager.Instance != null ? (uint)TimeManager.Instance.CurrentTime.ToTotalKe() : 0
            };

            return _pool[idx];
        }

        public void Recycle(InfoEntity entity)
        {
            if (entity.Id >= 0 && entity.Id < 500)
            {
                _pool[entity.Id] = default(InfoEntity);
                if (!_availableIds.Contains(entity.Id))
                {
                    _availableIds.Push(entity.Id);
                }
            }
        }
    }

    // NPC 内存流言黑板（驻留于内存，废弃同步写数据库）
    public class InfoBlackboard
    {
        private List<InfoEntity> _infos = new List<InfoEntity>();
        private const int MaxCapacity = 20;

        public bool IsFull => _infos.Count >= MaxCapacity;

        public void AddInfo(InfoEntity newInfo)
        {
            // 证据链去重与偏听博弈：如果存在相同主语、相同内容的流言，进行证据强度比对抉择
            int existIdx = _infos.FindIndex(x => x.SubjectEntityId == newInfo.SubjectEntityId && x.SemanticTagHash == newInfo.SemanticTagHash);
            if (existIdx != -1)
            {
                var oldInfo = _infos[existIdx];
                // 比对 证据源信任度与证据等级
                float oldStrength = oldInfo.Confidence * oldInfo.EvidenceLevel;
                float newStrength = newInfo.Confidence * newInfo.EvidenceLevel;

                if (newStrength > oldStrength)
                {
                    // 采信证据更强的流言并覆盖
                    InfoEntityPool.Instance.Recycle(oldInfo);
                    _infos[existIdx] = newInfo;
                }
                else
                {
                    // 证据太弱，拒绝采信
                    InfoEntityPool.Instance.Recycle(newInfo);
                }
                return;
            }

            if (IsFull)
            {
                // 淘汰置信度最低且时效性最老的流言
                _infos.Sort((a, b) => (a.Confidence * a.EvidenceLevel).CompareTo(b.Confidence * b.EvidenceLevel));
                InfoEntityPool.Instance.Recycle(_infos[0]);
                _infos.RemoveAt(0);
            }

            _infos.Add(newInfo);
        }

        public InfoEntity GetRandomActiveInfo()
        {
            if (_infos.Count == 0) return default(InfoEntity);
            // 猎奇率偏好：越扭曲（DistortionLevel高）或越劲爆的越容易被随机选中口头传染
            List<InfoEntity> weighted = new List<InfoEntity>(_infos);
            weighted.Sort((a, b) => b.DistortionLevel.CompareTo(a.DistortionLevel));
            return weighted[0]; // 返回最扭曲猎奇的流言粒子进行传染
        }

        public List<InfoEntity> GetAllInfos()
        {
            return _infos;
        }

        public void Clear()
        {
            foreach (var info in _infos)
            {
                InfoEntityPool.Instance.Recycle(info);
            }
            _infos.Clear();
        }
    }
}
