using System;
using System.Collections.Generic;
using UnityEngine;

namespace Guishan.Brain.HybridEngine.Spatial
{
    /// <summary>
    /// 大一统空间哈希网格 (Spatial Hash Grid) 管理器
    /// 采用内置双向链表结点机制，实现 $O(1)$ 插入、删除与邻居检索，且过程完全 0 GC 托管堆分配。
    /// </summary>
    public class SpatialHashGrid
    {
        private static SpatialHashGrid _instance;
        public static SpatialHashGrid Instance => _instance ??= new SpatialHashGrid();

        // 默认网格大小 (10x10米)
        public float CellSize { get; private set; } = 10f;

        // 网格单元与内置链表头节点的映射
        private readonly Dictionary<Vector2Int, HybridEntity> _cells = new Dictionary<Vector2Int, HybridEntity>();

        private SpatialHashGrid() { }

        /// <summary>
        /// 初始化或清空网格，配置网格大小
        /// </summary>
        public void Initialize(float cellSize = 10f)
        {
            CellSize = cellSize;
            Clear();
        }

        /// <summary>
        /// 清空网格内所有关联与节点
        /// </summary>
        public void Clear()
        {
            foreach (var head in _cells.Values)
            {
                var curr = head;
                while (curr != null)
                {
                    var next = curr.next_grid_entity;
                    curr.prev_grid_entity = null;
                    curr.next_grid_entity = null;
                    curr.current_cell_coords = new Vector2Int(int.MinValue, int.MinValue);
                    curr = next;
                }
            }
            _cells.Clear();
        }

        /// <summary>
        /// 计算给定坐标对应的网格坐标
        /// </summary>
        public Vector2Int GetCellCoords(Vector3 position)
        {
            return new Vector2Int(
                Mathf.FloorToInt(position.x / CellSize),
                Mathf.FloorToInt(position.z / CellSize)
            );
        }

        /// <summary>
        /// 将实体注册进对应的空间哈希网格中
        /// </summary>
        public void Register(HybridEntity entity)
        {
            if (entity == null) return;

            // 先确保从老网格注销
            Unregister(entity);

            Vector2Int cell = GetCellCoords(entity.GetPosition());
            entity.current_cell_coords = cell;

            if (_cells.TryGetValue(cell, out var head))
            {
                // 原地插入链表头部
                entity.next_grid_entity = head;
                entity.prev_grid_entity = null;
                head.prev_grid_entity = entity;
                _cells[cell] = entity;
            }
            else
            {
                // 首个节点
                entity.next_grid_entity = null;
                entity.prev_grid_entity = null;
                _cells[cell] = entity;
            }
        }

        /// <summary>
        /// 从空间哈希网格中注销实体
        /// </summary>
        public void Unregister(HybridEntity entity)
        {
            if (entity == null) return;

            Vector2Int cell = entity.current_cell_coords;
            // 未注册或无有效网格坐标
            if (cell.x == int.MinValue && cell.y == int.MinValue) return;

            var prev = entity.prev_grid_entity;
            var next = entity.next_grid_entity;

            if (prev == null)
            {
                // 说明它是该网格单元的链表头
                if (next != null)
                {
                    next.prev_grid_entity = null;
                    _cells[cell] = next;
                }
                else
                {
                    // 链表中仅剩这一个节点，直接移除键值
                    _cells.Remove(cell);
                }
            }
            else
            {
                // 说明它不是链表头，直接断开本节点并连结前后
                prev.next_grid_entity = next;
                if (next != null)
                {
                    next.prev_grid_entity = prev;
                }
            }

            // 彻底清理引脚
            entity.prev_grid_entity = null;
            entity.next_grid_entity = null;
            entity.current_cell_coords = new Vector2Int(int.MinValue, int.MinValue);
        }

        /// <summary>
        /// 实体物理位移时，增量更新在网格中的归属单元
        /// </summary>
        public void UpdateEntityPosition(HybridEntity entity, Vector3 oldPos, Vector3 newPos)
        {
            if (entity == null) return;

            Vector2Int newCell = GetCellCoords(newPos);
            Vector2Int oldCell = entity.current_cell_coords;

            // 如果跨越了网格单元边界，则增量重新挂载
            if (newCell != oldCell)
            {
                Register(entity);
            }
        }

        /// <summary>
        /// 零 GC 圆域邻居检索（结果填充至调用者预先分配好的 List 中，杜绝堆内存分配）
        /// </summary>
        public void GetEntitiesInRadiusNonAlloc(Vector3 center, float radius, List<HybridEntity> results)
        {
            if (results == null) return;
            results.Clear();

            // 计算重叠的网格包围盒单元范围
            Vector2Int minCell = GetCellCoords(center - new Vector3(radius, 0f, radius));
            Vector2Int maxCell = GetCellCoords(center + new Vector3(radius, 0f, radius));

            float radiusSq = radius * radius;

            // 嵌套循环遍历覆盖的网格单元
            for (int x = minCell.x; x <= maxCell.x; x++)
            {
                for (int y = minCell.y; y <= maxCell.y; y++)
                {
                    var cellCoords = new Vector2Int(x, y);
                    if (_cells.TryGetValue(cellCoords, out var head))
                    {
                        var curr = head;
                        while (curr != null)
                        {
                            if (curr.is_active)
                            {
                                // 使用距离平方判定，避免开平方开销，提升效率
                                Vector3 pos = curr.GetPosition();
                                float dx = pos.x - center.x;
                                float dz = pos.z - center.z;
                                float distSq = dx * dx + dz * dz;

                                if (distSq <= radiusSq)
                                {
                                    results.Add(curr);
                                }
                            }
                            curr = curr.next_grid_entity;
                        }
                    }
                }
            }
        }
    }
}
