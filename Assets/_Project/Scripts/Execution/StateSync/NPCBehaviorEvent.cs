using System;
using UnityEngine;

namespace Guishan.Execution.StateSync
{
    public enum NPCEventType
    {
        Move,
        ActionStart,
        ActionEnd,
        Correction,
        VitalChange
    }

    /// <summary>
    /// 统一的行为事件结构体
    /// 采用扁平化 struct 联合体布局以实现零装箱 GC 开销与 CPU 缓存行对齐优化
    /// </summary>
    public struct NPCBehaviorEvent : IEquatable<NPCBehaviorEvent>
    {
        public string EventId;
        public string NpcId;
        public float Timestamp; // 轮回内时间秒数/Ke
        public int Epoch;        // 轮回编号
        public NPCEventType Type;

        // Move 专用字段
        public Vector3 StartPos;
        public Vector3 EndPos;
        public float Speed;

        // Action 专用字段
        public string ActionId;
        public string TargetObjectId;
        public bool ActionSuccess;

        // Correction 专用字段
        public string CorrectionReason; // "desync", "obstacle", "teleport"

        // VitalChange 专用字段
        public string VitalType;       // "stamina", "corruption", "hp"
        public float OldValue;
        public float NewValue;

        public bool Equals(NPCBehaviorEvent other)
        {
            return EventId == other.EventId;
        }

        public override bool Equals(object obj)
        {
            return obj is NPCBehaviorEvent other && Equals(other);
        }

        public override int GetHashCode()
        {
            return EventId != null ? EventId.GetHashCode() : 0;
        }

        public static bool operator ==(NPCBehaviorEvent left, NPCBehaviorEvent right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(NPCBehaviorEvent left, NPCBehaviorEvent right)
        {
            return !left.Equals(right);
        }
    }
}
