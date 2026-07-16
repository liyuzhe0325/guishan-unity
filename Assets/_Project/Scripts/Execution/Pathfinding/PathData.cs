using System;
using System.Collections.Generic;
using UnityEngine;

namespace Guishan.Execution
{
    /// <summary>
    /// 精确路径结果数据结构
    /// </summary>
    public class PathResult
    {
        public List<Vector2> Waypoints { get; } = new List<Vector2>();
        public List<string> TraversedLocationIds { get; } = new List<string>();
        public int CurrentIndex { get; set; } = 0;
        public bool IsFinished => CurrentIndex >= Waypoints.Count;

        public Vector2 CurrentTarget => IsFinished ? Vector2.zero : Waypoints[CurrentIndex];

        public void Clear()
        {
            Waypoints.Clear();
            TraversedLocationIds.Clear();
            CurrentIndex = 0;
        }
    }

    /// <summary>
    /// 战术层区域划分 Portal 入口出口结构
    /// </summary>
    public class TacticalPortal
    {
        public string FromLocationId { get; set; }
        public string ToLocationId { get; set; }

        // Portal 的世界坐标
        public Vector2 Position { get; set; }
    }
}
