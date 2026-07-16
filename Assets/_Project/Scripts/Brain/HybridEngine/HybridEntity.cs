using System;
using System.Collections.Generic;
using UnityEngine;

namespace Guishan.Brain.HybridEngine
{
    [Serializable]
    public class HybridEntity
    {
        // === 强类型物理底盘（供规则② O(1) 物理自然生克传导） ===
        public float hp = 100f;               // 唯一耐久/生命血量。hp <= 0 是唯一死亡与回收标准
        public float temperature = 20f;       // 温度，热量传导
        public float wetness = 0f;            // 潮湿度，生锈/腐烂/潮湿

        // === 空间位置与容器 ===
        public string entity_id;              // 唯一 GUID 标识
        public string container_id = null;    // null 表示在地图上，非 null 表示在包中
        public float pos_x = 0f;              // 仅在 container_id == null 时有效
        public float pos_y = 0f;

        // === 标签系统 ===
        public HashSet<string> tags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public HashSet<string> custom_tags = new HashSet<string>(StringComparer.OrdinalIgnoreCase); // 每轮 Tick 可重置标记

        // === 动态扩展字典 ===
        public Dictionary<string, float> custom = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);

        // === 空间哈希网格内置链表指针（实现零 GC） ===
        [NonSerialized] public HybridEntity next_grid_entity;
        [NonSerialized] public HybridEntity prev_grid_entity;
        [NonSerialized] public Vector2Int current_cell_coords = new Vector2Int(int.MinValue, int.MinValue);

        // === 冲突仲裁锁 ===
        public ulong lock_token = 0;
        public string locked_by_entity_id = null;
        public float lock_expire_time = 0f;

        // === 生长生命周期 ===
        public float growth_progress = 0f;    // 0~1，幼苗/未成熟标志
        public bool is_active = true;         // false 表示已死亡软删除，等待垃圾回收
        public float spawn_timestamp = 0f;    // 生成的时间戳（游戏时间）

        public Vector3 GetPosition()
        {
            return new Vector3(pos_x, 0f, pos_y);
        }

        public void SetPosition(Vector3 pos)
        {
            pos_x = pos.x;
            pos_y = pos.z;
        }
    }
}
