using System;
using System.Collections.Generic;
using UnityEngine;
using Guishan.Box;
using Guishan.Execution.Recipe;
using Guishan.Brain.Heartbeat;
using Guishan.Brain.HybridEngine.Spatial;

namespace Guishan.Brain.HybridEngine.Lifecycle
{
    public class Reclaimer : IHeartbeatReceiver
    {
        private static Reclaimer _instance;
        public static Reclaimer Instance => _instance ??= new Reclaimer();

        public TickLevel SubscriptionLevel => TickLevel.Slow; // L3: Slow, 30s 垃圾扫描
        public TickLevel GetDesiredLevel() => SubscriptionLevel;
        public bool IsReady => true;

        public void OnTick(float deltaTime)
        {
            var activeList = Spawner.Instance.ActiveEntities;

            // 倒序循环以便安全删除已标记为 is_active = false 的死亡实体
            for (int i = activeList.Count - 1; i >= 0; i--)
            {
                var entity = activeList[i];

                // 物理血量 hp <= 0f 是唯一的死亡/回收枯竭判定标准
                if (entity.hp <= 0f && entity.is_active)
                {
                    entity.is_active = false;
                    Debug.Log($"[Reclaimer] 检测到实体 {entity.entity_id} hp <= 0 触发枯竭消亡。");

                    // 提取模板
                    string templateId = ExtractTemplateId(entity);
                    var template = ItemTemplateRegistry.Get(templateId);

                    if (template != null)
                    {
                        // 校验 depletion_loot 爆装条件
                        bool spawnedPremium = false;
                        foreach (var loot in template.depletion_loot)
                        {
                            // 解析判定条件是否通过 (例如高温熔融)
                            float value = PathResolver.ResolveNumeric(loot.condition_path, entity, entity);
                            bool match = false;
                            switch (loot.op)
                            {
                                case ">": match = value > loot.compare_value; break;
                                case "<": match = value < loot.compare_value; break;
                                case "==": match = Mathf.Abs(value - loot.compare_value) < 0.0001f; break;
                                case ">=": match = value >= loot.compare_value; break;
                                case "<=": match = value <= loot.compare_value; break;
                            }

                            if (match)
                            {
                                spawnedPremium = true;
                                for (int count = 0; count < loot.count; count++)
                                {
                                    SpawnLoot(loot.spawn_template, entity.GetPosition());
                                }
                            }
                        }

                        // 如果没有达成特权高温熔铸爆装条件，就掉落基础原材料（碎渣）
                        if (!spawnedPremium)
                        {
                            SpawnLoot("rubble_remains", entity.GetPosition(), rubbleHp: 10f);
                        }
                    }
                }

                // 物理状态已软删除的，正式从物理活跃管线中 Reclaim 析构回收
                if (!entity.is_active)
                {
                    activeList.RemoveAt(i);
                    SpatialHashGrid.Instance.Unregister(entity);
                    Debug.Log($"[Reclaimer] 软删除实体回收完毕: {entity.entity_id}");
                }
            }
        }

        public void OnPulse(TickLevel currentLevel, long gameTimeSeconds)
        {
            if (currentLevel == SubscriptionLevel)
            {
                OnTick(30.0f);
            }
        }

        /// <summary>
        /// C9：白名单 loot 进 WorldGraph；非白名单仍走 Hybrid ActiveEntities（非产品 SSOT）。
        /// </summary>
        private static void SpawnLoot(string spawnTemplate, Vector3 position, float? rubbleHp = null)
        {
            TemplateAuthorityMap.EnsureInitialized();
            if (TemplateAuthorityMap.CanMaterialize(spawnTemplate) && WorldGraphLocator.HasActive)
            {
                string nodeId = ProductSpawnPort.AllocateNodeId(spawnTemplate);
                if (ProductSpawnPort.TrySpawnToActiveGraph(spawnTemplate, nodeId, position, out string failReason))
                {
                    Debug.Log($"[Reclaimer] C9 loot → WorldGraph template_id={spawnTemplate} node_id={nodeId}");
                    return;
                }

                Debug.LogWarning($"[Reclaimer] C9 graph spawn failed ({failReason}); falling back to ActiveEntities.");
            }
            else
            {
                Debug.LogWarning($"[template.authority] HYBRID_SPAWN_NOT_BOX_SSOT reclaimer_loot template_id={spawnTemplate}");
            }

            var lootEntity = ItemTemplateRegistry.CreateEntity(spawnTemplate);
            if (lootEntity == null)
                return;

            lootEntity.SetPosition(position);
            if (rubbleHp.HasValue)
                lootEntity.hp = rubbleHp.Value;
            Spawner.Instance.ActiveEntities.Add(lootEntity);
            SpatialHashGrid.Instance.Register(lootEntity);
            Debug.Log($"[Reclaimer] Hybrid loot ActiveEntities: {spawnTemplate} at {position}");
        }

        private string ExtractTemplateId(HybridEntity entity)
        {
            // 通过 tags 提取原本的模板属性
            foreach (var tag in entity.tags)
            {
                if (tag.StartsWith("template_", StringComparison.OrdinalIgnoreCase))
                {
                    return tag.Substring("template_".Length);
                }
            }
            // 默认返回 oak_tree 或根据 tags 推断
            if (entity.tags.Contains("tag_mineral")) return "iron_ore";
            if (entity.tags.Contains("tag_weapon")) return "iron_sword";
            return "oak_tree";
        }
    }
}
