using System;
using System.Collections.Generic;

namespace Guishan.Box
{
    // ===================================================================
    // 【箱层重构】高频物理状态扁平内存块
    //
    // 解决痛点：原先 NPC 的 HP/Stamina/位置 等高频属性
    // 被存放在 WorldGraph 图数据库中，每次读写都经历 CDC 装箱、
    // 字典哈希检索，在 50+ NPC 的情况下造成严重的 GC Spike。
    //
    // 新设计：所有高频线性物理数值改为存放于此扁平连续数组中，
    // 物理规则（代谢/温度传导）和脑层（决策读生理值）直接通过
    // ref 引用传参，实现 100% 零装箱、O(1) 寻址、零 GC 开销。
    //
    // WorldGraph 仅保留 NPC 的社交关系、背包、记忆事件等低频拓扑数据。
    // ===================================================================

    /// <summary>
    /// NPC 高频物理状态数据包（值类型，连续存储于数组中，零装箱）
    /// </summary>
    [Serializable]
    public struct NPCPhysicsState
    {
        public string NpcId;

        // ------- 生命与体力 -------
        /// <summary>当前生命值（0 ~ 最大HP）</summary>
        public float HP;

        /// <summary>当前体力值（0 ~ 最大Stamina）</summary>
        public float Stamina;

        // ------- 气候与生理环境 -------
        /// <summary>身上的湿度（0 = 干燥, 100 = 全湿）</summary>
        public float Wetness;

        /// <summary>当前所在地块的实时温度（°C）</summary>
        public float TileTemperature;

        /// <summary>体感有效温度（TileTemperature - Wetness * WindChillFactor）</summary>
        public float EffectiveTemperature;

        // ------- 空间位置 -------
        /// <summary>世界坐标 X</summary>
        public float X;

        /// <summary>世界坐标 Y（2D）/ Z（3D 可扩展）</summary>
        public float Y;

        // ------- 生理代谢状态标志 -------
        /// <summary>是否处于冻伤状态（EffectiveTemperature 低于 0°C）</summary>
        public bool IsFrostbitten;

        /// <summary>是否处于雨淋（在室外且 Wetness 增加中）</summary>
        public bool IsRainSoaked;

        /// <summary>是否处于室内庇护所内</summary>
        public bool IsIndoor;
    }

    /// <summary>
    /// 高频物理状态扁平内存块管理器（全局单例，直接操作 struct 数组）
    /// </summary>
    public class WorldPhysicsState
    {
        private static WorldPhysicsState instance;
        public static WorldPhysicsState Instance => instance ?? (instance = new WorldPhysicsState());

        // 连续 struct 数组（预分配上限，避免运行期扩容）
        private NPCPhysicsState[] states = new NPCPhysicsState[256];
        private readonly Dictionary<string, int> idToIndex = new Dictionary<string, int>();
        private int nextIndex = 0;

        private WorldPhysicsState() {}

        public void Clear()
        {
            idToIndex.Clear();
            nextIndex = 0;
        }

        /// <summary>注册 NPC，分配连续内存槽</summary>
        public void RegisterNPC(string npcId, float hp = 100f, float stamina = 100f)
        {
            if (idToIndex.ContainsKey(npcId)) return;
            if (nextIndex >= states.Length)
            {
                // 扩容（翻倍）
                var newArr = new NPCPhysicsState[states.Length * 2];
                Array.Copy(states, newArr, states.Length);
                states = newArr;
            }
            idToIndex[npcId] = nextIndex;
            states[nextIndex] = new NPCPhysicsState
            {
                NpcId = npcId,
                HP = hp,
                Stamina = stamina,
                Wetness = 0f,
                TileTemperature = 20f,
                EffectiveTemperature = 20f,
                X = 0f,
                Y = 0f,
                IsIndoor = false,
                IsFrostbitten = false,
                IsRainSoaked = false
            };
            nextIndex++;
        }

        /// <summary>以 ref 方式获取 NPC 物理状态（零拷贝，直接操作数组槽）</summary>
        public ref NPCPhysicsState GetState(string npcId)
        {
            if (!idToIndex.TryGetValue(npcId, out int idx))
            {
                throw new KeyNotFoundException($"[WorldPhysicsState] NPC '{npcId}' 未注册！请先调用 RegisterNPC。");
            }
            return ref states[idx];
        }

        /// <summary>安全尝试获取（返回 false 代表未注册）</summary>
        public bool TryGetState(string npcId, out int index)
        {
            return idToIndex.TryGetValue(npcId, out index);
        }

        /// <summary>直接按 index 访问（配合 TryGetState 用，O(1)）</summary>
        public ref NPCPhysicsState GetStateByIndex(int index)
        {
            return ref states[index];
        }

        /// <summary>获取所有已注册 NPC 的总数</summary>
        public int Count => nextIndex;

        /// <summary>遍历所有活跃 NPC 物理状态（用于规则引擎批处理）</summary>
        public void ForEach(Action<NPCPhysicsState> action)
        {
            for (int i = 0; i < nextIndex; i++)
            {
                action(states[i]);
            }
        }
    }
}
