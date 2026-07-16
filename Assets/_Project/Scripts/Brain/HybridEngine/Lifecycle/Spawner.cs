using System;
using System.Collections.Generic;
using UnityEngine;
using Guishan.Brain.Heartbeat;
using Guishan.Brain.HybridEngine.Spatial;

namespace Guishan.Brain.HybridEngine.Lifecycle
{
    public class Spawner : IHeartbeatReceiver
    {
        private static Spawner _instance;
        public static Spawner Instance => _instance ??= new Spawner();

        public TickLevel SubscriptionLevel => TickLevel.Standard; // L2: Standard, 5.0s 心跳
        public TickLevel GetDesiredLevel() => SubscriptionLevel;
        public bool IsReady => true;

        // 全局活跃的统一物理实体，由 Spawner 统一注册和管理
        public List<HybridEntity> ActiveEntities = new List<HybridEntity>();

        private Spawner()
        {
            // 订阅 ACEEngine 的掉落 spawn 信号，以便级联新实体
            ACEngine.OnActionEventDispatched += HandleEngineSpawnSignal;
        }

        public void Clear()
        {
            ActiveEntities.Clear();
            SpatialHashGrid.Instance.Clear();
        }

        public void OnTick(float deltaTime)
        {
            // 模拟地脉自然生长
            // 遍历所有当前正在生长中的幼苗 (growth_progress < 1.0)
            for (int i = ActiveEntities.Count - 1; i >= 0; i--)
            {
                var entity = ActiveEntities[i];
                if (!entity.is_active) continue;

                if (entity.growth_progress > 0f && entity.growth_progress < 1.0f)
                {
                    // 幼苗在有充足地热/水分时生长 (模拟物理生克底盘判定)
                    if (entity.temperature >= 15f && entity.wetness >= 5f)
                    {
                        entity.growth_progress += 0.2f * deltaTime; // 随时间自增
                        if (entity.growth_progress >= 1.0f)
                        {
                            entity.growth_progress = 1.0f;
                            // 生长成熟，获得成熟标签
                            entity.tags.Add("tag_mature");
                            Debug.Log($"[Spawner] 实体 {entity.entity_id} 自然生长成熟！");
                        }
                    }
                }
            }
        }

        public void SpawnItemSeed(string templateId, Vector3 position)
        {
            // C3：ActiveEntities 不是产品箱 SSOT；正式出生权威在 SceneSeed/WorldGraph。
            Debug.LogWarning($"[template.authority] HYBRID_SPAWN_NOT_BOX_SSOT SpawnItemSeed template_id={templateId}");
            var seed = ItemTemplateRegistry.CreateEntity(templateId);
            if (seed != null)
            {
                seed.SetPosition(position);
                seed.growth_progress = 0.1f; // 标记为幼苗
                seed.tags.Remove("tag_mature"); // 未成熟
                ActiveEntities.Add(seed);
                SpatialHashGrid.Instance.Register(seed);
                Debug.Log($"[Spawner] 在 {position} 孕育了 {templateId} 幼苗...");
            }
        }

        public void OnPulse(TickLevel currentLevel, long gameTimeSeconds)
        {
            if (currentLevel == SubscriptionLevel)
            {
                OnTick(5.0f);
            }
        }

        private void HandleEngineSpawnSignal(string signal, HybridEntity spawned, HybridEntity reference)
        {
            if (signal.Equals("spawn_item", StringComparison.OrdinalIgnoreCase) && spawned != null)
            {
                // C3：Hybrid 掉落入 ActiveEntities ≠ 箱权威出生。
                Debug.LogWarning($"[template.authority] HYBRID_SPAWN_NOT_BOX_SSOT spawn_item entity_id={spawned.entity_id}");
                // 将掉落物加入全局活跃物理流中
                ActiveEntities.Add(spawned);
                SpatialHashGrid.Instance.Register(spawned);
                Debug.Log($"[Spawner] 物理掉落人造物: {spawned.entity_id} 于位置 {spawned.GetPosition()}");
            }
        }
    }
}
