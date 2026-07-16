using System.Collections.Generic;
using UnityEngine;

namespace Guishan.Box
{
    /// <summary>
    /// 脏实体状态数据快照（用于下行帧末原子同步）
    /// </summary>
    public class DirtyEntitySnapshot
    {
        public string EntityId;
        public Vector3 Position;
        public List<string> Tags = new List<string>();
        public float HP;
        public float Stamina;
        public ulong Version;
        public bool PositionOnly; // 距离大于80米时仅同步位置以大幅提升渲染性能

        // 新增契约扩展字段
        public string State;
        public string Name;
        public string PrefabId;
        public string PrefabPath;
        public string NodeType;
        public bool HasHP;
        public bool HasStamina;

        public void Reset()
        {
            EntityId = null;
            Position = Vector3.zero;
            Tags.Clear();
            HP = 0f;
            Stamina = 0f;
            Version = 0;
            PositionOnly = false;

            State = null;
            Name = null;
            PrefabId = null;
            PrefabPath = null;
            NodeType = null;
            HasHP = false;
            HasStamina = false;
        }
    }

    /// <summary>
    /// 时序下行同步包（包含本帧所有应刷新实体的汇总快照）
    /// </summary>
    public class SyncPackage
    {
        public List<DirtyEntitySnapshot> Entities = new List<DirtyEntitySnapshot>();

        public void Reset()
        {
            Entities.Clear();
        }
    }

    /// <summary>
    /// 静态零 GC 托管堆内存复用对象池
    /// </summary>
    public static class SyncPackagePool
    {
        private static readonly Stack<SyncPackage> packagePool = new Stack<SyncPackage>();
        private static readonly Stack<DirtyEntitySnapshot> snapshotPool = new Stack<DirtyEntitySnapshot>();

        public static SyncPackage GetPackage()
        {
            lock (packagePool)
            {
                if (packagePool.Count > 0)
                {
                    var pkg = packagePool.Pop();
                    pkg.Reset();
                    return pkg;
                }
            }
            return new SyncPackage();
        }

        public static void ReleasePackage(SyncPackage pkg)
        {
            if (pkg == null) return;
            lock (packagePool)
            {
                foreach (var snap in pkg.Entities)
                {
                    ReleaseSnapshot(snap);
                }
                pkg.Reset();
                packagePool.Push(pkg);
            }
        }

        public static DirtyEntitySnapshot GetSnapshot()
        {
            lock (snapshotPool)
            {
                if (snapshotPool.Count > 0)
                {
                    var snap = snapshotPool.Pop();
                    snap.Reset();
                    return snap;
                }
            }
            return new DirtyEntitySnapshot();
        }

        public static void ReleaseSnapshot(DirtyEntitySnapshot snap)
        {
            if (snap == null) return;
            lock (snapshotPool)
            {
                snap.Reset();
                snapshotPool.Push(snap);
            }
        }
    }
}
