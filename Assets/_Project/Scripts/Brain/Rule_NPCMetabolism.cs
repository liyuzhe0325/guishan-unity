using System;
using System.Collections.Generic;
using UnityEngine;
using Guishan.Box;
using Guishan.Shared;

namespace Guishan.Brain
{
    // =============================================================================
    // 模块定位：脑 / 规则② 客观自然（分相 Phase 2 · NPC 生理代谢）
    // 职责：时辰/跳时下结算 character + player 饥饿、体力(stamina)、冻伤、睡眠等生理 prop。
    // 关联：PhaseRuleBridge → Rule_NPCMetabolism；与 WorldPhysicsState 对齐经 Bridge。
    // 扩展：生理常数走 world_rules_config；生存玩法域勿直改节点绕过本规则。
    // 红线：Evaluate 过滤 time 信号；魔术数字默认值应来自 config 节点；新写 stamina SSOT（禁永久双写 fatigue）。
    // 文档：brain-rule-entry-directory §1 ② · GAMEPLAY 生存域 Manifest · M6 S2
    // =============================================================================
    public class Rule_NPCMetabolism : IRule
    {
        public string Id => "Rule_NPCMetabolism";

        public string TriggerEventType => "*";
        public int Priority => 100;

        public bool Evaluate(IReadOnlyWorldGraph graph, GameEvent evt)
        {
            if (evt.EventType != "time_tick_shichen" && evt.EventType != "time_skipped")
            {
                return false;
            }

            return CollectMetabolismActors(graph).Count > 0;
        }

        public RuleFlowControl Execute(WorldGraph graph, GameEvent evt)
        {
            GraphNode config = graph.GetNode("world_rules_config");

            float defHungerRate = config != null ? config.GetNumericProp("default_hunger_rate", 10f) : 10f;
            float defStaminaRate = ReadConfigNumeric(config, "default_stamina_rate", "default_fatigue_rate", 15f);
            float starveDamage = config != null ? config.GetNumericProp("starve_damage_rate", 20f) : 20f;
            float hpProtection = config != null ? config.GetNumericProp("sleep_hp_protection_line", 10f) : 10f;

            string weather = "clear";
            GraphNode worldState = graph.GetNode("world_state");
            if (worldState != null)
            {
                weather = worldState.GetStringProp("weather", "clear");
            }

            List<GraphNode> actors = CollectMetabolismActors(graph);

            if (evt.EventType == "time_tick_shichen")
            {
                GameTime currentTime = graph.GetCurrentTime();
                for (int i = 0; i < actors.Count; i++)
                {
                    ProcessNPCMetabolismStep(graph, actors[i], 1, currentTime, weather, config,
                        defHungerRate, defStaminaRate, starveDamage, 0f);
                }
            }
            else if (evt.EventType == "time_skipped")
            {
                int keCount = Mathf.RoundToInt(evt.Value);
                int shichensElapsed = keCount / 4;
                if (shichensElapsed <= 0) return RuleFlowControl.Continue;

                GameTime oldTime = evt.GetParam<GameTime>("oldTime");

                for (int i = 0; i < actors.Count; i++)
                {
                    GraphNode actor = actors[i];
                    if (actor.HasTag("dead")) continue;

                    // Skip path always uses HP protection line (player included — no unprotected multi-shichen starve).
                    for (int s = 0; s < shichensElapsed; s++)
                    {
                        GameTime simulatedTime = oldTime.AddShichen(s);
                        ProcessNPCMetabolismStep(graph, actor, 1, simulatedTime, weather, config,
                            defHungerRate, defStaminaRate, starveDamage, hpProtection);
                    }
                }
            }

            return RuleFlowControl.Continue;
        }

        /// <summary>
        /// Characters tagged for AI/physiology, plus explicit player node.
        /// Player must NOT require the <c>character</c> tag (would pull Decision/Planning — Hygiene blast).
        /// </summary>
        private static List<GraphNode> CollectMetabolismActors(IReadOnlyWorldGraph graph)
        {
            var tagged = graph.QueryNodesByTag("character");
            var actors = new List<GraphNode>(tagged.Count + 1);
            for (int i = 0; i < tagged.Count; i++)
            {
                actors.Add(tagged[i]);
            }

            GraphNode player = graph.GetNode("player");
            if (player == null) return actors;

            for (int i = 0; i < actors.Count; i++)
            {
                if (actors[i].Id == "player") return actors;
            }

            actors.Add(player);
            return actors;
        }

        private static float ReadConfigNumeric(GraphNode config, string primaryKey, string legacyKey, float fallback)
        {
            if (config == null) return fallback;
            if (config.HasNumericProp(primaryKey)) return config.GetNumericProp(primaryKey, fallback);
            return config.GetNumericProp(legacyKey, fallback);
        }

        private static float ReadActorStamina(GraphNode npc)
        {
            if (npc.HasNumericProp("stamina")) return npc.GetNumericProp("stamina", 0f);
            return npc.GetNumericProp("fatigue", 0f);
        }

        private void ProcessNPCMetabolismStep(WorldGraph graph, GraphNode npc, int shichens, GameTime time, string weather,
            GraphNode config, float defHungerRate, float defStaminaRate, float starveDamage, float hpProtectionLine)
        {
            string npcId = npc.Id;
            if (npc.HasTag("dead")) return;

            float hp = npc.GetNumericProp("hp", 100f);
            float hunger = npc.GetNumericProp("hunger", 0f);
            float stamina = ReadActorStamina(npc);
            float biguDuration = npc.GetNumericProp("bigu_duration", 0f);

            string behavior = npc.GetStringProp("behavior_state", "idle");

            bool isNightSleepTime = (time.Shichen >= 9 || time.Shichen < 3);
            if (isNightSleepTime && behavior == "idle")
            {
                behavior = "sleeping";
            }

            float hungerBehaviorMult = npc.GetNumericProp(behavior + "_hunger_multiplier",
                config != null ? config.GetNumericProp(behavior + "_hunger_multiplier", 1.0f) : 1.0f
            );

            float staminaBehaviorMult = npc.HasNumericProp(behavior + "_stamina_multiplier")
                ? npc.GetNumericProp(behavior + "_stamina_multiplier", 1.0f)
                : npc.GetNumericProp(behavior + "_fatigue_multiplier",
                    ReadConfigNumeric(config, behavior + "_stamina_multiplier", behavior + "_fatigue_multiplier", 1.0f));

            float hungerFlatAddition = 0f;
            float staminaFlatAddition = 0f;
            float hpFlatAddition = 0f;

            foreach (var tag in npc.Tags)
            {
                if (config != null)
                {
                    hungerBehaviorMult *= config.GetNumericProp("tag_" + tag + "_hunger_multiplier", 1.0f);
                    hungerFlatAddition += config.GetNumericProp("tag_" + tag + "_hunger_addition", 0.0f);

                    staminaBehaviorMult *= ReadConfigNumeric(config,
                        "tag_" + tag + "_stamina_multiplier",
                        "tag_" + tag + "_fatigue_multiplier",
                        1.0f);
                    staminaFlatAddition += ReadConfigNumeric(config,
                        "tag_" + tag + "_stamina_addition",
                        "tag_" + tag + "_fatigue_addition",
                        0.0f);

                    hpFlatAddition += config.GetNumericProp("tag_" + tag + "_hp_addition", 0.0f);
                }
            }

            if (config != null)
            {
                var spatialEdges = graph.GetOutEdges(npcId, "located_in");
                if (spatialEdges.Count > 0)
                {
                    GraphNode location = graph.GetNode(spatialEdges[0].ToId);
                    if (location != null)
                    {
                        GraphNode worldState = graph.GetNode("world_state");
                        float locTemp = location.GetNumericProp("temperature", 15f);
                        float windForce = worldState != null ? worldState.GetNumericProp("wind_force", 0f) : 0f;
                        float windChill = config.GetNumericProp("wind_chill_factor", 2.0f);

                        float sensoryTemp = locTemp;
                        if (!location.HasTag("indoor"))
                        {
                            sensoryTemp -= (windForce * windChill);
                        }

                        float freezeThreshold = config.GetNumericProp("freezing_temp_threshold", 5f);
                        if (sensoryTemp < freezeThreshold)
                        {
                            float coldLoad = freezeThreshold - sensoryTemp;
                            float tempResist = npc.GetNumericProp("temp_resistance", 0f);

                            if (npc.HasTag("cold_proof"))
                            {
                                tempResist = 9999f;
                            }

                            float actualCold = Mathf.Max(0f, coldLoad - tempResist);
                            if (actualCold > 0f)
                            {
                                float coldStaminaMult = ReadConfigNumeric(config, "cold_stamina_multiplier", "cold_fatigue_multiplier", 0.5f);
                                float coldDmgMult = config.GetNumericProp("cold_damage_multiplier", 0.2f);

                                staminaFlatAddition += actualCold * coldStaminaMult;
                                hpFlatAddition -= actualCold * coldDmgMult;
                            }
                        }
                    }
                }
            }

            if (biguDuration > 0f)
            {
                hungerBehaviorMult = 0f;
                hungerFlatAddition = 0f;
                biguDuration = Mathf.Max(0f, biguDuration - shichens);

                graph.ApplyChange(new WorldChange {
                    Type = ChangeType.ModifyNumericProp,
                    NodeId = npcId,
                    Key = "bigu_duration",
                    FloatValue = biguDuration
                });
            }

            float baseHungerRate = npc.GetNumericProp("hunger_rate_base", defHungerRate);
            float baseStaminaRate = npc.HasNumericProp("stamina_rate_base")
                ? npc.GetNumericProp("stamina_rate_base", defStaminaRate)
                : npc.GetNumericProp("fatigue_rate_base", defStaminaRate);

            float finalHungerRate = (baseHungerRate * hungerBehaviorMult) + hungerFlatAddition;
            float finalStaminaRate = (baseStaminaRate * staminaBehaviorMult) + staminaFlatAddition;

            hunger = Mathf.Clamp(hunger + (finalHungerRate * shichens), 0f, 100f);
            stamina = Mathf.Clamp(stamina + (finalStaminaRate * shichens), 0f, 100f);

            if (hunger >= 100f)
            {
                hpFlatAddition += -starveDamage;
            }

            float healingAmount = 0f;
            if (hp < 100f && hunger < 30f && stamina < 30f && hpFlatAddition >= 0f)
            {
                healingAmount = config != null ? config.GetNumericProp("default_healing_amount", 5f) : 5f;
            }

            float nextHp = hp + (hpFlatAddition * shichens) + (healingAmount * shichens);
            if (hpProtectionLine > 0f)
            {
                nextHp = Mathf.Max(nextHp, hpProtectionLine);
            }
            hp = Mathf.Clamp(nextHp, 0f, 100f);

            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = npcId, Key = "hp", FloatValue = hp });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = npcId, Key = "hunger", FloatValue = hunger });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = npcId, Key = "stamina", FloatValue = stamina });

            if (hp <= 0f)
            {
                Debug.LogWarning($"[Metabolism] {npcId} 由于生理功能衰竭而死亡（饿死/毒死/冻死）！");
                EventHub.Instance.Dispatch(new GameEvent("entity_died", npcId, npcId));
            }
        }
    }
}
