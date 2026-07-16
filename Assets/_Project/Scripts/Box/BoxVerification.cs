using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Guishan.Shared;
using Guishan.Brain;
using Guishan.Execution;
using Guishan.Execution.StateSync;
using Guishan.Brain.Feedback;
using Guishan.Brain.Feedback.Core;
using Guishan.Brain.HybridEngine;
using Guishan.Brain.HybridEngine.Lifecycle;
using Guishan.Brain.Memory;
using Guishan.Brain.Perception;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

// DEPRECATED LEGACY HARNESS:
// This monolithic verification script is kept for historical reference only.
// Do not use GUISHAN_ENABLE_LEGACY_BOX_VERIFICATION as a milestone or release blocker.
// New validation must live in focused tests for the active subsystem.
#if GUISHAN_ENABLE_LEGACY_BOX_VERIFICATION
namespace Guishan.Box
{
    public class BoxVerification : MonoBehaviour
    {
        private WorldGraph graph;
        private bool eventReceived = false;
        private bool delayedEventReceived = false;

        private void Start()
        {
            Debug.Log("<color=cyan>====== 开始执行《归山：清河村》数据与事件总线单元测试 =====</color>");
            graph = new WorldGraph();

            try
            {
                RunTopologyTest();
                RunEventHubTest();
                RunSchedulerTest();
                RunRollbackTest();
                RunWorldPhysicsTest(); // 🌟 新增：天道底层物理集成测试
                VerifyWeatherAndPhysicalElements(graph); // 🌟 新增：五行物理气象天灾集成测试
                RunMiningAndSmeltingTest(); // 🌟 新增：金生水与土生金开采冶炼集成测试
                RunPerceptionLayerTest(); // 🌟 新增：NPC感官感知层与物理信号系统集成测试
                RunMemoryLayerTest(); // 🌟 新增：NPC记忆层与跨轮回转换社交传播集成测试
                RunPerceptionAndMemoryOptimizationTest(); // 🌟 新增：感官主动联想与气体风力漂移集成测试
                RunExecutionLayerTest(); // 🌟 新增：NPC执行层（行为拆解/路径规划/物理执行）集成测试
                RunStateSyncTest(); // 🌟 新增：事件溯源与状态同步器集成测试
                RunFeedbackLayerTest(); // 🌟 新增：心脑分离反馈层（多维信心、蓄力池扭曲、后悔及崩溃连锁）集成测试
                RunPlanningLayerTest(); // 🌟 新增：GOAP与任务分层规划层（配置驱动、性格偏好、局部替代与冷却心跳）集成测试
                RunNarrativeBeatTest(); // 🌟 新增：叙事节拍器与指令覆盖挂起集成测试
                RunDecisionLayerTest(); // 🌟 新增：心智决策层与GOAP寻路大闭环集成测试
                RunCognitiveTraceTest(); // 🌟 新增：同位素追踪与时序全息快照（MRI脑回溯与正反认知对比）集成测试
                RunSemanticTranslationTest(); // 🌟 新增：物理动作与语义转译系统集成测试
                RunCausalitySystemTest(); // 🌟 新增：因果蝴蝶效应与剧情导演系统集成测试
                RunEpidemiologySystemTest(); // 🌟 新增：认知传染与信息隔离系统集成测试
                RunTimeEngineTest(); // 🌟 新增：全局时序心跳与流速控制集成测试
                RunViewSyncTest(); // 🌟 新增：下行脏块拉取与窗层同步集成测试
                RunUniversalInteractionTest(); // 🌟 新增：万物统一与 ACE 交互系统集成测试
                RunPlayerAvatarAndInteractionTest(); // 🌟 新增：玩家 Avatar 与物理交互集成测试
                RunSpatialHashGridTest(); // 🌟 新增：零 GC 空间哈希网格集成测试
                RunMonteCarloSimulationTest(); // 🌟 新增：C# 侧无头蒙特卡洛多轮仿真

                // DEC-063 执行层集成测试
                Guishan.Execution.ExecutionEngineTests.RunTests();

                // DEC-066 SceneSeed 校验与装填单元测试
                Guishan.Brain.SceneSeed.SceneSeedValidatorTests.RunTests();

                Debug.Log("<color=green>====== [SUCCESS] 所有单元测试均成功通过，天道物理与因果系统运行完美！ =====</color>");
            }
            catch (Exception ex)
            {
                Debug.LogError($"<color=red>====== [ERROR] 单元测试失败: {ex.Message} =====</color>\n{ex.StackTrace}");
            }
        }

        // 测试 1：图增删与 O(1) 双向索引
        private void RunTopologyTest()
        {
            graph.Clear();

            // 增加节点
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "player", StringValue = "Character" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "npc_laotie", StringValue = "Character" });

            // 验证节点存在
            GraphNode player = graph.GetNode("player");
            if (player == null || player.NodeType != "Character") throw new Exception("节点插入失败");

            // 增加社会边
            graph.ApplyChange(new WorldChange
            {
                Type = ChangeType.AddEdge,
                NodeId = "npc_laotie",
                TargetId = "player",
                Relation = "comrade_of",
                Category = "social",
                FloatValue = 1.0f
            });

            // O(1) 出边测试
            var outs = graph.GetOutEdges("npc_laotie", "comrade_of");
            if (outs.Count != 1 || outs[0].ToId != "player") throw new Exception("O(1) 出边索引错误");

            // O(1) 入边测试
            var ins = graph.GetInEdges("player", "comrade_of");
            if (ins.Count != 1 || ins[0].FromId != "npc_laotie") throw new Exception("O(1) 入边索引错误");

            Debug.Log("✔ [测试 1] 图拓扑与双向 $O(1)$ 检索测试成功。");
        }

        // 测试 2：EventHub 订阅与队列分发（异步）
        private void RunEventHubTest()
        {
            eventReceived = false;
            EventHub.Instance.Subscribe("test_event", OnTestEventCallback);

            // 派发事件
            EventHub.Instance.Dispatch(new GameEvent("test_event", "player", "npc_laotie", 100f));

            // 强行驱动一次 EventHub 的 Update（模拟帧末结算），防止测试脚本阻塞
            var updateMethod = typeof(EventHub).GetMethod("Update", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            updateMethod.Invoke(EventHub.Instance, null);

            EventHub.Instance.Unsubscribe("test_event", OnTestEventCallback);

            if (!eventReceived) throw new Exception("EventHub 异步队列分发未收到（或帧末未处理）");
            Debug.Log("✔ [测试 2] EventHub 异步队列安全分发测试成功。");
        }

        private void OnTestEventCallback(GameEvent evt)
        {
            if (evt.ActorId == "player" && evt.Value == 100f)
            {
                eventReceived = true;
            }
        }

        // 测试 3：TimeManager + TimeScheduler 观察者联调测试
        private void RunSchedulerTest()
        {
            delayedEventReceived = false;

            // 1. 初始化时钟为 Day 1 子时 0 刻
            TimeManager.Instance.RollbackTime(new GameTime(1, 0, 0));
            TimeScheduler.Instance.ClearAll();

            EventHub.Instance.Subscribe("delayed_test", OnDelayedEventCallback);

            // 2. 调度一个 2 个时辰后（= 8 刻后）触发的事件
            GameTime targetTime = TimeManager.Instance.CurrentTime.AddShichen(2);
            TimeScheduler.Instance.Schedule(targetTime, new GameEvent("delayed_test", "system", "player"));

            // 3. 推进时间走 1 个时辰（= 4 刻），验证未触发
            TimeManager.Instance.AdvanceTime(4);

            // 强行驱动 EventHub 消化队列
            var updateMethod = typeof(EventHub).GetMethod("Update", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            updateMethod.Invoke(EventHub.Instance, null);

            if (delayedEventReceived) throw new Exception("时间未到，延迟事件提前触发（观察者驱动异常）");

            // 4. 再推进时间走 1 个时辰（共走 8 刻，时间到了），验证触发成功
            TimeManager.Instance.AdvanceTime(4);

            // 强行驱动 EventHub 消化队列
            updateMethod.Invoke(EventHub.Instance, null);

            EventHub.Instance.Unsubscribe("delayed_test", OnDelayedEventCallback);

            if (!delayedEventReceived) throw new Exception("延迟事件到期，观察者驱动队列未能触发");
            Debug.Log("✔ [测试 3] TimeManager 广播与 TimeScheduler 观察者接收Tick联调成功。");
        }

        private void OnDelayedEventCallback(GameEvent evt)
        {
            delayedEventReceived = true;
        }

        // 测试 4：WorldGraph 操作日志回滚
        private void RunRollbackTest()
        {
            graph.Clear();
            graph.SetCurrentTime(new GameTime(1, 0, 0));

            // 1. 初始化属性为 100
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "player", StringValue = "Character" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "player", Key = "hp", FloatValue = 100f });

            // 2. 推进时间，修改属性为 50
            graph.SetCurrentTime(new GameTime(1, 0, 1));
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "player", Key = "hp", FloatValue = 50f });

            if (graph.GetNode("player").GetNumericProp("hp") != 50f) throw new Exception("属性修改未生效");

            // 3. 触发回退到时间 T = Day 1, Shichen 0, Ke 0
            graph.RollbackToTime(new GameTime(1, 0, 0));

            // 4. 验证值是否倒流回 100
            float restoredHp = graph.GetNode("player").GetNumericProp("hp");
            if (restoredHp != 100f) throw new Exception($"时间回滚失败，HP期望100，实际为: {restoredHp}");

            Debug.Log("✔ [测试 4] WorldGraph 倒流回溯数据还原测试成功。");
        }

        private void RunWorldPhysicsTest()
        {
            graph.Clear();

            // 重置并初始化规则中枢
            RuleEngine.Instance.ClearAllRules();
            RuleEngine.Instance.Initialize(graph);

            // 注册生理规则和尸变规则
            RuleEngine.Instance.RegisterRule(new Rule_NPCMetabolism());
            RuleEngine.Instance.RegisterRule(new Rule_CorpseDecay());

            // 1. 创建全局物理常数节点配置（零代码硬编码测试）
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "world_rules_config", StringValue = "Config" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_rules_config", Key = "default_decay_speed", FloatValue = 1.0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_rules_config", Key = "default_corruption_factor", FloatValue = 10.0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_rules_config", Key = "default_miasma_threshold", FloatValue = 2.0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_rules_config", Key = "default_skeleton_threshold", FloatValue = 5.0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_rules_config", Key = "default_miasma_spread_chance", FloatValue = 1.0f }); // 100% 概率扩散

            // 🌟 补充代谢相关的全局常数配置（M6 S2：stamina SSOT）
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_rules_config", Key = "default_hunger_rate", FloatValue = 10f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_rules_config", Key = "default_stamina_rate", FloatValue = 15f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_rules_config", Key = "sleeping_hunger_multiplier", FloatValue = 0.5f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_rules_config", Key = "sleeping_stamina_multiplier", FloatValue = -2.0f });

            // 动态标签加成参数配置（生病时饥饿加算+5，体力加算+10）
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_rules_config", Key = "tag_sick_hunger_addition", FloatValue = 5f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_rules_config", Key = "tag_sick_stamina_addition", FloatValue = 10f });

            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_rules_config", Key = "starve_damage_rate", FloatValue = 20f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_rules_config", Key = "sleep_hp_protection_line", FloatValue = 10f });

            // 创建世界天候状态节点
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "world_state", StringValue = "State" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = "world_state", Key = "weather", StringValue = "clear" });

            // 创建两个相连的地块（模拟风水地脉）
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "loc_well", StringValue = "Location" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "loc_square", StringValue = "Location" });
            graph.ApplyChange(new WorldChange {
                Type = ChangeType.AddEdge,
                NodeId = "loc_well",
                TargetId = "loc_square",
                Relation = "connected_to",
                Category = "spatial"
            });

            // 创建村民
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "npc_laotie", StringValue = "Character" });
            var laotie = graph.GetNode("npc_laotie");
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = "npc_laotie", Key = "character" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = "npc_laotie", Key = "human" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "npc_laotie", Key = "hp", FloatValue = 100f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "npc_laotie", Key = "hunger", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "npc_laotie", Key = "stamina", FloatValue = 0f });

            // 将老铁放在井边
            graph.ApplyChange(new WorldChange {
                Type = ChangeType.AddEdge,
                NodeId = "npc_laotie",
                TargetId = "loc_well",
                Relation = "located_in",
                Category = "spatial"
            });

            // 创建虚拟的大脑组件
            GameObject laotieGo = new GameObject("npc_laotie_mock");
            NPCIdentity identity = laotieGo.AddComponent<NPCIdentity>();
            identity.NpcNodeId = "npc_laotie";

            // 2. 时钟初始化为白天，推进 1 个时辰，验证常规新陈代谢数值计算
            // 早上 08:00 (Shichen = 4 辰时，非夜间)
            TimeManager.Instance.RollbackTime(new GameTime(1, 4, 0));
            TimeManager.Instance.AdvanceTime(4); // 推进 1 时辰

            float hunger = laotie.GetNumericProp("hunger");
            float stamina = laotie.GetNumericProp("stamina");
            if (hunger != 10f || stamina != 15f) throw new Exception($"生理新陈代谢结算错误：白天闲置饥饿期望10(实际{hunger})，体力期望15(实际{stamina})");

            // 🌟 2b. 测试辟谷状态（免疫饥饿 + 时长扣减）
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "npc_laotie", Key = "bigu_duration", FloatValue = 2f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "npc_laotie", Key = "hunger", FloatValue = 10f });

            TimeManager.Instance.AdvanceTime(4); // 推进 1 时辰

            float hungerBigu = laotie.GetNumericProp("hunger");
            float biguDur = laotie.GetNumericProp("bigu_duration");
            if (hungerBigu != 10f) throw new Exception($"辟谷丹结算异常：辟谷期间饥饿上升，实际值为 {hungerBigu}");
            if (biguDur != 1f) throw new Exception($"辟谷丹时长衰减异常：期望剩余1时辰，实际为 {biguDur}");

            // 🌟 2c. 测试生病动态标签加成 (hunger加5，stamina加10)
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = "npc_laotie", Key = "sick" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "npc_laotie", Key = "hunger", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "npc_laotie", Key = "stamina", FloatValue = 0f });

            TimeManager.Instance.AdvanceTime(4); // 推进 1 时辰

            float hungerSick = laotie.GetNumericProp("hunger");
            float staminaSick = laotie.GetNumericProp("stamina");
            if (hungerSick != 15f) throw new Exception($"生病标签饥饿加成结算错误：期望15(实际{hungerSick})");
            if (staminaSick != 25f) throw new Exception($"生病标签体力加成结算错误：期望25(实际{staminaSick})");

            // 🌟 2d. M6 S2：player 无 character 标签也必须参与真时辰代谢（RS-001）
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "player", StringValue = "Character" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "player", Key = "hp", FloatValue = 100f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "player", Key = "hunger", FloatValue = 20f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "player", Key = "stamina", FloatValue = 40f });
            graph.ApplyChange(new WorldChange {
                Type = ChangeType.AddEdge,
                NodeId = "player",
                TargetId = "loc_well",
                Relation = "located_in",
                Category = "spatial"
            });
            TimeManager.Instance.RollbackTime(new GameTime(1, 4, 0));
            TimeManager.Instance.AdvanceTime(4);
            var playerNode = graph.GetNode("player");
            float playerHunger = playerNode.GetNumericProp("hunger");
            float playerStamina = playerNode.GetNumericProp("stamina");
            if (playerHunger != 30f || playerStamina != 55f)
            {
                throw new Exception($"S2 player 代谢错误：期望 hunger=30 stamina=55，实际 hunger={playerHunger} stamina={playerStamina}");
            }
            if (playerNode.HasNumericProp("fatigue"))
            {
                throw new Exception("S2 代谢新写不得再产生 fatigue 主真相键");
            }

            // 🌟 2e. RS-007 SEC：TimeManager 推进必须写回 WorldGraph 时间（Play 代谢靠 Bridge 读图）
            var priorLocator = WorldGraphLocator.HasActive ? WorldGraphLocator.Active : null;
            WorldGraphLocator.Bind(graph);
            try
            {
                TimeManager.Instance.RollbackTime(new GameTime(1, 4, 0));
                GameTime graphBefore = graph.GetCurrentTime();
                TimeManager.Instance.AdvanceTime(4);
                GameTime graphAfter = graph.GetCurrentTime();
                if (graphAfter.Shichen == graphBefore.Shichen && graphAfter.Day == graphBefore.Day)
                {
                    throw new Exception("RS-007: AdvanceTime 后 WorldGraph 时辰未变（双时钟未同步）");
                }
                if (TimeManager.Instance.CurrentTime.Shichen != graphAfter.Shichen ||
                    TimeManager.Instance.CurrentTime.Day != graphAfter.Day ||
                    TimeManager.Instance.CurrentTime.Ke != graphAfter.Ke)
                {
                    throw new Exception("RS-007: TimeManager 与 WorldGraph 时钟仍分裂");
                }
            }
            finally
            {
                if (priorLocator != null) WorldGraphLocator.Bind(priorLocator);
                else WorldGraphLocator.Unbind(graph);
            }
            
            // 治好生病，便于后续测试
            graph.ApplyChange(new WorldChange { Type = ChangeType.RemoveTag, NodeId = "npc_laotie", Key = "sick" });

            // 3. 模拟饥饿崩盘死亡（老铁饿死）
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "npc_laotie", Key = "hunger", FloatValue = 100f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "npc_laotie", Key = "hp", FloatValue = 20f }); // 扣 20 HP 就会死

            // 订阅死亡事件，测试中手动模拟死者标签挂载
            Action<GameEvent> deathHandler = null;
            deathHandler = (evt) => {
                if (evt.TargetId == "npc_laotie")
                {
                    graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = "npc_laotie", Key = "dead" });
                }
            };
            EventHub.Instance.Subscribe("entity_died", deathHandler);

            // 推进时间让生理系统扣血并触发饿死事件
            TimeManager.Instance.AdvanceTime(4); // 再推进 1 时辰

            // 强行驱动 EventHub 消化死亡事件队列
            var updateMethod = typeof(EventHub).GetMethod("Update", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            updateMethod.Invoke(EventHub.Instance, null);

            EventHub.Instance.Unsubscribe("entity_died", deathHandler);

            if (!laotie.HasTag("dead")) throw new Exception("村民在饥饿值爆表后未触发饿死判定");

            // 4. 尸体跨天腐烂测试
            // 推进时间 1 天（12时辰=48刻），跨天触发 time_tick_day 信号
            // 注：AdvanceTime 内部已逐刻循环并自动 Flush EventHub
            TimeManager.Instance.AdvanceTime(48);

            float decayStage = laotie.GetNumericProp("decay_stage", 0f);
            if (decayStage <= 0f) throw new Exception("尸体在跨天后未开始腐烂（decay_stage 未能增长）");
            Debug.Log("✔ [测试 5] WorldGraph 尸体随时间与环境腐烂变化测试成功。");
        }

        private void VerifyWeatherAndPhysicalElements(WorldGraph graph)
        {
            Debug.Log("➡ [测试 6] 开始验证天道大自然客观物理与气象流转...");

            // 启用元脑数据追踪 (DEC-020)
            if (MetaBrain.Instance != null)
            {
                MetaBrain.Instance.BeginTracking();
            }

            // 1. 重置引擎并装载 4 个客观规则和更新后的代谢规则
            RuleEngine.Instance.ClearAllRules();
            RuleEngine.Instance.Initialize(graph);
            RuleEngine.Instance.RegisterRule(new Rule_WeatherCycle());
            RuleEngine.Instance.RegisterRule(new Rule_EnvironmentPhysics());
            RuleEngine.Instance.RegisterRule(new Rule_WeatherStatusImpact());
            RuleEngine.Instance.RegisterRule(new Rule_HeavenlyDisaster());
            RuleEngine.Instance.RegisterRule(new Rule_NPCMetabolism());

            // 2. 初始化天气与全局配置常数 (方案 B 数值参数化)
            GraphNode config = graph.GetNode("world_rules_config");
            GraphNode worldState = graph.GetNode("world_state");

            // 全局系数注入
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_rules_config", Key = "weather_change_interval_shichens", FloatValue = 6f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_rules_config", Key = "wind_chill_factor", FloatValue = 2.0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_rules_config", Key = "freezing_temp_threshold", FloatValue = 5.0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_rules_config", Key = "cold_fatigue_multiplier", FloatValue = 0.5f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_rules_config", Key = "cold_damage_multiplier", FloatValue = 0.2f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_rules_config", Key = "snow_melt_rate", FloatValue = 0.5f });

            // 天气初始状态：封印完好 100%，暴雪天气 (blizzard, 温度 -20度)
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = "world_state", Key = "weather", StringValue = "blizzard" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_state", Key = "seal_integrity", FloatValue = 100f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_state", Key = "rain_intensity", FloatValue = 0.8f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_state", Key = "wind_force", FloatValue = 5f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_state", Key = "temperature_offset", FloatValue = -20f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_state", Key = "last_weather_change_ke", FloatValue = (float)TimeManager.Instance.CurrentTime.ToTotalKe() });

            // 3. 测试无机地表流化结冰 (冰点以下潮湿结冰)
            GraphNode locWell = graph.GetNode("loc_well");
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "loc_well", Key = "moisture", FloatValue = 50f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.RemoveTag, NodeId = "loc_well", Key = "frozen" });

            // 推进时间 1 时辰
            TimeManager.Instance.AdvanceTime(4);

            float locTemp = locWell.GetNumericProp("temperature");
            if (locTemp != -20f) throw new Exception($"地块温度未受天气基温影响: 期望-20，实际 {locTemp}");
            if (!locWell.HasTag("frozen")) throw new Exception("零下且潮湿的地块期望自动挂载 [frozen] 标签失效");

            // 4. 测试火源热力辐射与融雪 (火生土与温水三相流变)
            // 在井旁点一堆火
            string campId = "obj_camp_test";
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = campId, NodeType = "Object", Category = "object" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = campId, Tag = "fire" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = campId, Key = "heat_source", FloatValue = 25f });
            graph.ApplyChange(new WorldChange { Key = "fuel_duration", NodeId = campId, FloatValue = 10f, Type = ChangeType.ModifyNumericProp });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddEdge, SourceId = campId, TargetId = "loc_well", EdgeCategory = "located_in" });

            TimeManager.Instance.AdvanceTime(4);

            float warmedTemp = locWell.GetNumericProp("temperature");
            if (warmedTemp != 5f) throw new Exception($"地块受火源加热温度异常: 期望5度(-20+25)，实际 {warmedTemp}");
            if (locWell.HasTag("frozen")) throw new Exception("地温回暖到0度以上期望自动解除 [frozen] 标签失效");

            // 5. 测试生理接收端低温体感冻伤 (室外体感 = 温度 - 风力*风冷)
            // 移走火堆
            graph.ApplyChange(new WorldChange { Type = ChangeType.RemoveNode, NodeId = campId });

            // 召唤村民老王
            GameObject laowangGo = new GameObject("laowang");
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "npc_laowang", NodeType = "Character", Category = "character" });
            GraphNode laowang = graph.GetNode("npc_laowang");
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "npc_laowang", Key = "hp", FloatValue = 100f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "npc_laowang", Key = "temp_resistance", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddEdge, SourceId = "npc_laowang", TargetId = "loc_well", EdgeCategory = "located_in" });

            // 推进时间：地温 -20，风力 5，风冷 2f。体感 = -20 - (5*2) = -30f
            // 极寒受冻阈值 5f，ColdLoad = 5 - (-30) = 35f。无避寒抗性。
            // 扣血 = 35 * 0.2f = 7.0f/时辰。
            TimeManager.Instance.AdvanceTime(4);

            float wangHp = laowang.GetNumericProp("hp");
            if (wangHp != 93f) throw new Exception($"生理接收端体温受冻扣血结算错误：HP期望93，实际 {wangHp}");

            // 6. 验证环境状态生理投射（雨淋湿）
            if (!laowang.HasTag("wet")) throw new Exception("室外雨雪天角色未被挂载 [wet] 标签");

            // 躲入室内，期望自动烘干
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = "loc_well", Tag = "indoor" });
            TimeManager.Instance.AdvanceTime(4);
            if (laowang.HasTag("wet")) throw new Exception("角色进入室内避雨后 [wet] 标签未能自然烘干移除");

            DestroyImmediate(laowangGo);
            Debug.Log("✔ [测试 6] 天道大自然物理域（天气演变、地温热传导、融雪结冰、火源辐射与室外受冻生理映射）联调通过。");

            // 元脑：停止遥测并输出审计报告
            if (MetaBrain.Instance != null)
            {
                MetaBrain.Instance.EndTrackingAndSaveReport(@"C:\Users\34663\.gemini\antigravity\brain\5a80af18-f5f1-4aba-98bc-e069c3bda6ae\telemetry_report.md");
            }
        }

        private void RunMiningAndSmeltingTest()
        {
            Debug.Log("➡ [测试 7] 开始验证金生水冷凝与土生金（开采+冶炼）完整物理循环...");

            graph.Clear();

            // 1. 初始化引擎，注册规则
            RuleEngine.Instance.ClearAllRules();
            RuleEngine.Instance.Initialize(graph);
            RuleEngine.Instance.RegisterRule(new Rule_EnvironmentPhysics());
            RuleEngine.Instance.RegisterRule(new Rule_MiningAndSmelting());

            // 2. 创建配置和世界状态
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "world_rules_config", StringValue = "Config" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_rules_config", Key = "default_condensation_rate", FloatValue = 2.0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_rules_config", Key = "pickaxe_durability_loss", FloatValue = 10f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_rules_config", Key = "mining_efficiency", FloatValue = 25f });

            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "world_state", StringValue = "State" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = "world_state", Key = "weather", StringValue = "clear" }); // 晴天

            // 3. 创建地块
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "loc_mine", StringValue = "Location" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "loc_mine", Key = "moisture", FloatValue = 50f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "loc_mine", Key = "temperature", FloatValue = 5f }); // 低温 5℃
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = "loc_mine", Tag = "outdoor" });

            // 4. 创建老铁、镐子、铁矿脉
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "npc_laotie", StringValue = "Character" });

            string pickaxeId = "obj_pickaxe_test";
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = pickaxeId, NodeType = "Object", Category = "object" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = pickaxeId, Tag = "tool" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = pickaxeId, Key = "tool_type", StringValue = "pickaxe" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = pickaxeId, Key = WorldKeys.Props.OwnerId, StringValue = "npc_laotie" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = pickaxeId, Key = WorldKeys.Props.Durability, FloatValue = 100f });

            string veinId = "obj_iron_vein_test";
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = veinId, NodeType = "Object", Category = "object" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = veinId, Tag = "ore_vein" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = veinId, Tag = WorldKeys.Tags.Metallic });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = veinId, Key = WorldKeys.Props.Durability, FloatValue = 100f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddEdge, SourceId = veinId, TargetId = "loc_mine", EdgeCategory = "located_in" });

            // 5. [测试 A] 开采动作判定
            EventHub.Instance.Dispatch(new GameEvent("mine_ore", "npc_laotie", veinId));

            // 强行驱动 EventHub Update
            var ehUpdate = typeof(EventHub).GetMethod("Update", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            ehUpdate.Invoke(EventHub.Instance, null);

            // 验证：镐子耐久应为 90，矿脉储量为 75，且地块内应生成了一个矿石
            float pickaxeDur = graph.GetNode(pickaxeId).GetNumericProp(WorldKeys.Props.Durability);
            float veinDur = graph.GetNode(veinId).GetNumericProp(WorldKeys.Props.Durability);
            if (pickaxeDur != 90f) throw new Exception($"[测试 7A] 镐子开采耐久扣除错误: 期望90，实际 {pickaxeDur}");
            if (veinDur != 75f) throw new Exception($"[测试 7A] 矿脉储量扣除错误: 期望75，实际 {veinDur}");

            // 寻找生成的矿石
            GraphNode foundOre = null;
            foreach (var node in graph.GetAllNodes())
            {
                if (node.HasTag("ore") && node.HasTag(WorldKeys.Tags.Metallic))
                {
                    foundOre = node;
                    break;
                }
            }
            if (foundOre == null) throw new Exception("[测试 7A] 期望生成铁矿石，但未在图中找到带有 metallic + ore 标签的节点。");

            // 6. [测试 B] 高温冶炼判定
            // 在地块中添加强火堆 (heat_source = 60)
            string furnaceId = "obj_furnace_test";
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = furnaceId, NodeType = "Object", Category = "object" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = furnaceId, Tag = WorldKeys.Tags.Fire });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = furnaceId, Key = WorldKeys.Props.HeatSource, FloatValue = 60f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = furnaceId, Key = WorldKeys.Props.FuelDuration, FloatValue = 10f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddEdge, SourceId = furnaceId, TargetId = "loc_mine", EdgeCategory = "located_in" });

            // 触发时间 Tick 信号
            TimeManager.Instance.RollbackTime(new GameTime(1, 1, 0)); // 早上 02:00 (属于夜间 1 时辰)
            EventHub.Instance.Dispatch(new GameEvent("time_tick_shichen", "system", "loc_mine"));
            ehUpdate.Invoke(EventHub.Instance, null);

            // 验证：原矿石已销毁，生成了高冷凝铁器器具
            if (graph.NodeExists(foundOre.Id)) throw new Exception("[测试 7B] 高温冶炼后原矿石节点未销毁！");

            GraphNode foundTool = null;
            foreach (var node in graph.GetAllNodes())
            {
                if (node.HasTag("tool") && node.HasTag(WorldKeys.Tags.Metallic))
                {
                    foundTool = node;
                    break;
                }
            }
            if (foundTool == null) throw new Exception("[测试 7B] 高温冶炼后未在原地生成带有 metallic + tool 标签的成品器具。");
            float toolCondRate = foundTool.GetNumericProp(WorldKeys.Props.CondensationRate);
            if (toolCondRate != 2.0f) throw new Exception($"[测试 7B] 成品器具的冷凝速率异常: 期望2.0，实际为 {toolCondRate}");

            // 7. [测试 C] 金生水夜间冷凝判定
            // 清理火堆防升温，夜间 02:00，温度为 5℃，湿度为 50f。成品器具冷凝率 2.0f。
            graph.ApplyChange(new WorldChange { Type = ChangeType.RemoveNode, NodeId = furnaceId });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "loc_mine", Key = "temperature", FloatValue = 5f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "loc_mine", Key = "moisture", FloatValue = 50f });

            // 触发时辰 Tick，冷凝生效
            EventHub.Instance.Dispatch(new GameEvent("time_tick_shichen", "system", "loc_mine"));
            ehUpdate.Invoke(EventHub.Instance, null);

            float postMoisture = graph.GetNode("loc_mine").GetNumericProp("moisture");
            float charge = foundTool.GetNumericProp("condensation_charge");

            if (postMoisture != 52.0f) throw new Exception($"[测试 7C] 金生水冷凝水分结算错误: 期望52.0，实际 {postMoisture}");
            if (charge != 2.0f) throw new Exception($"[测试 7C] 金属器具冷凝蓄水进度错误: 期望2.0，实际 {charge}");

            // 8. [测试 D] 白天冷凝停止判定
            // 调整时辰为午时 (Shichen = 3，白天)，重置湿度为 50f
            TimeManager.Instance.RollbackTime(new GameTime(1, 3, 0)); // 午时
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "loc_mine", Key = "moisture", FloatValue = 50f });

            EventHub.Instance.Dispatch(new GameEvent("time_tick_shichen", "system", "loc_mine"));
            ehUpdate.Invoke(EventHub.Instance, null);

            float postDayMoisture = graph.GetNode("loc_mine").GetNumericProp("moisture");
            if (postDayMoisture != 50f) throw new Exception($"[测试 7D] 白天金属器具不应冷凝，但湿度发生了变化: 实际为 {postDayMoisture}");

            Debug.Log("✔ [测试 7] 金生水冷凝与土生金开采冶炼完整闭环联调通过！");
        }

        private void RunPerceptionLayerTest()
        {
            Debug.Log("➡ [测试 8] 开始验证感知层（Perception Layer）与物理信号系统...");

            graph.Clear();
            SignalSystem.Instance.Clear();

            // 1. 初始化引擎与感知提供者
            RuleEngine.Instance.ClearAllRules();
            RuleEngine.Instance.Initialize(graph);

            HybridPerceptionProvider provider = new HybridPerceptionProvider();

            // 2. 创建基本配置与世界状态
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "world_rules_config", StringValue = "Config" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "world_state", StringValue = "State" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_state", Key = "wind_force", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_state", Key = "wind_angle", FloatValue = 0f });

            // 3. 创建地块 loc_outdoor (x=0, y=0), loc_indoor (x=10, y=0)
            string locOutId = "loc_outdoor";
            string locInId = "loc_indoor";
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = locOutId, NodeType = "Location", Category = "location" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = locOutId, Key = "x", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = locOutId, Key = "y", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = locOutId, Tag = "location" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = locOutId, Tag = "outdoor" });

            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = locInId, NodeType = "Location", Category = "location" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = locInId, Key = "x", FloatValue = 10f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = locInId, Key = "y", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = locInId, Tag = "location" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = locInId, Tag = "indoor" });

            // 地块相连
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddEdge, SourceId = locOutId, TargetId = locInId, EdgeCategory = "connected_to" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddEdge, SourceId = locInId, TargetId = locOutId, EdgeCategory = "connected_to" });

            // 4. 创建老铁角色 npc_laotie 置于 loc_outdoor
            string npcId = "npc_laotie";
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = npcId, NodeType = "Character", Category = "character" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = npcId, Key = "vision_distance", FloatValue = 30f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = npcId, Key = "hearing_distance", FloatValue = 15f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddEdge, SourceId = npcId, TargetId = locOutId, EdgeCategory = "located_in" });

            // ==========================================
            // [测试 8A] 验证 AND/OR 嵌套条件评估
            // ==========================================
            // 目标：亡灵 obj_ghost_test，具备 ghost 标签，绑定复合感知条件
            string ghostId = "obj_ghost_test";
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = ghostId, NodeType = "Object", Category = "object" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = ghostId, Tag = "ghost" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddEdge, SourceId = ghostId, TargetId = locOutId, EdgeCategory = "located_in" });

            // 创建条件节点
            string condMain = "cond_main";
            string condTime = "cond_time";
            string condState = "cond_state";

            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = condMain, NodeType = "PerceptionCondition", Category = "condition" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = condMain, Key = "operator", StringValue = "AND" });

            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = condTime, NodeType = "PerceptionCondition", Category = "condition" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = condTime, Key = "cond_type", StringValue = "time" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = condTime, Key = "start_shichen", FloatValue = 0f }); // 0-5 时辰 (夜间)
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = condTime, Key = "end_shichen", FloatValue = 5f });

            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = condState, NodeType = "PerceptionCondition", Category = "condition" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = condState, Key = "cond_type", StringValue = "state" });
            // 自带的 StateEvaluator 会自动拦截 "ghost" 标签，要求感知者具备 "ghost_sight"

            // 连接关系
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddEdge, SourceId = condMain, TargetId = condTime, EdgeCategory = "perceivable_when" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddEdge, SourceId = condMain, TargetId = condState, EdgeCategory = "perceivable_when" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddEdge, SourceId = ghostId, TargetId = condMain, EdgeCategory = "perceivable_when" });

            // 设置时间为晚上 (Shichen = 1)
            TimeManager.Instance.RollbackTime(new GameTime(1, 1, 0));

            // 测试 8A-1：老铁没有阴阳眼，期望看不见亡灵
            var result1 = provider.GetPerception(npcId);
            if (result1.PerceivedEntities.ContainsKey(ghostId))
            {
                throw new Exception("[测试 8A-1] 老铁未开启阴阳眼，却感知到了鬼魂！条件状态过滤失效。");
            }

            // 测试 8A-2：老铁获得 "ghost_sight" 阴阳眼
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = npcId, Tag = "ghost_sight" });
            provider.ClearCache(); // 强制清缓存

            var result2 = provider.GetPerception(npcId);
            if (!result2.PerceivedEntities.ContainsKey(ghostId))
            {
                throw new Exception("[测试 8A-2] 老铁已开启阴阳眼，但在夜间无法看见鬼魂！条件评估解析失效。");
            }

            // 测试 8A-3：时间推进到白天 (Shichen = 8)
            TimeManager.Instance.RollbackTime(new GameTime(1, 8, 0));
            provider.ClearCache();

            var result3 = provider.GetPerception(npcId);
            if (result3.PerceivedEntities.ContainsKey(ghostId))
            {
                throw new Exception("[测试 8A-3] 白天时间下，老铁依然能看见鬼魂！时间条件评估过滤失效。");
            }

            // ==========================================
            // [测试 8B] 信号物理扩散与室内阻断
            // ==========================================
            TimeManager.Instance.RollbackTime(new GameTime(1, 1, 0)); // 调回夜间
            provider.ClearCache();

            // 发送声音信号（初始强度 100）
            GameSignal soundSignal = new GameSignal
            {
                SignalId = "sig_sound_bark",
                EmitterId = "obj_dog_bark",
                LocationId = locOutId,
                SignalType = "sound",
                Intensity = 100f,
                LifeTimeKe = 5f
            };
            SignalSystem.Instance.EmitSignal(graph, soundSignal);

            // 验证室外地块收到信号强度为 100f
            var outSigs = SignalSystem.Instance.GetSignalsAtLocation(locOutId);
            if (outSigs.Count != 1 || outSigs[0].Intensity != 100f)
            {
                throw new Exception($"[测试 8B-1] 室外原地声音信号强度异常: {outSigs.Count}个, 强度 { (outSigs.Count > 0 ? outSigs[0].Intensity : 0) }");
            }

            // 验证室内地块收到扩散的声音，且经历 10m 距离衰减（-10）与墙壁阻断（*0.2f）
            // 期望强度：(100 - 10) * 0.2 = 18f
            var inSigs = SignalSystem.Instance.GetSignalsAtLocation(locInId);
            if (inSigs.Count != 1 || Mathf.Abs(inSigs[0].Intensity - 18f) > 0.1f)
            {
                throw new Exception($"[测试 8B-2] 室内墙壁隔音阻断错误: 实际强度为 { (inSigs.Count > 0 ? inSigs[0].Intensity : 0) }，期望 18.0");
            }

            // ==========================================
            // [测试 8C] 风力对声音传播的偏导
            // ==========================================
            // 创建一条东西走向地块链：loc_west (x=0,y=0) -- loc_center (x=10,y=0) -- loc_east (x=20,y=0)
            string locWest = "loc_west";
            string locCenter = "loc_center";
            string locEast = "loc_east";

            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = locWest, NodeType = "Location", Category = "location" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = locWest, Key = "x", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = locWest, Key = "y", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = locWest, Tag = "location" });

            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = locCenter, NodeType = "Location", Category = "location" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = locCenter, Key = "x", FloatValue = 10f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = locCenter, Key = "y", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = locCenter, Tag = "location" });

            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = locEast, NodeType = "Location", Category = "location" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = locEast, Key = "x", FloatValue = 20f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = locEast, Key = "y", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = locEast, Tag = "location" });

            // 连边
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddEdge, SourceId = locWest, TargetId = locCenter, EdgeCategory = "connected_to" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddEdge, SourceId = locCenter, TargetId = locWest, EdgeCategory = "connected_to" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddEdge, SourceId = locCenter, TargetId = locEast, EdgeCategory = "connected_to" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddEdge, SourceId = locEast, TargetId = locCenter, EdgeCategory = "connected_to" });

            // 设置强东风：wind_force = 5.0f，wind_angle = 0f (即风由西向东吹)
            // 由西向东是顺风，由东向西是逆风
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_state", Key = "wind_force", FloatValue = 5.0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_state", Key = "wind_angle", FloatValue = 0f });

            SignalSystem.Instance.Clear();

            // 在 loc_center 释放强度 50f 的声音信号
            GameSignal windTestSignal = new GameSignal
            {
                SignalId = "sig_wind_whistle",
                EmitterId = "obj_whistle",
                LocationId = locCenter,
                SignalType = "sound",
                Intensity = 50f,
                LifeTimeKe = 5f
            };
            SignalSystem.Instance.EmitSignal(graph, windTestSignal);

            // 顺风传播 (center -> east): 夹角为 0，顺风。衰减 = 10 - 5.0 * 1.5 = 2.5f。期望强度 = 50 - 2.5 = 47.5f
            var eastSigs = SignalSystem.Instance.GetSignalsAtLocation(locEast);
            if (eastSigs.Count != 1 || Mathf.Abs(eastSigs[0].Intensity - 47.5f) > 0.1f)
            {
                throw new Exception($"[测试 8C-1] 顺风声音扩散偏差: 实际强度 { (eastSigs.Count > 0 ? eastSigs[0].Intensity : 0) }，期望 47.5");
            }

            // 逆风传播 (center -> west): 夹角为 180，逆风。衰减 = 10 + 5.0 * 2.0 = 20f。期望强度 = 50 - 20 = 30f
            var westSigs = SignalSystem.Instance.GetSignalsAtLocation(locWest);
            if (westSigs.Count != 1 || Mathf.Abs(westSigs[0].Intensity - 30f) > 0.1f)
            {
                throw new Exception($"[测试 8C-2] 逆风声音扩散偏差: 实际强度 { (westSigs.Count > 0 ? westSigs[0].Intensity : 0) }，期望 30.0");
            }

            // ==========================================
            // [测试 8D] 缓存命中与移动失效
            // ==========================================
            // 将老铁重新移到 loc_west
            graph.ApplyChange(new WorldChange { Type = ChangeType.RemoveEdge, SourceId = npcId, TargetId = locOutId, EdgeCategory = "located_in" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddEdge, SourceId = npcId, TargetId = locWest, EdgeCategory = "located_in" });

            provider.ClearCache();

            // 首次获取感知（写入缓存）
            var firstRes = provider.GetPerception(npcId);

            // 第二次获取感知（应直接命中 L1 缓存）
            var secRes = provider.GetPerception(npcId);

            // 验证两次返回的其实是同一个结果实例（缓存命中）
            if (firstRes != secRes)
            {
                throw new Exception("[测试 8D-1] 同一刻且未发生位移，感知缓存未命中！");
            }

            // 移动老铁到 loc_center，缓存应该失效
            graph.ApplyChange(new WorldChange { Type = ChangeType.RemoveEdge, SourceId = npcId, TargetId = locWest, EdgeCategory = "located_in" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddEdge, SourceId = npcId, TargetId = locCenter, EdgeCategory = "located_in" });

            var thirdRes = provider.GetPerception(npcId);
            if (firstRes == thirdRes)
            {
                throw new Exception("[测试 8D-2] NPC 移动地块后，感知缓存未能失效重算！");
            }

            Debug.Log("✔ [测试 8] 感知层（Perception Layer）与物理信号系统完整闭联调通过！");
        }

        private void RunMemoryLayerTest()
        {
            Debug.Log("➡ [测试 9] 开始验证记忆层（Memory Layer）与轮回社交传播...");

            graph.Clear();

            // 1. 初始化引擎与记忆提供者
            RuleEngine.Instance.ClearAllRules();
            RuleEngine.Instance.Initialize(graph);

            MemoryProvider memProvider = new MemoryProvider();

            // 2. 创建基本配置
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "world_rules_config", StringValue = "Config" });
            TimeManager.Instance.RollbackTime(new GameTime(1, 0, 0)); // Day 1 子时 0刻

            // 创建两个地块
            string locWellId = "loc_well";
            string locSquareId = "loc_square";
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = locWellId, NodeType = "Location", Category = "location" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = locWellId, Tag = "location" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = locSquareId, NodeType = "Location", Category = "location" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = locSquareId, Tag = "location" });

            // 创建老铁和阿旺
            string laotie = "npc_laotie";
            string awang = "npc_awang";
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = laotie, NodeType = "Character", Category = "character" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = laotie, Key = "alert_level", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddEdge, SourceId = laotie, TargetId = locWellId, EdgeCategory = "located_in" });

            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = awang, NodeType = "Character", Category = "character" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = awang, Key = "alert_level", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddEdge, SourceId = awang, TargetId = locSquareId, EdgeCategory = "located_in" });

            // ==========================================
            // [测试 9A] 新增、去重与合并
            // ==========================================
            // 创建一条老铁关于玩家 stole 的记忆
            MemoryNode mem1 = new MemoryNode
            {
                Id = "mem_steal_event",
                SubjectId = "player",
                VerbType = "stole",
                ObjectId = "obj_iron_ore",
                Context = "玩家从老铁这偷走了一块铁矿石",
                Strength = 0.8f,
                Importance = 0.6f,
                LoopOrigin = 1,
                CreatedAt = TimeManager.Instance.CurrentTime
            };
            mem1.EmotionalTags["anger"] = 0.5f;
            mem1.Tags.Add("hostile");

            memProvider.AddMemory(laotie, mem1);

            // 再次发生相同事件，新生成一条内容相同的记忆，强度为 0.5f，时间在 6 时辰内
            MemoryNode mem1Dup = new MemoryNode
            {
                Id = "mem_steal_event_dup",
                SubjectId = "player",
                VerbType = "stole",
                ObjectId = "obj_iron_ore",
                Context = "玩家又偷了铁矿石",
                Strength = 0.5f,
                Importance = 0.4f,
                LoopOrigin = 1,
                CreatedAt = TimeManager.Instance.CurrentTime.AddShichen(2)
            };
            mem1Dup.EmotionalTags["anger"] = 0.3f;

            // 写入，期望被自动去重合并入 mem_steal_event
            memProvider.AddMemory(laotie, mem1Dup);

            var memoriesA = memProvider.GetMemories(laotie);
            // 验证合并去重：应该只有 1 条记忆，且强度被强化
            if (memoriesA.Count != 1)
            {
                throw new Exception($"[测试 9A-1] 相似记忆未能在新增时去重，活跃记忆数: {memoriesA.Count}");
            }
            if (memoriesA[0].Id != "mem_steal_event")
            {
                throw new Exception($"[测试 9A-2] 期望保留原记忆节点ID，实际为 {memoriesA[0].Id}");
            }
            // 叠加后强度期望: min(1.0, 0.8 + 0.5 * 0.5) = 1.0f
            if (memoriesA[0].Strength != 1.0f)
            {
                throw new Exception($"[测试 9A-3] 记忆叠加合并强度错误: {memoriesA[0].Strength}，期望 1.0");
            }
            // 情绪愤怒叠加期望: min(1.0, 0.5 + 0.3) = 0.8f
            memoriesA[0].EmotionalTags.TryGetValue("anger", out float finalAnger);
            if (Mathf.Abs(finalAnger - 0.8f) > 0.01f)
            {
                throw new Exception($"[测试 9A-4] 情绪叠加错误: 实际 {finalAnger}，期望 0.8");
            }

            // ==========================================
            // [测试 9B] 多维检索与排序
            // ==========================================
            // 在老铁身上再塞入两条不同类型的记忆
            // mem_help: helped (关系), 重要性 0.8, 强度 0.9
            MemoryNode memHelp = new MemoryNode
            {
                Id = "mem_help_event",
                SubjectId = "npc_awang",
                VerbType = "helped",
                Context = "阿旺帮我修好了熔炉",
                Strength = 0.9f,
                Importance = 0.8f,
                LoopOrigin = 1,
                CreatedAt = TimeManager.Instance.CurrentTime
            };
            memHelp.EmotionalTags["joy"] = 0.6f;
            memHelp.Tags.Add("social");
            memProvider.AddMemory(laotie, memHelp);

            // mem_sleep: slept (日常), 重要性 0.1, 强度 0.3 (淡忘边缘)
            MemoryNode memSleep = new MemoryNode
            {
                Id = "mem_sleep_event",
                SubjectId = "npc_laotie",
                VerbType = "slept",
                Context = "我在井边睡了一觉",
                Strength = 0.3f,
                Importance = 0.1f,
                LoopOrigin = 1,
                CreatedAt = TimeManager.Instance.CurrentTime
            };
            memProvider.AddMemory(laotie, memSleep);

            // 按类型检索
            var helpSearch = memProvider.GetMemoriesByType(laotie, "helped");
            if (helpSearch.Count != 1 || helpSearch[0].Id != "mem_help_event")
            {
                throw new Exception("[测试 9B-1] 按类型 helped 检索记忆失败。");
            }

            // 全量排序检索：期望评分顺序为: mem_help_event (第一), mem_steal_event (第二), mem_sleep_event (第三)
            var allSorted = memProvider.GetMemories(laotie);
            if (allSorted[0].Id != "mem_help_event" || allSorted[1].Id != "mem_steal_event" || allSorted[2].Id != "mem_sleep_event")
            {
                throw new Exception($"[测试 9B-2] 综合多维认知排序错误: 顺序为 {allSorted[0].Id}, {allSorted[1].Id}, {allSorted[2].Id}");
            }

            // ==========================================
            // [测试 9C] 反馈强化与自然衰减遗忘
            // ==========================================
            // 给 mem_help_event 反馈 "success"
            memProvider.ProvideFeedback(laotie, "mem_help_event", "success");

            // 自然物理推演：过 12 个时辰
            TimeManager.Instance.AdvanceTime(48); // 12时辰 = 48刻

            // 执行衰减判定
            memProvider.ProcessHourlyDecay(12f);

            // 验证结果：
            // mem_sleep_event 初始强度为 0.3，未被使用经历 12时辰闲置衰减：
            // decay = (0.01[基础] + 0.02[闲置]) * 12 = 0.36f -> 强度降到 0f (<=0.1)，应当被自动遗忘销毁
            if (graph.NodeExists("mem_sleep_event"))
            {
                throw new Exception("[测试 9C-1] 闲置且弱强度的记忆应该被客观遗忘，但节点未被销毁！");
            }

            // mem_help_event 应该依然存在
            if (!graph.NodeExists("mem_help_event"))
            {
                throw new Exception("[测试 9C-2] 强记忆在使用强化后不应被遗忘，但节点被误删了！");
            }

            // ==========================================
            // [测试 9D] 记忆主动抑制
            // ==========================================
            // 对 mem_help_event 启用抑制
            memProvider.SuppressMemory(laotie, "mem_help_event");

            // 检索全表，因为 mem_help_event 被抑制，其检索强度权重急剧降低，排序应该掉落到 mem_steal_event 之后！
            var suppressedList = memProvider.GetMemories(laotie);
            if (suppressedList[0].Id != "mem_steal_event" || suppressedList[1].Id != "mem_help_event")
            {
                throw new Exception($"[测试 9D-1] 主动抑制后的检索排序未发生权重下落，第一为 {suppressedList[0].Id}");
            }

            // 释放抑制
            memProvider.ReleaseSuppression(laotie, "mem_help_event");

            // ==========================================
            // [测试 9E] 记忆物理载体附着
            // ==========================================
            // 将 mem_steal_event 附着在井地块 loc_well
            graph.ApplyChange(new WorldChange
            {
                Type = ChangeType.AddEdge,
                SourceId = locWellId,
                TargetId = "mem_steal_event",
                Relation = "carries_memory",
                Category = "knowledge"
            });

            var carrierMems = memProvider.GetMemoriesAtLocation(locWellId);
            if (carrierMems.Count != 1 || carrierMems[0].Id != "mem_steal_event")
            {
                throw new Exception("[测试 9E-1] 地点记忆载体附着边关联获取失败！");
            }

            // ==========================================
            // [测试 9F] 跨轮回蒸馏转换
            // ==========================================
            // 重置前强度：
            // mem_steal_event = 1.0f
            // mem_help_event = 1.0f (0.9 + 成功反馈 0.12 = 1.0f)
            // 模拟时空轮回重置！
            MemoryResidueConverter.ProcessLoopReset(graph);

            // 验证跨轮回记忆：强度均乘上了折算率 (高保真残余 0.5f，强度变为 0.5f)
            GraphNode rSteal = graph.GetNode("mem_steal_event");
            GraphNode rHelp = graph.GetNode("mem_help_event");

            if (rSteal.GetNumericProp("strength") != 0.5f || rHelp.GetNumericProp("strength") != 0.5f)
            {
                throw new Exception($"[测试 9F-1] 轮回转换后，强度蒸发数值不匹配，steal 强度为 {rSteal.GetNumericProp("strength")}");
            }
            if (rSteal.GetStringProp("residue_quality", "") != "high" || rSteal.GetNumericProp("is_residue") != 1f)
            {
                throw new Exception("[测试 9F-2] 轮回后记忆未能被正确打上 Residue 残余标记！");
            }

            // ==========================================
            // [测试 9G] 记忆社交共享传播
            // ==========================================
            // 建立老铁到阿旺的关系 comrade_of 边，权重极佳 0.8f
            graph.ApplyChange(new WorldChange
            {
                Type = ChangeType.AddEdge,
                SourceId = laotie,
                TargetId = awang,
                Relation = "comrade_of",
                Category = "social",
                FloatValue = 0.8f
            });

            // 老铁向阿旺警告 “玩家偷窃” 这条轮回残余记忆
            var shareEvt = MemoryPropagation.PropagateMemory(graph, laotie, awang, "mem_steal_event", ShareMotivation.Warning);

            if (shareEvt == null)
            {
                throw new Exception("[测试 9G-1] 社交分享事件构建执行失败！");
            }
            // 验证：阿旺身上应该收到了传播生成的克隆记忆 (由于关系极好且属于 accepted/partial，阿旺身上应产生了带有 mem_prop_ 的节点)
            if (shareEvt.Result == MemoryShareResult.Rejected)
            {
                throw new Exception("[测试 9G-2] 极佳的社交关系和高额情绪，传播被直接 Rejected，数值判定存疑。");
            }

            if (string.IsNullOrEmpty(shareEvt.ResultingMemoryId) || !graph.NodeExists(shareEvt.ResultingMemoryId))
            {
                throw new Exception("[测试 9G-3] 传播成功，但接收者 NPC 身上未能产生克隆记忆节点！");
            }

            // 验证警告后效：阿旺的 alert_level 应该在收到 Warning 后，增加了 30f
            float postAlert = graph.GetNode(awang).GetNumericProp("alert_level");
            if (postAlert != 30f)
            {
                throw new Exception($"[测试 9G-4] 警告传播动机的 NPC 警觉度反馈挂钩失效: alert_level 实际为 {postAlert}");
            }

            Debug.Log("✔ [测试 9] 记忆层（Memory Layer）与轮回社交传播完整闭联调通过！");
        }

        private void RunPerceptionAndMemoryOptimizationTest()
        {
            Debug.Log("➡ [测试 10] 开始验证感官主动联想、垃圾零分配对象池与气体风向位移漂移...");

            graph.Clear();
            SignalSystem.Instance.Clear();

            // 1. 初始化引擎与提供者
            RuleEngine.Instance.ClearAllRules();
            RuleEngine.Instance.Initialize(graph);

            HybridPerceptionProvider provider = new HybridPerceptionProvider();
            MemoryProvider memProvider = new MemoryProvider();

            // 2. 创建配置和地块 loc_west (x=0,y=0) outdoor, loc_east (x=10,y=0) outdoor
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "world_rules_config", StringValue = "Config" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "world_state", StringValue = "State" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_state", Key = "wind_force", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_state", Key = "wind_angle", FloatValue = 0f });
            TimeManager.Instance.RollbackTime(new GameTime(1, 0, 0));

            string locWest = "loc_west";
            string locEast = "loc_east";
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = locWest, NodeType = "Location", Category = "location" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = locWest, Key = "x", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = locWest, Key = "y", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = locWest, Tag = "location" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = locWest, Tag = "outdoor" });

            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = locEast, NodeType = "Location", Category = "location" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = locEast, Key = "x", FloatValue = 10f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = locEast, Key = "y", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = locEast, Tag = "location" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = locEast, Tag = "outdoor" });

            // 连边
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddEdge, SourceId = locWest, TargetId = locEast, EdgeCategory = "connected_to" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddEdge, SourceId = locEast, TargetId = locWest, EdgeCategory = "connected_to" });

            // 创建老铁和玩家
            string laotie = "npc_laotie";
            string player = "player";
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = laotie, NodeType = "Character", Category = "character" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = laotie, Key = "vision_distance", FloatValue = 20f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = laotie, Key = "hearing_distance", FloatValue = 15f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddEdge, SourceId = laotie, TargetId = locWest, EdgeCategory = "located_in" });

            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = player, NodeType = "Character", Category = "character" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = player, Key = "x", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = player, Key = "y", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddEdge, SourceId = player, TargetId = locWest, EdgeCategory = "located_in" });

            // ==========================================
            // [测试 10A] 主动感官联想测试
            // ==========================================
            // 先写入老铁关于 player stole 偷窃的深刻记忆
            MemoryNode mem = new MemoryNode
            {
                Id = "mem_steal_record",
                SubjectId = "player",
                VerbType = "stole",
                Context = "玩家偷了铁器",
                Strength = 0.8f,
                Importance = 0.6f,
                CreatedAt = TimeManager.Instance.CurrentTime
            };
            memProvider.AddMemory(laotie, mem);

            // 获取老铁的感知
            var firstRes = provider.GetPerception(laotie);

            // 验证：感知结果里的信号集中，应自动由看到 player 实体唤醒了 "cognitive" 信号！
            GameSignal foundCog = firstRes.PerceivedSignals.Find(s => s.SignalType == "cognitive");
            if (foundCog == null)
            {
                throw new Exception("[测试 10A-1] 当看到玩家时，感官未能主动联想并唤醒对应的认知信号！");
            }
            if (foundCog.Payload["verb_type"] != "stole" || foundCog.EmitterId != "mem_steal_record")
            {
                throw new Exception($"[测试 10A-2] 唤醒的认知信号内容不符，Emitter: {foundCog.EmitterId}");
            }

            // ==========================================
            // [测试 10B] 池化回收与失效联动
            // ==========================================
            // 当老铁发生记忆反馈更新时，它的感知缓存应该被自动 Invalidate 联动失效！
            // 反馈 success
            memProvider.ProvideFeedback(laotie, "mem_steal_record", "success");

            // 再次获取感知，期望返回一个全新计算的实例，而不是老缓存实例
            var secondRes = provider.GetPerception(laotie);
            if (firstRes == secondRes)
            {
                throw new Exception("[测试 10B-1] 记忆库更新后，感知缓存未能自动联动失效！");
            }

            // ==========================================
            // [测试 10C] 气体物理风场位移漂移测试
            // ==========================================
            // 设置大风：wind_force = 5.0f, wind_angle = 0f (由西向东吹)
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_state", Key = "wind_force", FloatValue = 5.0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_state", Key = "wind_angle", FloatValue = 0f });

            // 在 loc_west (西边地块) 发射 100f 的毒瘴信号 miasma
            GameSignal miasma = PerceptionPool.GetSignal();
            miasma.SignalId = "sig_miasma_west";
            miasma.EmitterId = "swamp_decay";
            miasma.LocationId = locWest;
            miasma.SignalType = "miasma";
            miasma.Intensity = 100f;
            miasma.LifeTimeKe = 10f;
            SignalSystem.Instance.EmitSignal(graph, miasma);

            // 触发 1 Ke 的生命周期更新，触发大风漂移 (漂移概率 = 5 * 0.15 = 75%)
            // 为了排除 25% 随机不通过，我们在这里连跑数次 Update 或通过指定大风力 (如 7f 概率 100%) 确保 100% 漂移
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_state", Key = "wind_force", FloatValue = 7.0f }); // 7f * 0.15 = 105% 概率

            SignalSystem.Instance.UpdateSignals(1f);

            // 验证：loc_east (东边地块，顺风向) 应当被吹入了转移的 miasma 信号！
            var eastSigs = SignalSystem.Instance.GetSignalsAtLocation(locEast);
            if (eastSigs.Count != 1 || eastSigs[0].SignalType != "miasma")
            {
                throw new Exception("[测试 10C-1] 气体毒瘴信号未能成功漂移至顺风地块！");
            }
            // 转移了 50% 强度 (100 -> 50)，由于有寿命扣减（本处只算转移，新生成的信号强度正是 50f）
            if (eastSigs[0].Intensity != 50f)
            {
                throw new Exception($"[测试 10C-2] 漂移转移强度错误: {eastSigs[0].Intensity}，期望 50.0");
            }

            // 验证西边地块原强度：100 - 50 = 50f
            var westSigs = SignalSystem.Instance.GetSignalsAtLocation(locWest);
            if (westSigs[0].Intensity != 50f)
            {
                throw new Exception($"[测试 10C-3] 漂移后源地块信号扣减错误: {westSigs[0].Intensity}，期望 50.0");
            }

            Debug.Log("✔ [测试 10] 感官主动联想、垃圾零分配对象池与气体风向位移漂移联调通过！");
        }

        private void RunExecutionLayerTest()
        {
            Debug.Log("➡ [测试 11] 开始验证执行层（行为拆解、分层寻路、物理执行与紧急响应）...");

            graph.Clear();

            // 1. 初始化引擎与模块
            RuleEngine.Instance.ClearAllRules();
            RuleEngine.Instance.Initialize(graph);

            ActionConfidence confidence = new ActionConfidence();
            confidence.Clear(); // 保证测试初始干净
            ActionSelector selector = new ActionSelector(confidence);

            // 2. 创建配置和基础节点
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "world_rules_config", StringValue = "Config" });

            // 创建地块通道
            string locWell = "loc_well";
            string locForest = "loc_forest";
            string locSquare = "loc_square";

            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = locWell, NodeType = "Location", Category = "location" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = locWell, Key = "x", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = locWell, Key = "y", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = locWell, Tag = "location" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = locWell, Tag = "road" }); // 干燥大路

            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = locForest, NodeType = "Location", Category = "location" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = locForest, Key = "x", FloatValue = 10f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = locForest, Key = "y", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = locForest, Tag = "location" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = locForest, Tag = "forest" }); // 森林小路

            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = locSquare, NodeType = "Location", Category = "location" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = locSquare, Key = "x", FloatValue = 20f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = locSquare, Key = "y", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = locSquare, Tag = "location" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = locSquare, Tag = "road" }); // 干燥大路

            // 单线连接
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddEdge, SourceId = locWell, TargetId = locForest, EdgeCategory = "connected_to" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddEdge, SourceId = locForest, TargetId = locWell, EdgeCategory = "connected_to" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddEdge, SourceId = locForest, TargetId = locSquare, EdgeCategory = "connected_to" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddEdge, SourceId = locSquare, TargetId = locForest, EdgeCategory = "connected_to" });

            // 创建老铁 NPC
            string laotie = "npc_laotie";
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = laotie, NodeType = "Character", Category = "character" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = laotie, Key = "x", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = laotie, Key = "y", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = laotie, Key = "stamina", FloatValue = 100f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = laotie, Key = "priority_level", FloatValue = 80f }); // 高优先级
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddEdge, SourceId = laotie, TargetId = locWell, EdgeCategory = "located_in" });

            // 创建小铁镐道具，给老铁装备owns边
            string pickaxe = "item_pickaxe";
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = pickaxe, NodeType = "Item", Category = "equipment" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = pickaxe, Tag = "pickaxe" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddEdge, SourceId = laotie, TargetId = pickaxe, EdgeCategory = "owns" });

            // ==========================================
            // [测试 11A] 行为拆解与信心值反馈
            // ==========================================
            // 创建候选原子动作
            List<ActionData> candidates = new List<ActionData>
            {
                new ActionData { ActionId = "rest_act", Type = ActionType.Rest, BaseScore = 30f, StaminaCost = 0f, MinDistance = 0f, MaxDistance = 100f },
                new ActionData { ActionId = "gather_act", Type = ActionType.Gather, BaseScore = 80f, StaminaCost = 10f, MinDistance = 0f, MaxDistance = 3f, PredecessorActionId = "move_to" },
                new ActionData { ActionId = "smelt_act", Type = ActionType.Smelt, BaseScore = 90f, StaminaCost = 20f, MinDistance = 0f, MaxDistance = 2f }
            };
            // 设定 gather_act 需要 pickaxe 装备，smelt_act 需要 furnace 环境
            candidates[1].RequiredTags.Add("pickaxe");
            candidates[2].RequiredTags.Add("furnace");

            // 动机为 gather
            var selected = selector.SelectAction(graph, laotie, "gather", "player", candidates, "move_to");
            if (selected == null || selected.ActionId != "gather_act")
            {
                throw new Exception("[测试 11A-1] 动作选择失败，期望拆解出 gather_act！");
            }

            // 经验信心值成功反馈
            confidence.RecordOutcome(laotie, "gather_act", true);
            float afterConfidence = confidence.GetConfidence(laotie, "gather_act");
            if (Mathf.Abs(afterConfidence - 1.05f) > 0.01f)
            {
                throw new Exception($"[测试 11A-2] 信心值成功反馈公式错误，当前为 {afterConfidence}");
            }

            // 校验持久化，重新加载 confidence，数据应依然完好
            ActionConfidence confidenceReload = new ActionConfidence();
            if (Mathf.Abs(confidenceReload.GetConfidence(laotie, "gather_act") - 1.05f) > 0.01f)
            {
                throw new Exception("[测试 11A-3] 信心值 JSON 本地持久化保存与加载失效！");
            }

            // ==========================================
            // [测试 11B] 战术寻路与导航共线平滑
            // ==========================================
            NavigationPlanner navPlanner = new NavigationPlanner();
            Vector2 preciseTarget = new Vector2(20.5f, 0.2f); // 广场上的玩家位置

            // 战术 A* + 导航路点
            var path = navPlanner.PlanDetailedPath(graph, laotie, locWell, locSquare, preciseTarget);

            // 验证经过地块：loc_well -> loc_forest -> loc_square
            if (path.TraversedLocationIds.Count != 3)
            {
                throw new Exception($"[测试 11B-1] 战术层通道规划路径数不对，为 {path.TraversedLocationIds.Count}");
            }

            // 验证共线平滑：(0,0), (10,0), (20,0) 与最终坐标几乎在同一直线上。
            // 期望平滑后：只保留起终点 (0,0) -> 最终点 (20.5f, 0.2f)！
            // 验证路点精简为 2 个点！
            if (path.Waypoints.Count != 2)
            {
                throw new Exception($"[测试 11B-2] 导航层共线化简平滑失效！化简后点数: {path.Waypoints.Count}，期望 2");
            }

            // ==========================================
            // [测试 11C] 物理执行与上下文材质/LOD
            // ==========================================
            PhysicsConfig physConfig = new PhysicsConfig();
            MotionController motion = new MotionController(physConfig);
            ContextAwareness context = new ContextAwareness();
            AnimationCoordinator anim = new AnimationCoordinator(physConfig);

            // 设定地块材质：loc_well 设为湿泥地 wet_mud
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = locWell, Tag = "wet_mud" });
            float mudSpeedMult = context.EvaluateSpeedMultiplier(graph, locWell);
            if (mudSpeedMult != 0.5f)
            {
                throw new Exception($"[测试 11C-1] 上下文湿泥地减速评估失效: {mudSpeedMult}");
            }

            // 设定地块大坡度：slope = 20f
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = locWell, Key = "slope", FloatValue = 20f });
            float slopeSpeedMult = context.EvaluateSpeedMultiplier(graph, locWell);
            // 0.5 * 0.6 = 0.3f
            if (Mathf.Abs(slopeSpeedMult - 0.3f) > 0.01f)
            {
                throw new Exception($"[测试 11C-2] 大斜坡爬坡减速评估错误: {slopeSpeedMult}");
            }
            if (context.GetSlopeClimbState(graph, locWell) != "climbing")
            {
                throw new Exception("[测试 11C-3] 爬坡地形状态识别失败！");
            }

            // 测试动画 LOD
            anim.UpdateAnimationState(5f, 1.0f); // 5米 LOD 0
            if (anim.CurrentAnimationState != "Walk" || anim.LastUpdateFrame != 1f)
            {
                throw new Exception($"[测试 11C-4] LOD 0 满帧率动画匹配错误，状态: {anim.CurrentAnimationState}");
            }

            anim.UpdateAnimationState(35f, 1.0f); // 35米 LOD 2
            if (anim.CurrentAnimationState != "LOD_Sleep")
            {
                throw new Exception($"[测试 11C-5] LOD 2 动画完全睡眠失效，状态: {anim.CurrentAnimationState}");
            }

            // ==========================================
            // [测试 11D] 执行指令缓冲与并行动作冲突仲裁
            // ==========================================
            ExecutionBuffer buffer = new ExecutionBuffer();

            // 写入两个移动指令
            buffer.Enqueue(new PhysicsCommand { CommandId = "cmd_move_1", Type = ActionType.Move });
            buffer.Enqueue(new PhysicsCommand { CommandId = "cmd_move_2", Type = ActionType.Move });

            // 写入一个攻击指令，期望把队列里的所有移动指令完全清空（冲突仲裁）
            buffer.Enqueue(new PhysicsCommand { CommandId = "cmd_attack_1", Type = ActionType.Attack });

            if (buffer.Count != 1 || buffer.Peek().CommandId != "cmd_attack_1")
            {
                throw new Exception($"[测试 11D-1] 指令缓冲并行动作冲突仲裁失败！剩余数: {buffer.Count}");
            }

            // ==========================================
            // [测试 11E] 紧急响应通道优先级打断
            // ==========================================
            EmergencyChannel emergency = new EmergencyChannel(motion, buffer);

            // 老铁正在跑动，速度为 3.0f
            motion.CurrentVelocity = new Vector2(3.0f, 0f);

            // 请求 L0_Damage 伤害打断
            bool successInt = emergency.RequestInterrupt(InterruptPriority.L0_Damage);
            if (!successInt || emergency.CurrentState != InterruptPriority.L0_Damage)
            {
                throw new Exception("[测试 11E-1] L0 伤害打断请求被错误拒绝！");
            }

            // 验证后果：速度被清零，动作队列被清空
            if (motion.CurrentVelocity != Vector2.zero)
            {
                throw new Exception("[测试 11E-2] 紧急打断发生后，物理运动控制器速度未能瞬时清零！");
            }
            if (buffer.Count != 0)
            {
                throw new Exception("[测试 11E-3] 紧急打断发生后，执行队列未能清空！");
            }

            Debug.Log("✔ [测试 11] 执行层（行为拆解、分层寻路、物理执行与紧急响应）联调通过！");
        }

        private void RunStateSyncTest()
        {
            Debug.Log("➡ [测试 12] 开始验证状态同步器（事件溯源、轻量投影、偏差检测与平滑校正）...");

            graph.Clear();

            // 1. 初始化模块
            RuleEngine.Instance.ClearAllRules();
            RuleEngine.Instance.Initialize(graph);

            var eventBuffer = new Guishan.Execution.StateSync.EventBuffer();
            var projector = new Guishan.Execution.StateSync.StateProjector();
            var consumer = new Guishan.Execution.StateSync.EventConsumer(eventBuffer, projector);
            var detector = new Guishan.Execution.StateSync.DesyncDetector();
            var corrector = new Guishan.Execution.StateSync.CorrectionHandler(eventBuffer, detector);
            var resetter = new Guishan.Execution.StateSync.EpochResetter(eventBuffer, corrector, projector);

            // 2. 创建配置和基础地块 (loc_well at x=0,y=0, loc_square at x=10,y=0, loc_mine at x=20,y=0)
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "world_rules_config", StringValue = "Config" });

            string locWell = "loc_well";
            string locSquare = "loc_square";
            string locMine = "loc_mine";

            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = locWell, NodeType = "Location", Category = "location" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = locWell, Key = "x", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = locWell, Key = "y", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = locWell, Tag = "location" });

            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = locSquare, NodeType = "Location", Category = "location" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = locSquare, Key = "x", FloatValue = 10f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = locSquare, Key = "y", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = locSquare, Tag = "location" });

            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = locMine, NodeType = "Location", Category = "location" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = locMine, Key = "x", FloatValue = 20f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = locMine, Key = "y", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = locMine, Tag = "location" });

            // 创建老铁 NPC，初始位于 loc_well
            string laotie = "npc_laotie";
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = laotie, NodeType = "Character", Category = "character" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = laotie, Key = "x", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = laotie, Key = "y", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = laotie, Key = "stamina", FloatValue = 100f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = laotie, Key = "corruption", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddEdge, SourceId = laotie, TargetId = locWell, EdgeCategory = "located_in" });

            // ==========================================
            // [测试 12A] 高频 MoveEvent 投影与 1秒/10次 批处理同步
            // ==========================================
            // Enqueue 两个位移事件，移动到 (2,0)
            eventBuffer.TryEnqueue(new Guishan.Execution.StateSync.NPCBehaviorEvent
            {
                EventId = "evt_mv_1",
                NpcId = laotie,
                Type = Guishan.Execution.StateSync.NPCEventType.Move,
                StartPos = new Vector2(0f, 0f),
                EndPos = new Vector2(1f, 0f),
                Timestamp = 0.1f
            });
            eventBuffer.TryEnqueue(new Guishan.Execution.StateSync.NPCBehaviorEvent
            {
                EventId = "evt_mv_2",
                NpcId = laotie,
                Type = Guishan.Execution.StateSync.NPCEventType.Move,
                StartPos = new Vector2(1f, 0f),
                EndPos = new Vector2(2f, 0f),
                Timestamp = 0.2f
            });

            // 消费事件
            consumer.UpdateConsume(graph);

            // 验证投影 Cache：坐标已经更新为 (2,0)
            var cacheState = projector.GetState(laotie);
            if (cacheState == null || cacheState.Position.x != 2f)
            {
                throw new Exception($"[测试 12A-1] 内存状态投影 Cache 坐标未被成功更新！实际为 {cacheState?.Position}");
            }

            // 验证批处理：时间没到 1 秒，变化次数没到 10 次，图数据库中老铁节点的 x 依旧是初始值 0f
            GraphNode dbNpc = graph.GetNode(laotie);
            if (dbNpc.GetNumericProp("x") != 0f)
            {
                throw new Exception("[测试 12A-2] 高频位移被错误地高频写入了图数据库！批处理过滤失效。");
            }

            // 累加修改次数超过 10 次，触发 BatchSync
            for (int i = 0; i < 9; i++)
            {
                eventBuffer.TryEnqueue(new Guishan.Execution.StateSync.NPCBehaviorEvent
                {
                    EventId = $"evt_mv_batch_{i}",
                    NpcId = laotie,
                    Type = Guishan.Execution.StateSync.NPCEventType.Move,
                    StartPos = new Vector2(2f, 0f),
                    EndPos = new Vector2(2.5f, 0f),
                    Timestamp = 0.3f + i * 0.1f
                });
            }
            consumer.UpdateConsume(graph);
            projector.UpdateBatchSync(graph, 0.5f); // 此时变动数累积已超 10 次

            // 验证：坐标已成功同步刷入图数据库 NPC 节点中！
            dbNpc = graph.GetNode(laotie);
            if (dbNpc.GetNumericProp("x") != 2.5f)
            {
                throw new Exception($"[测试 12A-3] 累积 10 次变动后，状态投影未能批量同步写入图数据库！图 x 值为 {dbNpc.GetNumericProp("x")}");
            }

            // ==========================================
            // [测试 12B] 跨区域检测与回调
            // ==========================================
            bool regionChangedTriggered = false;
            string oldR = "", newR = "";
            projector.OnRegionChanged += (npc, o, n) =>
            {
                regionChangedTriggered = true;
                oldR = o;
                newR = n;
            };

            // 发送跨地块 Move 事件 (从 loc_well 走到 loc_square 附近 x=10)
            eventBuffer.TryEnqueue(new Guishan.Execution.StateSync.NPCBehaviorEvent
            {
                EventId = "evt_mv_region",
                NpcId = laotie,
                Type = Guishan.Execution.StateSync.NPCEventType.Move,
                StartPos = new Vector2(2.5f, 0f),
                EndPos = new Vector2(10f, 0f),
                Timestamp = 1.0f
            });
            consumer.UpdateConsume(graph);

            // 验证：关系边位于 located_in 已经由 loc_well 移至 loc_square，且触发事件
            if (!regionChangedTriggered || oldR != locWell || newR != locSquare)
            {
                throw new Exception($"[测试 12B-1] 跨地块区域变更判定与事件触发失败！old: {oldR}, new: {newR}");
            }
            var locatedEdges = graph.GetOutEdges(laotie, "located_in");
            if (locatedEdges.Count != 1 || locatedEdges[0].TargetId != locSquare)
            {
                throw new Exception("[测试 12B-2] 跨区域后，图数据库中的 located_in 连边未能同步重置！");
            }

            // ==========================================
            // [测试 12C] 心智重大动作事件 HAS_PERFORMED 追加
            // ==========================================
            eventBuffer.TryEnqueue(new Guishan.Execution.StateSync.NPCBehaviorEvent
            {
                EventId = "evt_action_end_1",
                NpcId = laotie,
                Type = Guishan.Execution.StateSync.NPCEventType.ActionEnd,
                ActionId = "gather_act",
                ActionSuccess = true,
                Timestamp = 1.2f
            });
            consumer.UpdateConsume(graph);

            // 验证：只追加事件图节点创建，存在 has_performed 连边
            var performedEdges = graph.GetOutEdges(laotie, "has_performed");
            if (performedEdges.Count != 1)
            {
                throw new Exception($"[测试 12C-1] 动作结束的重大事件未能在图数据库中追加！");
            }
            GraphNode evtNode = graph.GetNode(performedEdges[0].TargetId);
            if (evtNode.GetStringProp("action_id", "") != "gather_act" || evtNode.GetNumericProp("success") != 1f)
            {
                throw new Exception("[测试 12C-2] 追加的行为事件图节点属性错误！");
            }

            // ==========================================
            // [测试 12D] 污染数值阈值跨越回调
            // ==========================================
            bool thresholdTriggered = false;
            float thresholdVal = 0f;
            projector.OnNPCVitalCrossedThreshold += (npc, type, val) =>
            {
                if (type == "corruption")
                {
                    thresholdTriggered = true;
                    thresholdVal = val;
                }
            };

            // 发送 VitalChange 事件，使污染度从 0f 突变到 0.45f (越过 0.3f 阈值)
            eventBuffer.TryEnqueue(new Guishan.Execution.StateSync.NPCBehaviorEvent
            {
                EventId = "evt_vital_1",
                NpcId = laotie,
                Type = Guishan.Execution.StateSync.NPCEventType.VitalChange,
                VitalType = "corruption",
                NewValue = 0.45f,
                Timestamp = 1.5f
            });
            consumer.UpdateConsume(graph);

            if (!thresholdTriggered || thresholdVal != 0.3f)
            {
                throw new Exception($"[测试 12D-1] 污染数值向上跨越阈值回调失败！值: {thresholdVal}");
            }

            // ==========================================
            // [测试 12E] 偏差失步检测与防抖动平滑校正
            // ==========================================
            // Cache 坐标当前是 (10,0)。我们设置 Unity 物理实体坐标为 (15,0) (偏差为 5.0m)
            Vector2 cachePos = cacheState.Position; // (10,0)
            Vector2 unityPos = new Vector2(15f, 0f);

            // deltaTime 推进 0.6 秒 (大于 desync 0.5s 阈值)
            bool isDesync = detector.DetectDesync(cachePos, unityPos, 0.6f);
            if (!isDesync)
            {
                throw new Exception("[测试 12E-1] 大幅度且超时偏离未能被失步检测器拦截判定！");
            }

            // 进行偏差校正
            bool isHardTeleport;
            Vector2 nextPos = corrector.ExecuteCorrection(laotie, unityPos, cachePos, 0.1f, 2.0f, out isHardTeleport);

            // 验证：因为初次，应当使用 SmoothDamp 平滑过渡，位置靠近 (10,0) 但不等于 (10,0)
            if (isHardTeleport || nextPos.x == 10f || nextPos.x >= 15f)
            {
                throw new Exception($"[测试 12E-2] 初次偏差校正应该为平滑 SmoothDamp 拉回，当前位置: {nextPos.x}");
            }
            // 验证事件流里写入了 CorrectionEvent
            if (eventBuffer.Count != 1)
            {
                throw new Exception("[测试 12E-3] 触发失步校正后，未能成功入队 CorrectionEvent 历史事件！");
            }

            // 模拟高频抖动：10秒内连续校正超过 5 次
            eventBuffer.Clear();
            corrector.ClearHistory();
            for (int i = 0; i < 5; i++)
            {
                corrector.ExecuteCorrection(laotie, unityPos, cachePos, 0.1f, 2.0f + i * 0.1f, out isHardTeleport);
            }

            // 第 6 次校正，期望触发防抖降级硬切 (Teleport)
            Vector2 teleportedPos = corrector.ExecuteCorrection(laotie, unityPos, cachePos, 0.1f, 2.6f, out isHardTeleport);
            if (!isHardTeleport || teleportedPos.x != 10f)
            {
                throw new Exception($"[测试 12E-4] 十秒内高频校正未能自动降级为强制硬切！teleport: {isHardTeleport}, pos: {teleportedPos.x}");
            }

            // ==========================================
            // [测试 12F] 轮回重置归位
            // ==========================================
            // 设置老铁在图数据库里的 spawn_location 连边指向 loc_mine (x=20,y=0)
            graph.ApplyChange(new WorldChange
            {
                Type = ChangeType.AddEdge,
                SourceId = laotie,
                TargetId = locMine,
                Relation = "spawn_location",
                Category = "location"
            });

            // 模拟时空轮回重置！
            Vector2 resetPos = resetter.HandleEpochReset(graph, laotie, 2); // 轮回 2

            // 验证老铁图数据库 x 坐标瞬间被重设为 20f
            GraphNode finalDbNpc = graph.GetNode(laotie);
            if (resetPos.x != 20f || finalDbNpc.GetNumericProp("x") != 20f)
            {
                throw new Exception($"[测试 12F-1] 轮回重置时未能强制重设老铁出生坐标！实际为 {finalDbNpc.GetNumericProp("x")}");
            }
            if (finalDbNpc.GetNumericProp("stamina") != 100f || finalDbNpc.GetNumericProp("corruption") != 0f)
            {
                throw new Exception("[测试 12F-2] 轮回重置时 NPC 体力与污染属性未还原归零！");
            }

            Debug.Log("✔ [测试 12] 状态同步器（事件溯源、轻量投影、偏差检测与平滑校正）联调通过！");
        }

        private void RunFeedbackLayerTest()
        {
            Debug.Log("➡ [测试 13] 开始验证心脑分离反馈层（多维信心、蓄力池扭曲、后悔修正及崩溃连锁）...");

            graph.Clear();

            // 1. 初始化反馈层与 NPC 注册
            var manager = Guishan.Brain.Feedback.FeedbackManager.Instance;
            manager.Clear();

            string laotie = "npc_laotie";
            string awang = "npc_awang";

            // 注册老铁（无心魔资质）与阿旺（有心魔资质）
            var configLaotie = new Guishan.Brain.Feedback.Config.NPCMindConfig { NpcId = laotie };
            var configAwang = new Guishan.Brain.Feedback.Config.NPCMindConfig
            {
                NpcId = awang,
                ConfidenceGainMultiplier = 0.3f,
                ConfidenceLossMultiplier = 0.4f,
                BaseTensionThreshold = 5.0f
            };

            manager.RegisterNPC(laotie, configLaotie);
            manager.RegisterNPC(awang, configAwang);

            var mindLaotie = manager.GetMind(laotie);
            var mindAwang = manager.GetMind(awang);

            mindLaotie.HasDemonQualification = false;
            mindAwang.HasDemonQualification = true; // 阿旺有资质

            // 图数据库初始化 NPC 节点
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = laotie, NodeType = "Character", Category = "character" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = laotie, Key = "corruption", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = laotie, Key = "gather_confidence", FloatValue = 0.5f });

            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = awang, NodeType = "Character", Category = "character" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = awang, Key = "corruption", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = awang, Key = "combat_confidence", FloatValue = 0.5f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = awang, Key = "world_trust", FloatValue = 0.8f });

            // ==========================================
            // [测试 13A] 无资质 NPC 简化路径与信心正常上升
            // ==========================================
            // 老铁执行采集动作成功
            manager.ProcessActionFeedback(
                graph,
                laotie,
                "act_laotie_gather_1",
                "gather",
                true,          // 物理成功
                "ore_iron",
                "loc_mine",
                20f,
                false,         // 未被打断
                null,
                1.0f           // 当前时间 1 秒
            );

            // 验证：老铁的采集信心正常上升且持久化写入图数据库
            if (mindLaotie.GatherConfidence <= 0.5f)
            {
                throw new Exception($"[测试 13A-1] 无资质 NPC 成功反馈后信心值未能上升！当前: {mindLaotie.GatherConfidence}");
            }
            GraphNode dbLaotie = graph.GetNode(laotie);
            if (dbLaotie.GetNumericProp("gather_confidence") != mindLaotie.GatherConfidence)
            {
                throw new Exception("[测试 13A-2] 信心值未能同步持久化写入图数据库！");
            }
            if (mindLaotie.TensionPool != 0f)
            {
                throw new Exception("[测试 13A-3] 无资质 NPC 错误地运行了第3层扭曲蓄力池！");
            }

            // ==========================================
            // [测试 13B] 有资质 NPC 蓄力池注入与扭曲触发（结果翻转与错认）
            // ==========================================
            // 设定阿旺受高污染影响 (0.8f)，使其扭曲触发阈值降低为 5.0 - (0.8 * 4.0) = 1.8f
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = awang, Key = "corruption", FloatValue = 0.8f });
            mindAwang.CurrentCorruption = 0.8f;

            // 给阿旺发送一个战斗失败打断事件，高能消耗，注入蓄力池
            // 注入量计算：强度 0.9 * 权重 1.5 * 污染折合 = 大于 1.8f 阈值
            manager.ProcessActionFeedback(
                graph,
                awang,
                "act_awang_combat_1",
                "combat",
                false,          // 物理失败
                laotie,         // 交互对象为老铁
                "loc_square",
                80f,            // 高消耗
                true,           // 被打断
                null,
                2.0f            // 当前时间 2 秒
            );

            // 验证：扭曲被触发！
            // 1. 结果翻转：物理失败在主观中翻转为成功，所以阿旺的战斗信心不降反升！
            if (mindAwang.CombatConfidence <= 0.5f)
            {
                throw new Exception($"[测试 13B-1] 有资质 NPC 蓄力扭曲后，结果翻转失败！信心不升反降: {mindAwang.CombatConfidence}");
            }
            // 2. 蓄力池泄洪：保留 20%
            if (mindAwang.TensionPool >= 1.8f)
            {
                throw new Exception($"[测试 13B-2] 扭曲触发后蓄力池泄洪失败！当前值: {mindAwang.TensionPool}");
            }
            // 3. 对象错认：阿旺对老铁产生了幻觉错认
            var halluEdges = graph.GetOutEdges(awang, "has_hallucination");
            if (halluEdges.Count != 1)
            {
                throw new Exception("[测试 13B-3] 对象错认未能在感知层图数据库中生成幻觉关系边！");
            }
            GraphNode halluNode = graph.GetNode(halluEdges[0].TargetId);
            if (halluNode.GetStringProp("description", "") != "monster_inner_demon")
            {
                throw new Exception("[测试 13B-4] 幻觉节点的错认实体描述错误！");
            }

            // ==========================================
            // [测试 13C] 后悔修正 (信心向物理事实回调)
            // ==========================================
            // 上一步因为扭曲导致信心异常上升。阿旺已经注册了后悔待办。
            // 我们在测试中将后悔触发时间强行设定为 5.0 秒，并在时间 6.0 秒触发 UpdateMinds
            float originalConf = mindAwang.CombatConfidence;
            float originalDelta = mindAwang.RegretOriginalDelta;

            mindAwang.RegretTriggerTime = 5.0f;

            // 触发心跳
            manager.UpdateMinds(graph, 6.0f, 1.0f);

            // 验证：阿旺的战斗信心向物理事实（失败方向）回调了 Delta 的 20%
            float newAwangConf = mindAwang.CombatConfidence;
            float changeGap = originalConf - newAwangConf; // 应该下降
            if (changeGap <= 0f)
            {
                throw new Exception($"[测试 13C-1] 后悔修正未能将信心向物理事实方向回调！新值: {newAwangConf}");
            }
            if (mindAwang.HasPendingRegret)
            {
                throw new Exception("[测试 13C-2] 后悔修正触发后未能正确清除待办寄存器！");
            }

            // ==========================================
            // [测试 13D] 崩溃连锁（万物皆敌）与玩家安抚解除
            // ==========================================
            // 阿旺信任度极低跌破 0.15 阈值
            mindAwang.WorldTrust = 0.10f;

            // 触发一次普通的失败事件更新，检测崩溃连锁
            manager.ProcessActionFeedback(
                graph,
                awang,
                "act_awang_combat_2",
                "combat",
                false,
                null,
                "loc_square",
                10f,
                false,
                null,
                7.0f
            );

            if (!mindAwang.IsEnemyToAll)
            {
                throw new Exception("[测试 13D-1] 世界信任度过低时未能触发【万物皆敌】崩溃连锁状态！");
            }

            // 执行玩家安抚
            manager.ResolveBreakdownByPlayer(graph, awang);

            if (mindAwang.IsEnemyToAll || mindAwang.WorldTrust < 0.3f)
            {
                throw new Exception($"[测试 13D-2] 玩家安抚后未能解除万物皆敌崩溃状态或信任度未还原！当前信任度: {mindAwang.WorldTrust}");
            }

            // ==========================================
            // [测试 13E] 轮回重置非持久化心智清空
            // ==========================================
            mindAwang.TensionPool = 3.5f;
            mindAwang.ConsecutiveNegativeEvents = 4;

            manager.OnEpochReset(graph);

            if (mindAwang.TensionPool != 0f || mindAwang.ConsecutiveNegativeEvents != 0 || mindAwang.IsEnemyToAll)
            {
                throw new Exception("[测试 13E-1] 轮回重置时未能完全清除非持久化心脑寄存器状态！");
            }

            Debug.Log("✔ [测试 13] 心脑分离反馈层（多维信心、蓄力池扭曲、后悔及崩溃连锁）联调通过！");
        }

        private void RunPlanningLayerTest()
        {
            Debug.Log("➡ [测试 14] 开始验证规划层（GOAP规划器、分层任务分解、配置驱动与局部重构）...");

            graph.Clear();

            // 1. 初始化规划层管理器并加载静态配置 Fallback
            var manager = Guishan.Brain.Planning.PlanningManager.Instance;
            manager.Clear();
            manager.InitializeConfigsFallback();

            string laotie = "npc_laotie"; // 矿工 miner
            string awang = "npc_awang";   // 散户 villager

            // 注册 NPC
            manager.RegisterNPC(laotie, "miner");
            manager.RegisterNPC(awang, "villager");

            // 图数据库中创建 NPC 节点并打上类别标签
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = laotie, NodeType = "Character", Category = "character" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = laotie, Key = "npc_type", StringValue = "miner" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = laotie, Key = "has_tool_pickaxe", FloatValue = 1f }); // 老铁拥有镐子

            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = awang, NodeType = "Character", Category = "character" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = awang, Key = "npc_type", StringValue = "villager" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = awang, Key = "has_tool_pickaxe", FloatValue = 0f }); // 阿旺没有镐子

            // 创建全局状态节点，模拟地块
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "world_rules_config", StringValue = "Config" });

            // ==========================================
            // [测试 14A] Miner 角色偏好采矿 GOAP 规划动作链生成
            // ==========================================
            // 给老铁下发“获得御寒衣物”目标
            manager.SetGoal(laotie, new Guishan.Brain.Planning.Core.Goal("get_winter_clothing", 7));

            // 心跳驱动
            manager.UpdatePlanning(graph, 1.0f);

            var planLaotie = manager.GetPlanMemory(laotie).CurrentPlan;
            if (planLaotie == null || planLaotie.Status != Guishan.Brain.Planning.Core.PlanStatus.Active)
            {
                throw new Exception("[测试 14A-1] 老铁的目标分解与 GOAP 规划失败！未能生成活动计划。");
            }

            // 验证 Miner 规划序列：由于他是 miner 且有镐子，生成的计划必须是通过“开采”获得铁矿石！
            // 动作链应为：move_to_iron_mine -> mine_iron -> move_to_forge -> craft_armor
            if (planLaotie.Actions.Count != 4 ||
                planLaotie.Actions[0].ActionId != "move_to_iron_mine" ||
                planLaotie.Actions[1].ActionId != "mine_iron")
            {
                throw new Exception($"[测试 14A-2] 矿工 NPC 规划序列不符合预期！实际序列第一步为: {planLaotie.Actions[0].ActionId}, 第二步为: {planLaotie.Actions[1].ActionId}");
            }

            // ==========================================
            // [测试 14B] Villager 角色偏好交易 GOAP 规划动作链生成
            // ==========================================
            // 给阿旺下发“获得御寒衣物”目标
            manager.SetGoal(awang, new Guishan.Brain.Planning.Core.Goal("get_winter_clothing", 7));
            manager.UpdatePlanning(graph, 1.0f);

            var planAwang = manager.GetPlanMemory(awang).CurrentPlan;
            if (planAwang == null || planAwang.Status != Guishan.Brain.Planning.Core.PlanStatus.Active)
            {
                throw new Exception("[测试 14B-1] 阿旺的目标分解与 GOAP 规划失败！");
            }

            // 验证 Villager 规划序列：由于他是 villager 且没有镐子，开采成本极大，他必须通过“交易”获取铁矿！
            // 动作链应为：move_to_market -> trade_iron -> move_to_forge -> craft_armor
            if (planAwang.Actions.Count != 4 ||
                planAwang.Actions[0].ActionId != "move_to_market" ||
                planAwang.Actions[1].ActionId != "trade_iron")
            {
                throw new Exception($"[测试 14B-2] 散户 NPC 规划序列不符合交易偏好！实际序列第一步为: {planAwang.Actions[0].ActionId}, 第二步为: {planAwang.Actions[1].ActionId}");
            }

            // ==========================================
            // [测试 14C] 动作执行失败触发局部替换 (Plan Grafting)
            // ==========================================
            // 模拟老铁走到了矿山，开始执行 mine_iron
            manager.ReportComplete(laotie, "move_to_iron_mine", 5.0f);

            // 老铁在执行 mine_iron 时镐子断了，上报失败
            manager.ReportFailed(laotie, "mine_iron", "pickaxe_broken");

            // 验证：由于 mine_iron 有备选动作 trade_iron 且这是第一次失败
            // 系统应就地执行局部替换 (Plan Grafting)，把该动作改为 trade_iron
            var updatedPlanLaotie = manager.GetPlanMemory(laotie).CurrentPlan;
            if (updatedPlanLaotie.Actions[updatedPlanLaotie.CurrentIndex].ActionId != "trade_iron")
            {
                throw new Exception("[测试 14C-1] 动作执行失败后未能成功触发备选局部替换 (Plan Grafting)！");
            }
            if (updatedPlanLaotie.Status != Guishan.Brain.Planning.Core.PlanStatus.Active)
            {
                throw new Exception("[测试 14C-2] 局部替换发生后，计划被错误地中断或阻断了！");
            }

            // ==========================================
            // [测试 14D] 彻底失败触发重规划与冷却
            // ==========================================
            // 阿旺走到集市，开始执行交易
            manager.ReportComplete(awang, "move_to_market", 3.0f);

            // 模拟交易彻底失败 (例如集市关闭，且阿旺无备选)
            manager.ReportFailed(awang, "trade_iron", "market_closed");

            var updatedPlanAwang = manager.GetPlanMemory(awang).CurrentPlan;
            if (updatedPlanAwang.Status != Guishan.Brain.Planning.Core.PlanStatus.Abandoned)
            {
                throw new Exception("[测试 14D-1] 动作彻底失败后计划未能标记为 Abandoned 废弃！");
            }

            // 推进时间 5 秒 (越过 3.0s 的重规划冷却时间)
            manager.UpdatePlanning(graph, 7.0f);

            var replannedAwang = manager.GetPlanMemory(awang).CurrentPlan;
            // 此时由于没有采矿工具且集市关闭，阿旺无法达成，子目标 obtain_material 将标记为 blocked
            if (replannedAwang.Status != Guishan.Brain.Planning.Core.PlanStatus.Blocked)
            {
                throw new Exception("[测试 14D-2] 无法达成的目标重规划后未能正确报告 Blocked 阻断状态！");
            }

            // ==========================================
            // [测试 14E] 一键 JSON 序列化
            // ==========================================
            string json = JsonUtility.ToJson(manager.GetPlanMemory(laotie));
            if (string.IsNullOrEmpty(json) || !json.Contains("npc_laotie") || !json.Contains("get_winter_clothing"))
            {
                throw new Exception("[测试 14E-1] PlanMemory 一键序列化为 JSON 字符串失败或属性遗漏！");
            }

            Debug.Log("✔ [测试 14] 规划层（GOAP规划器、分层任务分解、配置驱动与局部重构）联调通过！");
        }

        private void RunNarrativeBeatTest()
        {
            Debug.Log("➡ [测试 15] 开始验证第7层：叙事节拍器（导演环境引导、强制打断与计划挂起还原）...");

            graph.Clear();

            // 1. 初始化导演状态与数据源
            var state = new Guishan.Brain.Narrative.Core.NarrativeState { Epoch = 1, CurrentTime = 0f };

            // 初始化动作静态配置 fallback
            var planManager = Guishan.Brain.Planning.PlanningManager.Instance;
            planManager.Clear();
            planManager.InitializeConfigsFallback();

            string laotie = "npc_laotie";
            planManager.RegisterNPC(laotie, "miner");

            // 图数据库中创建 NPC 并赋予镐子，使老铁有计划正在运行中
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = laotie, NodeType = "Character", Category = "character" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = laotie, Key = "npc_type", StringValue = "miner" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = laotie, Key = "has_tool_pickaxe", FloatValue = 1f });

            // 创建地块节点，模拟全局
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "loc_well", NodeType = "Location", Category = "location" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "world_rules_config", StringValue = "Config" });

            // 下发初始自主目标并驱动规划
            planManager.SetGoal(laotie, new Guishan.Brain.Planning.Core.Goal("get_winter_clothing", 5));
            planManager.UpdatePlanning(graph, 1.0f);

            var originalPlan = planManager.GetPlanMemory(laotie).CurrentPlan;
            if (originalPlan == null || originalPlan.Status != Guishan.Brain.Planning.Core.PlanStatus.Active)
            {
                throw new Exception("[测试 15-1] 老铁初始自主计划生成失败！");
            }

            // 初始化节拍库
            var beatsList = new List<Guishan.Brain.Narrative.Core.BeatDefinition>
            {
                // A. 引导层节拍：到 10.0s 时注入氛围和环境标签
                new Guishan.Brain.Narrative.Core.BeatDefinition
                {
                    BeatId = "beat_fear_fog",
                    Name = "诡异黑雾氛围",
                    ExecutionMode = Guishan.Brain.Narrative.Core.BeatExecutionMode.Guided,
                    TriggerConditionSignatures = new List<string> { "time" },
                    Priority = 50,
                    GuidedPack = new Guishan.Brain.Narrative.Core.GuidedPackage
                    {
                        TiltKey = "fear",
                        TiltIntensity = 0.8f,
                        LocationId = "loc_well",
                        EnvTag = "shadow_fog",
                        EnvDescription = "一口妖风刮过，四周弥漫起恐怖的寒雾..."
                    },
                    Phases = new List<Guishan.Brain.Narrative.Core.BeatPhase>
                    {
                        new Guishan.Brain.Narrative.Core.BeatPhase { PhaseName = "peak", Duration = 10f } // 持续10秒
                    }
                },
                // B. 强制层节拍：到 15s 时强制阿铁逃跑并写入解释记忆
                new Guishan.Brain.Narrative.Core.BeatDefinition
                {
                    BeatId = "beat_forced_gossip",
                    Name = "诡异心魔降临",
                    ExecutionMode = Guishan.Brain.Narrative.Core.BeatExecutionMode.Forced,
                    TriggerConditionSignatures = new List<string> { "time" },
                    Priority = 100, // 高优先级
                    ForcedPack = new Guishan.Brain.Narrative.Core.ForcedPackage
                    {
                        TargetNpcId = laotie,
                        GoalId = "flee_to_safety",
                        Priority = 999,
                        ExplanatoryMemoryId = "evt_fear_motivation",
                        ExplanatoryMemoryContent = "一股无可抗拒的求生本能占据了我的身躯，我必须赶快离开这里！"
                    },
                    Phases = new List<Guishan.Brain.Narrative.Core.BeatPhase>
                    {
                        new Guishan.Brain.Narrative.Core.BeatPhase { PhaseName = "peak", Duration = 5f } // 持续5秒
                    }
                }
            };
            Guishan.Brain.Narrative.Config.NarrativeLibrary.Initialize(beatsList);

            // ==========================================
            // [测试 15A] 引导层节拍触发与感知注入验证
            // ==========================================
            // 推进时间到 10.0s，触发引导节拍
            state.CurrentTime = 10f;
            var changeLogs = new List<Guishan.Brain.Narrative.Core.ChangeLogStruct>
            {
                new Guishan.Brain.Narrative.Core.ChangeLogStruct { LogType = "time" }
            };

            var signals = Guishan.Brain.Narrative.Detector.BeatDetector.PollAndDetect(state, changeLogs, graph);
            if (signals.Count != 1 || signals[0].BeatId != "beat_fear_fog")
            {
                throw new Exception("[测试 15A-1] 引导层时间节拍触发识别失败！");
            }

            // 推进管理器心跳，执行注入
            Guishan.Brain.Narrative.Manager.BeatManager.UpdateManager(state, graph, 0.1f, signals);

            // 验证注入数据：倾向、感知地块标签
            if (Guishan.Brain.Narrative.Core.GlobalTiltTable.GetTilt("fear") != 0.8f)
            {
                throw new Exception("[测试 15A-2] 引导层氛围倾向注入 GlobalTiltTable 失败！");
            }
            var locNode = graph.GetNode("loc_well");
            if (locNode.GetStringProp("narrative_env_tag", "none") != "shadow_fog")
            {
                throw new Exception("[测试 15A-3] 引导层未能将环境感知标签 shadow_fog 注入地块节点！");
            }

            // ==========================================
            // [测试 15B] 强制层节拍触发、旧计划快照挂起与 999 动机注入
            // ==========================================
            // 推进时间到 15.0s，触发强制抢占节拍
            state.CurrentTime = 15f;
            signals = Guishan.Brain.Narrative.Detector.BeatDetector.PollAndDetect(state, changeLogs, graph);
            if (signals.Count != 1 || signals[0].BeatId != "beat_forced_gossip")
            {
                throw new Exception("[测试 15B-1] 强制层时间节拍触发识别失败！");
            }

            Guishan.Brain.Narrative.Manager.BeatManager.UpdateManager(state, graph, 0.1f, signals);

            // 验证：老铁的目标是否被强占为 flee_to_safety
            var activePlanLaotie = planManager.GetPlanMemory(laotie);
            if (activePlanLaotie.CurrentGoal?.GoalId != "flee_to_safety")
            {
                throw new Exception("[测试 15B-2] 强制层未能成功将 999 动机注入 NPC 动机槽！");
            }

            // 验证解释性记忆注入
            var laotieNode = graph.GetNode(laotie);
            string exp = laotieNode.GetStringProp("explanatory_motivation", "none");
            if (string.IsNullOrEmpty(exp) || !exp.Contains("无可抗拒的求生本能"))
            {
                throw new Exception("[测试 15B-3] 强制层未能在 NPC 实体上写入解释性剧情记忆！");
            }

            // ==========================================
            // [测试 15C] 节拍结束后退场清理与自主计划零 GC 快照还原
            // ==========================================
            // 推进时间 6.0 秒，使 forced 节拍高峰持续完毕退出
            Guishan.Brain.Narrative.Manager.BeatManager.UpdateManager(state, graph, 6.0f, new List<Guishan.Brain.Narrative.Core.ActivationSignal>());

            // 验证：强制动机和解释性记忆应被清理，老铁之前的普通打铁/采矿计划应无缝还原！
            var restoredPlanLaotie = planManager.GetPlanMemory(laotie);
            if (restoredPlanLaotie.CurrentGoal?.GoalId != "get_winter_clothing")
            {
                throw new Exception("[测试 15C-1] 节拍退场后未能正确清空强制动机并还原主目标！");
            }
            if (restoredPlanLaotie.CurrentPlan == null || restoredPlanLaotie.CurrentPlan.PlanId != originalPlan.PlanId)
            {
                throw new Exception("[测试 15C-2] 节拍退场后未能从快照中无缝恢复之前的普通自主计划，导致了重复 GOAP 开销！");
            }

            Debug.Log("✔ [测试 15] 叙事节拍器（导演环境引导、强制打断与计划挂起还原）联调通过！");
        }

        private void RunDecisionLayerTest()
        {
            Debug.Log("➡ [测试 16] 开始验证第2-3-4层联合大闭环（情境理解状态机、动机生成仲裁与GOAP下发寻路）...");

            graph.Clear();

            // 1. 初始化决策管理器、规划管理器与 Feedback 数据
            var decManager = Guishan.Brain.Decision.DecisionManager.Instance;
            decManager.Clear();

            var planManager = Guishan.Brain.Planning.PlanningManager.Instance;
            planManager.Clear();
            planManager.InitializeConfigsFallback();

            var feedbackManager = Guishan.Brain.Feedback.FeedbackManager.Instance;
            feedbackManager.Clear();

            string laotie = "npc_laotie";
            decManager.RegisterNPC(laotie);
            planManager.RegisterNPC(laotie, "miner");

            // 注册心智状态 MindData
            feedbackManager.OnNPCSpawned(laotie, "miner");
            var mindData = feedbackManager.GetNPCMindData(laotie);

            // 在图数据库中生成 NPC 并赋予高饥饿度/受冻状态
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = laotie, NodeType = "Character", Category = "character" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = laotie, Key = "npc_type", StringValue = "miner" });

            // 设定生理状态：老铁饿了 (Stamina = 30)，镐子已备齐
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = laotie, Key = "stamina", FloatValue = 30f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = laotie, Key = "hp", FloatValue = 100f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = laotie, Key = "wetness", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = laotie, Key = "has_tool_pickaxe", FloatValue = 1f });

            // ==========================================
            // [测试 16A] 生理紧迫主导动机评估下发 GOAP 寻路闭环
            // ==========================================
            // 驱动决策管理器心跳评估 (deltaTime = 1s)
            decManager.UpdateDecision(graph, 1.0f);

            // 验证：由于 Stamina = 30 < 50f，生理紧迫物理主导，主导需求应为 stamina，生成目标 gather_food！
            var planLaotie = planManager.GetPlanMemory(laotie);
            if (planLaotie.CurrentGoal?.GoalId != "gather_food")
            {
                throw new Exception($"[测试 16A-1] 决策层未能正确根据生理紧迫选择主导目标！实际下发为: {planLaotie.CurrentGoal?.GoalId}");
            }

            // ==========================================
            // [测试 16B] 意志锁定 (Will Lock) 机制与防震荡判定
            // ==========================================
            // 模拟在下一帧，虽然我们突然在感知里遇到了一个极弱的怪物 (感知触发 flee_to_safety 优先级为 0.1f)
            // 但由于老铁已被 gather_food 动机激活了“意志锁定”，且新触发动机不够强势 (分差未大于 0.2f)
            // 验证：应强行维持 gather_food 目标，不发生震荡！
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "loc_well", NodeType = "Location", Category = "location" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = laotie, Key = "stamina", FloatValue = 40f }); // 稍微回升

            decManager.UpdateDecision(graph, 0.5f); // 推进 0.5秒

            var lockedPlanLaotie = planManager.GetPlanMemory(laotie);
            if (lockedPlanLaotie.CurrentGoal?.GoalId != "gather_food")
            {
                throw new Exception("[测试 16B-1] 意志锁定 (Will Lock) 机制失效，导致了低分差动机的抢占与行为频繁震荡！");
            }

            // ==========================================
            // [测试 16C] 极低信任万物皆敌崩溃覆盖
            // ==========================================
            // 模拟反馈层中，老铁心智受到连续打击，世界信任度崩至极低 (world_trust = 0.05f)
            mindData.WorldTrust = 0.05f;

            decManager.UpdateDecision(graph, 5.0f); // 推进 5.0s，意志锁时间过期

            var combatPlanLaotie = planManager.GetPlanMemory(laotie);
            if (combatPlanLaotie.CurrentGoal?.GoalId != "combat_threat")
            {
                throw new Exception("[测试 16C-1] 当世界信任度暴跌时，决策层未能触发万物皆敌崩溃动机覆盖！");
            }

            Debug.Log("✔ [测试 16] 心智决策层与GOAP寻路大闭环（情境指数演进、生理/信任度优先级仲裁、WillLock防抖）联调通过！");
        }

        private void RunCognitiveTraceTest()
        {
            Debug.Log("➡ [测试 17] 开始验证第0层：同位素追踪与全息 MRI 状态快照回溯系统...");

            graph.Clear();

            // 1. 初始化各项管理器
            var traceManager = Guishan.Brain.Trace.Manager.TraceManager.Instance;
            traceManager.Clear();

            var snapManager = Guishan.Brain.Trace.Manager.SnapshotManager.Instance;
            snapManager.Clear();

            var decManager = Guishan.Brain.Decision.DecisionManager.Instance;
            decManager.Clear();

            var planManager = Guishan.Brain.Planning.PlanningManager.Instance;
            planManager.Clear();
            planManager.InitializeConfigsFallback();

            var feedbackManager = Guishan.Brain.Feedback.FeedbackManager.Instance;
            feedbackManager.Clear();

            string laotie = "npc_laotie";
            decManager.RegisterNPC(laotie);
            planManager.RegisterNPC(laotie, "miner");
            feedbackManager.OnNPCSpawned(laotie, "miner");

            // 在图中初始化老铁
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = laotie, NodeType = "Character", Category = "character" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = laotie, Key = "npc_type", StringValue = "miner" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = laotie, Key = "stamina", FloatValue = 100f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = laotie, Key = "hp", FloatValue = 100f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = laotie, Key = "has_tool_pickaxe", FloatValue = 1f }); // 有镐子

            // 创建全局状态
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "world_rules_config", StringValue = "Config" });

            // ==========================================
            // [测试 17A] 意图同位素播种 (Decision Layer Hook)
            // ==========================================
            // 设定生理状况：肚子饿了 (Stamina = 25)，触发新动作
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = laotie, Key = "stamina", FloatValue = 25f });

            // 驱动决策层心跳：这将自动 SetGoal 并通过拦截在 TraceManager 注册主标记 M-1000
            decManager.UpdateDecision(graph, 1.0f);

            var activeMarkers = traceManager.GetActiveMarkers(laotie);
            if (activeMarkers.Count == 0 || activeMarkers[0].MarkerId != 1000UL)
            {
                throw new Exception("[测试 17A-1] 决策层切换目标时，未能成功在 TraceManager 拦截播种首个意图同位素标记 M-1000！");
            }
            if (activeMarkers[0].IntentType != "goal")
            {
                throw new Exception("[测试 17A-2] 初始同位素标记类型不是 Goal 主意图！");
            }

            // ==========================================
            // [测试 17B] GOAP 分裂级联子标记验证 (Planning Layer Hook)
            // ==========================================
            // 驱动规划层心跳：进行任务分解与 GOAP 寻路动作生成
            // 动作链应为：move_to_iron_mine -> mine_iron -> move_to_forge -> craft_armor
            // 这将在 TaskDecomposer 处拦截，为生成的 4 个子步骤生成子标记 M-1001 ~ M-1004，ParentId = 1000
            planManager.UpdatePlanning(graph, 1.0f);

            activeMarkers = traceManager.GetActiveMarkers(laotie);
            // 此时活跃列表中应有 1 个主标记 + 4 个级联子标记 = 5 个标记
            if (activeMarkers.Count != 5)
            {
                throw new Exception($"[测试 17B-1] 规划层 GOAP 分裂子标记失败！活跃标记数预期为 5，实际为: {activeMarkers.Count}");
            }

            var subMarker = activeMarkers[1]; // 取第一个子步骤标记
            if (subMarker.ParentMarkerId != 1000UL || subMarker.BranchIndex != 0)
            {
                throw new Exception($"[测试 17B-2] 子步骤标记未正确继承父标记 M-1000 关系！Parent: {subMarker.ParentMarkerId}, BranchIndex: {subMarker.BranchIndex}");
            }

            // ==========================================
            // [测试 17C] 反馈层扭曲正反分裂变异验证 (Feedback Layer Hook)
            // ==========================================
            // 模拟反馈层发生认知扭曲 (我们先向老铁注入巨大的张力负能量)
            var mindData = feedbackManager.GetNPCMindData(laotie);
            mindData.HasDemonQualification = true;
            mindData.CurrentCorruption = 0.8f; // 高污染

            // 模拟动作 mine_iron 物理成功，但由于高污染与张力，导致发生扭曲
            var fact = Guishan.Brain.Feedback.Core.FeedbackPool.GetFact();
            fact.NpcId = laotie;
            fact.ActionType = "mine_iron";
            fact.Result = Guishan.Brain.Feedback.Core.FeedbackResultState.Success;
            fact.StaminaSpent = 15f;

            feedbackManager.ProvideFeedback(fact, 2.0f); // 心跳处理

            // 验证：扭曲已触发，且活跃标记中最新子标记被标记为了 Contaminated (变异)，并且客观物理事实 vs 心智主观对比已被写入！
            activeMarkers = traceManager.GetActiveMarkers(laotie);
            var contMarker = activeMarkers[activeMarkers.Count - 1]; // 最新被更新的标记
            if (!contMarker.IsContaminated || contMarker.ObjectiveDetail != "客观事实: Success" || !contMarker.SubjectiveDetail.Contains("扭曲结果翻转"))
            {
                throw new Exception("[测试 17C-1] 发生认知扭曲时，未能成功拦截并分裂记录物理客观事实与心智主观错觉的对比数据！");
            }

            // ==========================================
            // [测试 17D] 全息时序快照生成与活跃标记关联 (MRI Capture)
            // ==========================================
            // 在当前时间 T = 3.0s，为老铁拍摄一张心智 MRI 全息快照
            var snap = snapManager.CreateSnapshot(laotie, 3.0f, graph);

            if (snap == null || snap.Timestamp != 3.0f || snap.ActiveMarkers.Count != 5)
            {
                throw new Exception("[测试 17D-1] 全息时序快照生成失败，或快照关联的活跃标记数据不一致！");
            }

            // 验证快照数据：五维信心、当前 Goal
            if (snap.MindDataCopy.GatherConfidence != 0.5f || snap.PlanMemoryCopy.CurrentGoal?.GoalId != "gather_food")
            {
                throw new Exception("[测试 17D-2] 快照克隆的脑层数据信息遗漏或发生偏移！");
            }

            // ==========================================
            // [测试 17E] 心智时空回溯回滚测试 (Rollback Recovery)
            // ==========================================
            // 模拟又过了很多秒，老铁的心智和计划数据被外界因素完全修改为了“垃圾/死亡属性”
            // 比如信心跌到谷底，Goal 被人为篡改，情境状态乱改
            mindData.GatherConfidence = 0.05f;
            mindData.WorldTrust = 0.1f;

            var planMem = planManager.GetPlanMemory(laotie);
            planMem.ClearPlan();
            planMem.CurrentGoal = new Guishan.Brain.Planning.Core.Goal("combat_threat", 999);

            var decState = decManager.GetDecisionState(laotie);
            decState.SituationProbabilities[Guishan.Brain.Decision.Core.SituationIndices.Threat] = 0.99f; // 威胁情境拉满

            // 🌟 启动时空回溯：要求一键回滚还原到刚才 T = 3.0s 时的快照！
            bool rollbackSuccess = snapManager.RollbackToSnapshot(laotie, 3.0f);
            if (!rollbackSuccess)
            {
                throw new Exception("[测试 17E-1] 快照回溯系统执行 Rollback 返回失败！");
            }

            // 验证回溯结果：
            // 信心应完全复原为 0.5f，Goal 完全复原为 gather_food，马尔可夫情境 Neutral 概率应恢复！
            if (mindData.GatherConfidence != 0.5f || mindData.WorldTrust != 0.8f)
            {
                throw new Exception("[测试 17E-2] 回溯后反馈层多维信心与世界信任度数据恢复不正确！");
            }
            if (planMem.CurrentGoal?.GoalId != "gather_food")
            {
                throw new Exception($"[测试 17E-3] 回溯后规划层主目标未能正确还原！当前为: {planMem.CurrentGoal?.GoalId}");
            }
            if (decState.SituationProbabilities[Guishan.Brain.Decision.Core.SituationIndices.Neutral] < 0.1f)
            {
                throw new Exception("[测试 17E-4] 回溯后决策层情境状态概率演进数据未能正确复原！");
            }

            // 导出并打印一下 ASCII 果流向树，证明可视化正常
            string asciiTree = Guishan.Brain.Trace.Debug.TraceVisualizer.ExportTraceTree(snap.ActiveMarkers);
            Debug.Log(asciiTree);

            // 🌟 结合飞轮：将探针因果树同步写入大模型沙盒飞轮的可读路径，使 AI 飞轮能够读取并自诊断心智异常
            try
            {
                string probePath = @"c:\Users\34663\Desktop\游戏设计\飞轮\isotope_telemetry_tree.txt";
                string dir = System.IO.Path.GetDirectoryName(probePath);
                if (!System.IO.Directory.Exists(dir))
                {
                    System.IO.Directory.CreateDirectory(dir);
                }
                System.IO.File.WriteAllText(probePath, asciiTree, System.Text.Encoding.UTF8);
                Debug.Log($"[Test 17] 探针同位素因果树已成功同步至项目飞轮路径: {probePath}");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Test 17] 写入探针文件失败: {ex.Message}");
            }

            Debug.Log("✔ [测试 17] 同位素追踪与全息 MRI 状态快照回溯系统（分裂级联、主客观分裂、滑窗淘汰、脑层时空还原）联调通过！");
        }

        private void RunSemanticTranslationTest()
        {
            Debug.Log("➡ [测试 18] 开始验证物理动作与语义转译系统 (规则④: 上行/下行双向转译、合并防抖、同位素注入)...");

            var manager = Guishan.Brain.Translation.SemanticTranslationManager.Instance;
            manager.ResetAll(); // 重置缓存和配置

            // 1. 初始化并注册 ExecutionBuffer 模拟器
            string actorNpc = "npc_laotie";
            var buffer = new ExecutionBuffer();
            manager.Downward.RegisterExecutionBuffer(actorNpc, buffer);

            // 2. 在 ContextPool 注册一个测试用的椅子和石头实体
            var ctx = Guishan.Brain.Translation.ContextPool.Instance;
            ctx.Player.Position = new Vector3(0, 0, 0);
            ctx.Player.Region = "village_well";
            ctx.Player.State = "idle";

            ctx.RegisterOrUpdateEntity("obj_chair_01", new Vector3(1, 0, 1), new List<string> { "chair", "interactable" }, false);
            ctx.RegisterOrUpdateEntity("obj_stone_01", new Vector3(-2, 0, 2), new List<string> { "stone", "interactable" }, false);
            ctx.RegisterOrUpdateEntity("obj_well_01", new Vector3(0.5f, 0, 0.5f), new List<string> { "well", "interactable" }, false);

            // ==========================================
            // [测试 18A] 上行翻译器测试 (KeyPress 'J' -> Attack)
            // ==========================================
            ctx.UpdatePlayerFocus("obj_stone_01"); // 玩家注视石头
            var sigJ = new Guishan.Brain.Translation.InputSignal
            {
                Type = Guishan.Brain.Translation.SignalType.KeyPress,
                Key = "J",
                Timestamp = 1.0f,
                SourceDevice = "keyboard"
            };

            var evJ = manager.Upward.Translate(sigJ);
            if (evJ == null || evJ.EventType != "Attack" || evJ.TargetId != "obj_stone_01")
            {
                throw new Exception($"[测试 18A] 'J'键上行翻译失败！生成的事件为: {evJ?.EventType}, Target: {evJ?.TargetId}");
            }
            float confJ = evJ.GetParam("confidence", 0.0f);
            if (confJ < 0.8f)
            {
                throw new Exception($"[测试 18A-2] 翻译出的置信度不合常理！Confidence: {confJ}");
            }

            // ==========================================
            // [测试 18B] 上下文相关翻译 (KeyPress 'E' in well region)
            // ==========================================
            var sigE = new Guishan.Brain.Translation.InputSignal
            {
                Type = Guishan.Brain.Translation.SignalType.KeyPress,
                Key = "E",
                Timestamp = 2.0f,
                SourceDevice = "keyboard"
            };

            var evE = manager.Upward.Translate(sigE);
            if (evE == null || evE.EventType != "Interact" || evE.TargetId != "obj_well_01")
            {
                throw new Exception($"[测试 18B] 'E'键上下文感知翻译失败！Target: {evE?.TargetId}");
            }

            // ==========================================
            // [测试 18C] 事件合并与去重防抖 (EventDispatcher)
            // ==========================================
            int attackDispatchedCount = 0;
            EventHub.Instance.Subscribe("Attack", (evt) => {
                attackDispatchedCount++;
                if (!evt.Parameters.ContainsKey("marker_id"))
                {
                    throw new Exception("[测试 18C-2] 派发的语义事件未能自动注入同位素 marker_id 标记！");
                }
            });

            // 0.1秒内模拟狂点 "J" 键 (5次)，应该被 EventDispatcher 合并防抖只派发 1 次
            for (int i = 0; i < 5; i++)
            {
                var ev = manager.Upward.Translate(new Guishan.Brain.Translation.InputSignal
                {
                    Type = Guishan.Brain.Translation.SignalType.KeyPress,
                    Key = "J",
                    Timestamp = 3.0f + i * 0.01f, // 超高频
                    SourceDevice = "keyboard"
                });
                Guishan.Brain.Translation.EventDispatcher.Instance.Dispatch(ev);
            }

            // 强行驱动 EventDispatcher 的 Update 消化队列
            var dispatcherUpdate = typeof(Guishan.Brain.Translation.EventDispatcher).GetMethod("Update", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            for (int f = 0; f < 10; f++)
            {
                dispatcherUpdate.Invoke(Guishan.Brain.Translation.EventDispatcher.Instance, null);
            }

            // 强行驱动 EventHub 消化队列
            var hubUpdate = typeof(EventHub).GetMethod("Update", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            hubUpdate.Invoke(EventHub.Instance, null);

            if (attackDispatchedCount != 1)
            {
                throw new Exception($"[测试 18C] 高频 Attack 合并防抖失效！预期分发数 1，实际分发了: {attackDispatchedCount}");
            }

            // ==========================================
            // [测试 18D] 下行指令前提检查与策略选择 (SitDown on chair vs stone)
            // ==========================================
            bool feedbackSuccess = false;
            manager.Downward.OnCommandFeedback += (fb) =>
            {
                if (fb.CommandId == "cmd_sit_01" && fb.FeedbackType == "Progress")
                {
                    feedbackSuccess = true;
                }
            };

            // 发送 SitDown 到椅子 obj_chair_01
            var cmdSitChair = new Guishan.Brain.Translation.IntentCommand
            {
                CommandId = "cmd_sit_01",
                CommandType = "SitDown",
                ActorId = actorNpc,
                TargetEntityId = "obj_chair_01",
                InterruptMode = "immediate"
            };

            manager.Downward.ReceiveIntent(cmdSitChair);
            if (!feedbackSuccess || buffer.Count != 2)
            {
                throw new Exception($"[测试 18D-1] 下行指令执行失败！Buffer 指令数: {buffer.Count}");
            }

            var firstPhys = buffer.Dequeue();
            var secondPhys = buffer.Dequeue();
            if (firstPhys.Type != ActionType.Move || secondPhys.Type != ActionType.Interact)
            {
                throw new Exception("[测试 18D-2] 下行翻译物理动作序列类型与预期不符！");
            }

            // 发送 SitDown 到石头 obj_stone_01
            var cmdSitStone = new Guishan.Brain.Translation.IntentCommand
            {
                CommandId = "cmd_sit_02",
                CommandType = "SitDown",
                ActorId = actorNpc,
                TargetEntityId = "obj_stone_01",
                InterruptMode = "immediate"
            };
            manager.Downward.ReceiveIntent(cmdSitStone);
            if (buffer.Count != 2)
            {
                throw new Exception($"[测试 18D-3] 策略选择器未能针对 tags stone 选择不同的执行动作列表！指令数: {buffer.Count}");
            }

            // ==========================================
            // [测试 18E] 下行指令执行前提拒绝 (Occupied target)
            // ==========================================
            ctx.RegisterOrUpdateEntity("obj_chair_01", new Vector3(1, 0, 1), new List<string> { "chair", "interactable" }, true); // isOccupied = true

            bool targetOccupiedRejected = false;
            manager.Downward.OnCommandFeedback += (fb) =>
            {
                if (fb.CommandId == "cmd_sit_occupied" && fb.FeedbackType == "Failed" && fb.ResultCode == "target_occupied")
                {
                    targetOccupiedRejected = true;
                }
            };

            var cmdSitOccupied = new Guishan.Brain.Translation.IntentCommand
            {
                CommandId = "cmd_sit_occupied",
                CommandType = "SitDown",
                ActorId = actorNpc,
                TargetEntityId = "obj_chair_01"
            };
            manager.Downward.ReceiveIntent(cmdSitOccupied);

            if (!targetOccupiedRejected)
            {
                throw new Exception("[测试 18E] 下行指令未能在目标被占用 (isOccupied == true) 时进行拦截拒绝！");
            }

            Debug.Log("✔ [测试 18] 物理动作与语义转译系统（规则④: 上行匹配、下行策略、防抖合并与置信度计算）完整通过！");
        }

        private void RunCausalitySystemTest()
        {
            Debug.Log("➡ [测试 19] 开始验证因果蝴蝶效应与剧情导演系统 (规则⑤: 监听过滤、短路评估、帧缓存、最小堆到期、创伤路由及同位素继承)...");

            var manager = Guishan.Brain.Causality.CausalitySystemManager.Instance;
            manager.ResetAll(); // 重置缓存和配置

            var graph = RuleEngine.Instance.WorldGraph;

            // 1. 初始化世界状态与 NPC 节点
            // 设定世界初始 seal_strength = 80 (高封印强度，不应触发因果)
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "world_state", NodeType = "System", Category = "system" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_state", Key = "seal_strength", FloatValue = 80f });

            // 设定阿旺 NPC 节点
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "npc_awang", NodeType = "Character", Category = "character" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "npc_awang", Key = "tension", FloatValue = 10f });

            // ==========================================
            // [测试 19A & 19B] 事件匹配与条件评估不通过拦截
            // ==========================================
            var killCatEvt = new GameEvent("Kill", "cat_001");
            killCatEvt.Parameters["source"] = "player";
            killCatEvt.Parameters["target_tags"] = "cat,black,interactable";
            killCatEvt.Parameters["marker_id"] = "M-TEST-1901";

            // 触发事件 ➔ 此时封印 80 >= 50，应该匹配不通过并生成拒绝报告
            EventHub.Instance.Dispatch(killCatEvt);

            // 强行驱动 EventHub 消化队列
            var hubUpdate = typeof(EventHub).GetMethod("Update", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            hubUpdate.Invoke(EventHub.Instance, null);

            var traceHistory = Guishan.Brain.Causality.CausalTraceTracker.Instance.GetHistory();
            var failedRecord = traceHistory.Find(r => r.chain_id == "cat_death_chain" && r.status == "Aborted");
            if (failedRecord == null)
            {
                throw new Exception("[测试 19B] 封印强度为 80 时，条件拦截失败，未能产生 Aborted 拒绝记录！");
            }
            if (!failedRecord.message.Contains("world.seal_strength"))
            {
                throw new Exception($"[测试 19B-2] 拒绝报告内容不符合预期！实际内容: {failedRecord.message}");
            }

            // ==========================================
            // [测试 19C & 19D] 条件通过、延迟最小堆判定与级联触发
            // ==========================================
            // 降低 seal_strength 到 40 (< 50)，使条件满足
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_state", Key = "seal_strength", FloatValue = 40f });

            // 重置追踪历史并再次触发 Kill
            Guishan.Brain.Causality.CausalTraceTracker.Instance.ClearHistory();

            int shadowInvasionFiredCount = 0;
            string inheritedMarkerId = "";
            EventHub.Instance.Subscribe("ShadowInvasion", (evt) => {
                shadowInvasionFiredCount++;
                inheritedMarkerId = evt.Parameters.ContainsKey("marker_id") ? evt.Parameters["marker_id"]?.ToString() : "";
            });

            EventHub.Instance.Dispatch(killCatEvt);
            hubUpdate.Invoke(EventHub.Instance, null);

            // 验证立即执行的第一步：封印强度-10 ➔ 40 - 10 = 30
            float currentSeal = graph.GetNode("world_state").GetNumericProp("seal_strength");
            if (currentSeal != 30f)
            {
                throw new Exception($"[测试 19C] 立即响应动作执行失败！封印强度期望 30，实际为: {currentSeal}");
            }

            // 模拟时间流逝（加速推进 Time.time 或者是触发 Update 轮询）
            var executor = Guishan.Brain.Causality.CausalChainExecutor.Instance;
            var queueField = typeof(Guishan.Brain.Causality.CausalChainExecutor).GetField("_delayedQueue", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var queue = queueField.GetValue(executor);
            var popMethod = queue.GetType().GetMethod("Pop");
            var countProp = queue.GetType().GetProperty("Count");

            int safety = 0;
            while ((int)countProp.GetValue(queue) > 0 && safety++ < 10)
            {
                var action = popMethod.Invoke(queue, null);
                var execMethod = typeof(Guishan.Brain.Causality.CausalChainExecutor).GetMethod("ExecuteResponseImmediate", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                execMethod.Invoke(executor, new object[] {
                    action.GetType().GetField("ResponseData").GetValue(action),
                    action.GetType().GetField("Context").GetValue(action),
                    null
                });
            }

            hubUpdate.Invoke(EventHub.Instance, null);

            // 验证 1：spawn_entity 成功生成了 boss_shadow 实体
            var bossNode = graph.GetNode("boss_shadow");
            if (bossNode == null || !bossNode.HasTag("template_boss"))
            {
                throw new Exception("[测试 19D-1] 延迟生成 Boss 影子实体失败！");
            }

            // 验证 2：级联事件 ShadowInvasion 正确触发并派发
            if (shadowInvasionFiredCount != 1)
            {
                throw new Exception($"[测试 19D-2] 级联事件派发失效！触发次数: {shadowInvasionFiredCount}");
            }

            // 验证 3：同位素标记 marker_id 级联遗传继承！
            if (inheritedMarkerId != "M-TEST-1901")
            {
                throw new Exception($"[测试 19F-1] 级联派生事件未成功遗传继承同位素标记！期望 M-TEST-1901，实际为: {inheritedMarkerId}");
            }

            // ==========================================
            // [测试 19E] NPC 幸存者内疚创伤路由测试
            // ==========================================
            var pList = new List<Guishan.Brain.Causality.CausalParamPair>
            {
                new Guishan.Brain.Causality.CausalParamPair { key = "tension_boost", numValue = 35f }
            };
            var testResponse = new Guishan.Brain.Causality.CausalResponse
            {
                order = 1,
                action = "inject_goal",
                target = "npc_awang",
                paramsList = pList
            };
            var testChain = new Guishan.Brain.Causality.CausalChainConfig
            {
                chain_id = "test_inject_chain",
                responses = new List<Guishan.Brain.Causality.CausalResponse> { testResponse }
            };

            var testCtx = executor.GetContext("test_inject_chain", "M-TEST-1902");
            var result = Guishan.Brain.Causality.CausalEffectApplier.Instance.ApplyEffect(testResponse, testCtx, null);

            if (!result.success)
            {
                throw new Exception($"[测试 19E-1] 应用 inject_goal 效果失败！详情: {string.Join(";", result.errors)}");
            }

            // 验证阿旺的 Tension 从 10 成功涨到 45 并生成了回忆边
            float awangTension = graph.GetNode("npc_awang").GetNumericProp("tension");
            if (awangTension != 45f)
            {
                throw new Exception($"[测试 19E-2] 阿旺的创伤蓄力池增幅不正确！实际为: {awangTension}");
            }

            bool hasTraumaEdge = false;
            foreach (var edge in graph.GetOutEdges("npc_awang"))
            {
                if (edge.Category == "trauma_flashback" && edge.TargetId == "world_state")
                {
                    hasTraumaEdge = true;
                    break;
                }
            }
            if (!hasTraumaEdge)
            {
                throw new Exception("[测试 19E-3] 图数据库中未能成功追加 trauma_flashback (战场回忆闪回) 关系边！");
            }

            Debug.Log("✔ [测试 19] 因果蝴蝶效应与剧情导演系统（规则⑤: 双层匹配、短路缓存、最小堆执行及 PTSD 创伤路由）全部联调通过！");
        }

        private void RunEpidemiologySystemTest()
        {
            Debug.Log("➡ [测试 20] 开始验证认知传染与信息隔离系统 (规则⑦: 粒子池化、置信度低阻断、地块级相邻漂移及创伤隔离)...");

            var service = Guishan.Brain.Epidemiology.GossipPropagateService.Instance;
            service.Initialize(); // 重置并加载默认混沌池及地块拓扑

            var graph = RuleEngine.Instance.WorldGraph;

            // 1. 测试粒子池化回收 (Test 20A)
            var pool = Guishan.Brain.Epidemiology.InfoEntityPool.Instance;
            List<Guishan.Brain.Epidemiology.InfoEntity> tempEntities = new List<Guishan.Brain.Epidemiology.InfoEntity>();
            for (int i = 0; i < 500; i++)
            {
                tempEntities.Add(pool.Spawn("test_obj", Guishan.Brain.Epidemiology.InfoType.Location, 100, 1.0f, "loc_well", "npc_test", 1.0f));
            }
            // 验证池化回收正常运行
            foreach (var entity in tempEntities)
            {
                pool.Recycle(entity);
            }
            // 再次生成，应当复用回收的槽位而不会崩掉
            var reuseEntity = pool.Spawn("test_obj_2", Guishan.Brain.Epidemiology.InfoType.Location, 101, 1.0f, "loc_well", "npc_test_2", 1.0f);
            if (reuseEntity.Id < 0 || reuseEntity.Id >= 500)
            {
                throw new Exception("[测试 20A] InfoEntityPool 粒子复用分配逻辑异常！");
            }
            pool.Recycle(reuseEntity);

            // 2. 初始化测试用 NPC 内存心智
            var awangMind = new Guishan.Brain.Feedback.Core.NPCMindData("npc_awang")
            {
                TensionPool = 50f,
                CurrentCorruption = 0.1f,
                WorldTrust = 0.8f
            };

            var laotieMind = new Guishan.Brain.Feedback.Core.NPCMindData("npc_laotie")
            {
                IsEnemyToAll = true, // 开启硬隔离
                WorldTrust = 0.05f
            };

            var xiaohuMind = new Guishan.Brain.Feedback.Core.NPCMindData("npc_xiaohu")
            {
                WorldTrust = 0.9f
            };

            var villagerMind = new Guishan.Brain.Feedback.Core.NPCMindData("npc_villager")
            {
                WorldTrust = 0.8f
            };

            // 3. 测试置信度过滤拦截 (Test 20B)
            var awangBB = new Guishan.Brain.Epidemiology.InfoBlackboard();
            var laotieBB = new Guishan.Brain.Epidemiology.InfoBlackboard();
            var xiaohuBB = new Guishan.Brain.Epidemiology.InfoBlackboard();
            var villagerBB = new Guishan.Brain.Epidemiology.InfoBlackboard();

            // 往阿旺黑板塞入一条高保真流言
            var rumor = pool.Spawn("loc_well", Guishan.Brain.Epidemiology.InfoType.Location, 100, 0.9f, "loc_well", "npc_source", 1.0f); // Danger=100
            awangBB.AddInfo(rumor);

            var lowTrustNpc = new Guishan.Brain.Feedback.Core.NPCMindData("npc_lowtrust") { WorldTrust = 0.1f };
            var lowTrustBB = new Guishan.Brain.Epidemiology.InfoBlackboard();

            service.PropagateGossip(awangMind, lowTrustNpc, awangBB, lowTrustBB);
            if (lowTrustBB.GetAllInfos().Count > 0)
            {
                throw new Exception("[测试 20B] 置信度过低的流言未能成功被吞掉/拦截！");
            }

            // 4. 测试流言形变、地块级相邻漂移及近义词混沌漂移 (Test 20C)
            awangMind.CurrentCorruption = 0.9f;

            bool hasShiftedTag = false;
            bool hasShiftedLocation = false;
            for (int i = 0; i < 30; i++)
            {
                villagerBB.Clear();
                service.PropagateGossip(awangMind, villagerMind, awangBB, villagerBB);
                var infos = villagerBB.GetAllInfos();
                if (infos.Count > 0)
                {
                    var inf = infos[0];
                    if (inf.SemanticTagHash != 100) // 从 Danger(100) 漂移成了 Poison(101) 等
                    {
                        hasShiftedTag = true;
                    }
                    if (inf.LocationId != "loc_well") // 从 loc_well 漂移到了相邻的 loc_forge 等
                    {
                        hasShiftedLocation = true;
                    }
                }
            }

            if (!hasShiftedTag || !hasShiftedLocation)
            {
                throw new Exception($"[测试 20C] 三人成虎语义或地块漂移未触发！Tags漂移: {hasShiftedTag}, 地块漂移: {hasShiftedLocation}");
            }

            // 5. 测试心智防火墙硬阻断 (Test 20D)
            service.PropagateGossip(awangMind, laotieMind, awangBB, laotieBB);
            if (laotieBB.GetAllInfos().Count > 0)
            {
                throw new Exception("[测试 20D-1] 处于发疯崩溃硬隔离状态下的 NPC 未能成功屏蔽流言传入！");
            }

            service.PropagateGossip(awangMind, xiaohuMind, awangBB, xiaohuBB);
            if (xiaohuBB.GetAllInfos().Count > 0)
            {
                throw new Exception("[测试 20D-2] 天真儿童 NPC 未能成功免疫过滤 Danger 敏感标签流言！");
            }

            awangBB.Clear();
            laotieBB.Clear();
            xiaohuBB.Clear();
            villagerBB.Clear();
            lowTrustBB.Clear();

            Debug.Log("✔ [测试 20] 认知传染与信息隔离系统（规则⑦: struct池化、证据信任链、地块级相邻漂移及心智防火墙阻断）联调通过！");
        }

        private void RunTimeEngineTest()
        {
            Debug.Log("➡ [测试 21] 开始验证全局时序心跳与流速控制系统 (Heartbeat & Scale Control)...");

            var ticker = TimeManager.Instance;
            ticker.IsPaused = false;
            ticker.SetGlobalScale(1.0f);

            // 1. 注册 Mock 接收者
            var standardRx = new MockHeartbeatReceiver(Brain.Heartbeat.TickLevel.Standard);
            var realtimeRx = new MockHeartbeatReceiver(Brain.Heartbeat.TickLevel.Realtime);

            ticker.RegisterHeartbeat(standardRx);
            ticker.RegisterHeartbeat(realtimeRx);

            // 验证 1A: 触发 L0 脉冲而不触发 L2
            // 推进 0.15s (L0 为 0.1s 现实秒)
            ticker.DriveEngine(0.15f);
            if (realtimeRx.PulseCount != 1)
            {
                throw new Exception($"[测试 21A-1] Realtime 心跳触发次数不符合预期: 实际 {realtimeRx.PulseCount}");
            }
            if (standardRx.PulseCount != 0)
            {
                throw new Exception($"[测试 21A-2] Standard 心跳不应触发，实际触发了: {standardRx.PulseCount}");
            }

            // 验证 1B: 触发 L2 脉冲
            // L2 间隔 5.0 现实秒。我们继续推进 4.9s 现实秒（累计 5.05s）。
            ticker.DriveEngine(4.9f);
            if (standardRx.PulseCount != 1)
            {
                throw new Exception($"[测试 21B] Standard 心跳未能成功触发: 实际 {standardRx.PulseCount}");
            }

            // ==========================================
            // 2. 暂停与流速覆盖测试
            // ==========================================
            standardRx.Reset();
            realtimeRx.Reset();

            ticker.IsPaused = true;
            // 推进 5s 游戏流逝。因为暂停，L2 标准心跳不应运行，但 L0 Realtime 应该不受影响（累加 unscaledDeltaTime）
            ticker.DriveEngine(5.0f);
            if (standardRx.PulseCount != 0)
            {
                throw new Exception("[测试 21C-1] 处于暂停 [IsPaused == true] 状态下逻辑心跳依然触发！");
            }
            if (realtimeRx.PulseCount != 50) // 5.0f / 0.1f = 50 次 L0 Pulse
            {
                throw new Exception($"[测试 21C-2] 处于暂停状态下 L0 物理心跳不应停止！触发次数: {realtimeRx.PulseCount}");
            }

            ticker.IsPaused = false;
            standardRx.Reset();
            realtimeRx.Reset();

            // 流速覆盖
            ticker.PushForceScale("dialogue_lock", 0f);
            if (ticker.GetEffectiveScale() != 0f)
            {
                throw new Exception("[测试 21D-1] 强行流速锁 Push 失败！");
            }
            ticker.DriveEngine(5.0f);
            if (standardRx.PulseCount != 0)
            {
                throw new Exception("[测试 21D-2] 强控流速锁下逻辑时间不应流逝！");
            }

            ticker.PopForceScale("dialogue_lock");
            if (ticker.GetEffectiveScale() != 1.0f)
            {
                throw new Exception("[测试 21D-3] 强控流速锁 Pop 失败！");
            }

            // ==========================================
            // 3. 浮点余数累积与快进测试
            // ==========================================
            standardRx.Reset();
            ticker.SetGlobalScale(10.0f); // 10x 速度快进
            // 现实 0.5s 相当于游戏里推进了 5.0s (正好一个 Standard 周期)
            ticker.DriveEngine(0.5f);
            if (standardRx.PulseCount != 1)
            {
                throw new Exception($"[测试 21E-1] 快进 10x 浮点余数累积触发异常！触发次数: {standardRx.PulseCount}");
            }

            // 现实 1.05s 相当于游戏推进 10.5s (2 次 Standard)
            standardRx.Reset();
            ticker.DriveEngine(1.05f);
            if (standardRx.PulseCount != 2)
            {
                throw new Exception($"[测试 21E-2] 连续快进节拍漏发！触发次数: {standardRx.PulseCount}");
            }

            // 恢复
            ticker.SetGlobalScale(1.0f);
            ticker.UnregisterHeartbeat(standardRx);
            ticker.UnregisterHeartbeat(realtimeRx);

            Debug.Log("✔ [测试 21] 全局时序心跳分发、流速控制栈、浮点余数累积及暂停隔离测试全部通过！");
        }

    public class MockHeartbeatReceiver : Brain.Heartbeat.IHeartbeatReceiver
    {
        private Brain.Heartbeat.TickLevel level;
        public int PulseCount { get; private set; }

        public MockHeartbeatReceiver(Brain.Heartbeat.TickLevel level)
        {
            this.level = level;
            PulseCount = 0;
        }

        public Brain.Heartbeat.TickLevel GetDesiredLevel() => level;
        public bool IsReady => true;

        public void OnPulse(Brain.Heartbeat.TickLevel currentLevel, long gameTimeSeconds)
        {
            PulseCount++;
        }

        public void Reset()
        {
            PulseCount = 0;
        }
    }

    private void RunViewSyncTest()
    {
        Debug.Log("➡ [测试 22] 开始验证下行脏块拉取与窗层同步系统 (V2.0 Dirty Chunk Pull & View Sync)...");

        // 1. 初始化独立的 WorldGraph 作为测试源
        var graph = new WorldGraph();
        graph.Clear();

        // ==========================================
        // [测试 22A] 脏标记与版本戳递增验证
        // ==========================================
        graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "npc_test_awang", NodeType = "Character", StringValue = "character" });

        var node = graph.GetNode("npc_test_awang");
        if (node == null || node.Version != 1)
        {
            throw new Exception($"[测试 22A-1] 新增实体后 Version 初始值应为 1，实际为: {(node != null ? node.Version.ToString() : "null")}");
        }

        // 修改属性
        graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "npc_test_awang", Key = "hp", FloatValue = 90f });
        if (node.Version != 2)
        {
            throw new Exception($"[测试 22A-2] 属性更改后 Version 未能自增！实际为: {node.Version}");
        }

        // ==========================================
        // [测试 22B] 脏包拉取与清空 (空包快速通道)
        // ==========================================
        var pkg = graph.GetLatestPackage();
        if (pkg == null || pkg.Entities.Count != 1)
        {
            throw new Exception("[测试 22B-1] 拉取同步包失败，预期包内含有 1 个实体快照！");
        }

        var snap = pkg.Entities[0];
        if (snap.EntityId != "npc_test_awang" || snap.Version != 2 || snap.HP != 90f)
        {
            throw new Exception($"[测试 22B-2] 快照包数据与权威源不一致！HP: {snap.HP}, Version: {snap.Version}");
        }

        // 释放包以防 GC
        SyncPackagePool.ReleasePackage(pkg);

        // 再次拉取应该为空 (清脏重置)
        var emptyPkg = graph.GetLatestPackage();
        if (emptyPkg != null)
        {
            throw new Exception("[测试 22B-3] 再次拉取时脏块未清空，空包通道未生效！");
        }

        // ==========================================
        // [测试 22C] 单包限制与分帧分包验证
        // ==========================================
        // 生成 250 个实体并使其脏化
        for (int i = 0; i < 250; i++)
        {
            string id = $"npc_bulk_{i}";
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = id, NodeType = "Character", StringValue = "character" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = id, Key = "hp", FloatValue = 100f });
        }

        // 第一次拉取包，应恰好包含 200 个实体限制
        var pkg1 = graph.GetLatestPackage();
        if (pkg1 == null || pkg1.Entities.Count != 200)
        {
            throw new Exception($"[测试 22C-1] 第一次分包拉取数量错误！预期 200，实际: {(pkg1 != null ? pkg1.Entities.Count : 0)}");
        }
        SyncPackagePool.ReleasePackage(pkg1);

        // 第二次拉取包，应包含剩下的 50 个实体
        var pkg2 = graph.GetLatestPackage();
        if (pkg2 == null || pkg2.Entities.Count != 50)
        {
            throw new Exception($"[测试 22C-2] 第二次分包拉取未承接剩余项！预期 50，实际: {(pkg2 != null ? pkg2.Entities.Count : 0)}");
        }
        SyncPackagePool.ReleasePackage(pkg2);

        // ==========================================
        // [测试 22D] 距离 LOD 裁剪与降频
        // ==========================================
        graph.Clear();
        // 玩家坐标 (0,0,0)
        graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "player", NodeType = "Character", PositionValue = Vector3.zero });
        // 远距离实体 (100,0,0)，大于 80 米
        graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "npc_far", NodeType = "Character", PositionValue = new Vector3(100f, 0f, 0f) });
        // 脏化 npc_far
        graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "npc_far", Key = "hp", FloatValue = 80f });

        // 检查当帧是否应该被跳过 (LOD 降频 1/10 且在 Frame=0 时触发)
        int currentFrame = Time.frameCount;
        var pkgFar = graph.GetLatestPackage();
        if (currentFrame % 10 == 0)
        {
            if (pkgFar == null || pkgFar.Entities.Count != 1)
            {
                throw new Exception("[测试 22D-1] LOD 隔帧命中时未能成功拉取远实体！");
            }
            if (!pkgFar.Entities[0].PositionOnly)
            {
                throw new Exception("[测试 22D-2] 远距离实体未按预期启用 PositionOnly 裁剪！");
            }
            SyncPackagePool.ReleasePackage(pkgFar);
        }
        else
        {
            if (pkgFar != null)
            {
                throw new Exception("[测试 22D-3] LOD 降频拦截未生效，非同步帧依然输送了远距离实体包！");
            }
        }

        // ==========================================
        // [测试 22E] 窗层投射与 UI/VFX 状态映射
        // ==========================================
        graph.Clear();
        // 注册带 fire 标签的实体
        graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "npc_on_fire", NodeType = "Character", PositionValue = new Vector3(10, 0, 10) });
        graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = "npc_on_fire", Key = "fire" });
        graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "npc_on_fire", Key = "stamina", FloatValue = 60f });
        graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "npc_on_fire", Key = "hp", FloatValue = 80f });

        // 创建虚拟 WorldViewSync 并挂载
        var viewSyncGo = new GameObject("WorldViewSync_TestContainer");
        var viewSync = viewSyncGo.AddComponent<Guishan.View.WorldViewSync>();
        viewSync.SnapshotProvider = graph;

        // 反射强行调用 viewSync 的 LateUpdate() 消化同步
        var lateUpdateMethod = typeof(Guishan.View.WorldViewSync).GetMethod("LateUpdate", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        lateUpdateMethod.Invoke(viewSync, null);

        // 从 activeViews 获取生成的 View 并校验属性映射
        var activeViewsField = typeof(Guishan.View.WorldViewSync).GetField("activeViews", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var activeViews = (Dictionary<string, Guishan.View.EntityView>)activeViewsField.GetValue(viewSync);

        if (!activeViews.TryGetValue("npc_on_fire", out var entityView))
        {
            throw new Exception("[测试 22E-1] WorldViewSync 未能自动实例化并挂接 npc_on_fire 实体 View！");
        }

        if (entityView.TargetPosition != new Vector3(10, 0, 10))
        {
            throw new Exception("[测试 22E-2] 实体 View 位置映射错误！");
        }

        // 实体被删除后自动回收
        graph.ApplyChange(new WorldChange { Type = ChangeType.RemoveNode, NodeId = "npc_on_fire" });

        // 再次驱动同步
        lateUpdateMethod.Invoke(viewSync, null);

        if (activeViews.ContainsKey("npc_on_fire"))
        {
            throw new Exception("[测试 22E-3] 实体被移除后，视图层未能自动回收并销毁 View 映射！");
        }

        // 清理
        GameObject.DestroyImmediate(viewSyncGo);

        Debug.Log("✔ [测试 22] 下行脏块拉取与窗层同步系统（V2.0 距离裁剪、版本防旧、分包限额、零 GC 池及原子刷新）完整通过！");
    }

    private void RunUniversalInteractionTest()
    {
        Debug.Log("➡ [测试 23] 开始验证万物统一与 ACE 交互系统 (Universal Entity & Hybrid ACE Engine)...");

        // 1. 预热引擎与模板
        ItemTemplateRegistry.Initialize();
        ACEngine.Initialize();
        GOAPActionReflector.Initialize();
        Spawner.Instance.Clear();

        // ==========================================
        // [测试 23A] 模板加载与属性初始化验证
        // ==========================================
        var sword = ItemTemplateRegistry.CreateEntity("iron_sword");
        if (sword == null)
        {
            throw new Exception("[测试 23A-1] 创建模板铁剑失败！");
        }
        if (!sword.tags.Contains("tag_weapon") || sword.hp != 120f)
        {
            throw new Exception($"[测试 23A-2] 铁剑基底属性初始化错误！Hp: {sword.hp}");
        }
        if (!sword.custom.TryGetValue("attack_power", out float ap) || ap != 15f)
        {
            throw new Exception($"[测试 23A-3] 铁剑 custom 字典攻击力数据未就位！Ap: {ap}");
        }

        // ==========================================
        // [测试 23B] ACE 标准动作执行与条件/消耗验证
        // ==========================================
        var npc = new HybridEntity { entity_id = "test_miner" };
        npc.tags.Add("tag_has_pickaxe");
        npc.custom["stamina"] = 100f; // 初始体力 100

        var ore = ItemTemplateRegistry.CreateEntity("iron_ore", "test_ore");
        ore.hp = 50f; // 初始血量 50

        // 标准采矿动作：actor stamina 扣除 10，target hp 扣除 20，并产出掉落物
        bool success = ACEngine.Execute("mine_iron_ore", npc, ore);
        if (!success)
        {
            throw new Exception("[测试 23B-1] 拥有镐且体力充沛的矿工执行采矿动作失败！");
        }
        if (npc.custom["stamina"] != 90f)
        {
            throw new Exception($"[测试 23B-2] 动作执行后体力消耗未扣减！stamina: {npc.custom["stamina"]}");
        }
        if (ore.hp != 30f)
        {
            throw new Exception($"[测试 23B-3] 动作执行后矿脉耐久未削减！hp: {ore.hp}");
        }

        // 验证因动作衍生出掉落物 spawn_item 到 Spawner 中
        var activeList = Spawner.Instance.ActiveEntities;
        if (activeList.Count != 1)
        {
            throw new Exception($"[测试 23B-4] 采矿动作完成后未能在 Spawner 中孕育铁矿物掉落！");
        }

        // ==========================================
        // [测试 23C] 条件拦截验证 (拿掉镐子)
        // ==========================================
        npc.tags.Remove("tag_has_pickaxe");
        bool fail = ACEngine.Execute("mine_iron_ore", npc, ore);
        if (fail)
        {
            throw new Exception("[测试 23C-1] 矿工失去镐子后依然可以非法开采铁矿！");
        }

        // ==========================================
        // [测试 23D] 特权执行与因果导演绕过 preconditions 验证
        // ==========================================
        // 强制开采即使没有镐子，应成功减少 hp 且不扣体力
        ACEngine.ForceExecute("mine_iron_ore", npc, ore, bypassPreconditions: true);
        if (ore.hp != 10f)
        {
            throw new Exception($"[测试 23D-1] 因果导演强制执行未对矿脉造成 hp 削减！hp: {ore.hp}");
        }
        if (npc.custom["stamina"] != 90f)
        {
            throw new Exception($"[测试 23D-2] 因果导演特权执行不应扣除 stamina！当前: {npc.custom["stamina"]}");
        }

        // ==========================================
        // [测试 23E] 自然生长 (Spawner L2) 验证
        // ==========================================
        var sapling = new HybridEntity
        {
            entity_id = "test_sapling",
            growth_progress = 0.5f,
            temperature = 20f,
            wetness = 10f
        };
        Spawner.Instance.ActiveEntities.Add(sapling);

        // 触发 Spawner 的 Tick，模拟时间推进 (deltaTime = 2f)
        // 增量为 0.2 * 2 = 0.4。生长率变为 0.5 + 0.4 = 0.9，未成熟
        Spawner.Instance.OnTick(2f);
        if (sapling.growth_progress != 0.9f || sapling.tags.Contains("tag_mature"))
        {
            throw new Exception($"[测试 23E-1] 自然生长率递增错误！当前: {sapling.growth_progress}");
        }

        // 再推进时间 deltaTime = 1f。增量 0.2。生长率达到 1.0 (成熟)
        Spawner.Instance.OnTick(1f);
        if (sapling.growth_progress != 1.0f || !sapling.tags.Contains("tag_mature"))
        {
            throw new Exception($"[测试 23E-2] 自然生长成熟标记失败！当前: {sapling.growth_progress}");
        }

        // ==========================================
        // [测试 23F] 枯竭老化与条件爆装 (Reclaimer L3) 验证
        // ==========================================
        // 注册一个濒死的铁矿脉，并带有 "template_iron_ore" tag 标识其原本的属性模板
        var deadOre = ItemTemplateRegistry.CreateEntity("iron_ore", "dead_ore");
        deadOre.tags.Add("template_iron_ore");
        deadOre.hp = 0f; // 濒死
        deadOre.temperature = 10f; // 低温

        Spawner.Instance.ActiveEntities.Add(deadOre);

        // 触发 Reclaimer，未达成高温熔铸，应掉落 rubble_remains
        Reclaimer.Instance.OnTick(30f);

        bool foundRubble = false;
        foreach (var ent in Spawner.Instance.ActiveEntities)
        {
            if (ent.tags.Contains("tag_waste") || ent.entity_id.Contains("rubble"))
            {
                foundRubble = true; // rubble_remains
            }
        }
        if (!foundRubble)
        {
            throw new Exception("[测试 23F-1] 矿脉枯竭且未处于高温时，未能掉落普通残渣 (rubble_remains)！");
        }

        // 验证高温熔铸：高温且 hp <= 0
        var superHotOre = ItemTemplateRegistry.CreateEntity("iron_ore", "super_hot_ore");
        superHotOre.tags.Add("template_iron_ore");
        superHotOre.hp = 0f;
        superHotOre.temperature = 1600f; // 大于 1500f

        Spawner.Instance.ActiveEntities.Clear();
        Spawner.Instance.ActiveEntities.Add(superHotOre);

        // 触发 Reclaimer，应成功条件爆装出 iron_ingot (铁锭)
        Reclaimer.Instance.OnTick(30f);

        bool foundIngot = false;
        foreach (var ent in Spawner.Instance.ActiveEntities)
        {
            if (ent.tags.Contains("tag_metal_product") || ent.entity_id.Contains("iron_ingot"))
            {
                foundIngot = true;
            }
        }
        if (!foundIngot)
        {
            throw new Exception("[测试 23F-2] 矿脉处于 1600 度高温枯竭时，未能触发条件爆装掉落铁锭！");
        }

        // ==========================================
        // [测试 23G] GOAP 规划倒排反查验证
        // ==========================================
        var actions = GOAPActionReflector.GetActionsProviding("spawn_item.iron_ore");
        if (actions.Count == 0 || actions[0].action_id != "mine_iron_ore")
        {
            throw new Exception("[测试 23G-1] GOAP 倒排反查失败，无法根据预期效果反检索出开采动作！");
        }

        Debug.Log("✔ [测试 23] 万物统一与 ACE 交互系统 (物理生克底盘、条件消耗拦截、自然生长及条件爆装) 完整通过！");
    }

    private void RunPlayerAvatarAndInteractionTest()
    {
        Debug.Log("➡ [测试 24] 开始验证玩家 Avatar 控制与物理交互系统 (Player Avatar & Physical Interaction)...");

        // 1. 初始化引擎与测试环境
        ItemTemplateRegistry.Initialize();
        ACEngine.Initialize();
        Spawner.Instance.Clear();
        graph.Clear();

        // 2. 创建玩家 HybridEntity 实体并注册到 Spawner
        var playerEnt = new HybridEntity
        {
            entity_id = "player",
            hp = 100f
        };
        playerEnt.tags.Add("tag_player");
        playerEnt.tags.Add("tag_has_pickaxe"); // 拥有镐子
        playerEnt.custom["stamina"] = 100f;    // 初始体力 100
        playerEnt.SetPosition(Vector3.zero);   // 玩家初始在 (0,0)
        Spawner.Instance.ActiveEntities.Add(playerEnt);

        // 3. 在箱层 WorldGraph 中创建 "player" 节点
        graph.ApplyChange(new WorldChange
        {
            Type = ChangeType.AddNode,
            NodeId = "player",
            NodeType = "Character",
            PositionValue = Vector3.zero
        });

        // 4. 初始化 Unity 表现层 GameObject 与服务
        var playerGo = new GameObject("Player_TestAvatar");
        var controller = playerGo.AddComponent<Guishan.Brain.HybridEngine.Player.PlayerController>();
        controller.Initialize(playerEnt, graph);

        var interactionService = playerGo.AddComponent<Guishan.Brain.HybridEngine.Player.PlayerInteractionService>();
        interactionService.Initialize(playerEnt);

        // ==========================================
        // [测试 24A] 玩家移动与双层坐标同步验证
        // ==========================================
        // 模拟玩家位移到 (3.5f, 0f, 4.5f)
        var targetPos = new Vector3(3.5f, 0f, 4.5f);
        controller.SimulateMove(targetPos);

        // 验证 1: 玩家 GameObject 的位置
        if (playerGo.transform.position != targetPos)
        {
            throw new Exception($"[测试 24A-1] 玩家 GameObject 位移不一致！当前: {playerGo.transform.position}");
        }
        // 验证 2: 脑层 HybridEntity 实体的坐标
        if (playerEnt.pos_x != 3.5f || playerEnt.pos_y != 4.5f)
        {
            throw new Exception($"[测试 24A-2] 玩家脑层 HybridEntity 坐标未成功同步！pos_x: {playerEnt.pos_x}, pos_y: {playerEnt.pos_y}");
        }
        // 验证 3: 箱层 WorldGraph 节点的位置
        var graphNode = graph.GetNode("player");
        if (graphNode == null || graphNode.Position != targetPos)
        {
            throw new Exception($"[测试 24A-3] 玩家箱层 WorldGraph 坐标未同步！Position: {(graphNode != null ? graphNode.Position.ToString() : "null")}");
        }

        // ==========================================
        // [测试 24B] 远距离交互条件拦截验证 (10米之外)
        // ==========================================
        // 在 (100f, 0f, 100f) 放置一个铁矿石实体
        var distantOre = ItemTemplateRegistry.CreateEntity("iron_ore", "distant_ore");
        distantOre.hp = 50f;
        distantOre.SetPosition(new Vector3(100f, 0f, 100f));
        Spawner.Instance.ActiveEntities.Add(distantOre);

        // 模拟向远端矿石发起交互，预期失败
        bool distInteractResult = interactionService.TryInteractWith("distant_ore");
        if (distInteractResult)
        {
            throw new Exception("[测试 24B-1] 玩家在远距离 (大于最大交互距离) 时依然能够非法交互铁矿石！");
        }
        if (distantOre.hp != 50f)
        {
            throw new Exception("[测试 24B-2] 远距离非法交互对铁矿石造成了损坏，条件拦截失效！");
        }

        // ==========================================
        // [测试 24C] 近距离交互与 ACE 执行/消耗/掉落验证
        // ==========================================
        // 把矿石放到 (4.0f, 0f, 5.0f)，距离玩家 (3.5f, 0f, 4.5f) 仅 0.7 米，属于近距离
        var nearOre = ItemTemplateRegistry.CreateEntity("iron_ore", "near_ore");
        nearOre.hp = 50f;
        nearOre.SetPosition(new Vector3(4.0f, 0f, 5.0f));
        Spawner.Instance.ActiveEntities.Add(nearOre);

        // 模拟交互，预期成功！
        bool nearInteractResult = interactionService.TryInteractWith("near_ore");
        if (!nearInteractResult)
        {
            throw new Exception("[测试 24C-1] 玩家在近距离且拥有镐子时交互铁矿石返回了失败！");
        }

        // 校验精力扣减 (100 -> 90)
        if (playerEnt.custom["stamina"] != 90f)
        {
            throw new Exception($"[测试 24C-2] 交互成功后玩家精力未扣减！Stamina: {playerEnt.custom["stamina"]}");
        }

        // 校验矿石 HP 扣减 (50 -> 30)
        if (nearOre.hp != 30f)
        {
            throw new Exception($"[测试 24C-3] 交互成功后矿石 HP 未被削减！hp: {nearOre.hp}");
        }

        // 校验是否有孕育出的物理掉落物 (铁矿石掉落)
        bool foundDroppedOre = false;
        foreach (var ent in Spawner.Instance.ActiveEntities)
        {
            if (ent.entity_id != "near_ore" && ent.entity_id != "distant_ore" && ent.tags.Contains("template_iron_ore"))
            {
                // 找到了采矿掉落出来的 iron_ore 掉落物
                foundDroppedOre = true;
            }
        }
        if (!foundDroppedOre)
        {
            throw new Exception("[测试 24C-4] 玩家采矿成功后，未能成功在世界 Spawner 中产生铁矿掉落物！");
        }

        // ==========================================
        // [测试 24D] 窗层 InputSignal 信号上行派发与事件拦截联调
        // ==========================================
        // 模拟 WorldViewSync 发出 EntityClick 信号 (命中 distant_ore)
        // 先将玩家瞬移到 distant_ore 旁边 (99.5f, 0f, 99.5f)
        controller.SimulateMove(new Vector3(99.5f, 0f, 99.5f));

        bool signalExecuted = false;
        string executedAction = "";
        interactionService.OnInteractionExecuted += (actionId, success) =>
        {
            if (actionId == "mine_iron_ore" && success)
            {
                signalExecuted = true;
                executedAction = actionId;
            }
        };

        // 构造 InputSignal
        var clickSignal = new Guishan.Brain.Translation.InputSignal
        {
            Type = Guishan.Brain.Translation.SignalType.MouseClick,
            Key = "EntityClick",
            Parameters = new System.Collections.Generic.Dictionary<string, string>
            {
                { "entity_id", "distant_ore" }
            }
        };

        // 模拟表现层通过事件总线派发上行输入信号
        interactionService.SimulateInputSignal(clickSignal);

        if (!signalExecuted || executedAction != "mine_iron_ore")
        {
            throw new Exception("[测试 24D] 模拟窗层上行点击信号，未能成功通过 Event 触发玩家对 distant_ore 的采矿动作！");
        }

        // 校验 distant_ore HP 扣减 (50 -> 30)
        if (distantOre.hp != 30f)
        {
            throw new Exception($"[测试 24D-2] 信号触发的采矿动作未削减矿石 hp！hp: {distantOre.hp}");
        }

        // 销毁测试物体，防止影响后续
        GameObject.DestroyImmediate(playerGo);

        Debug.Log("✔ [测试 24] 玩家 Avatar 控制与物理交互系统 (双层位置同步、近交互、远拦截及上行信号联调) 完整通过！");
    }

    private void RunSpatialHashGridTest()
    {
        Debug.Log("➡ [测试 25] 开始验证零 GC 空间哈希网格系统 (Spatial Hash Grid & O(1) Lookup)...");

        // 1. 初始化
        var grid = Guishan.Brain.HybridEngine.Spatial.SpatialHashGrid.Instance;
        grid.Initialize(10f); // 单元格大小 10 米

        // 2. 创建并注册 3 个实体
        var entA = new HybridEntity { entity_id = "ent_A", hp = 100f };
        entA.SetPosition(new Vector3(5f, 0f, 5f)); // cell (0, 0)

        var entB = new HybridEntity { entity_id = "ent_B", hp = 100f };
        entB.SetPosition(new Vector3(15f, 0f, 5f)); // cell (1, 0)

        var entC = new HybridEntity { entity_id = "ent_C", hp = 100f };
        entC.SetPosition(new Vector3(8f, 0f, 8f)); // cell (0, 0)

        grid.Register(entA);
        grid.Register(entB);
        grid.Register(entC);

        // ==========================================
        // [测试 25A] 网格坐标计算与链表挂载校验
        // ==========================================
        if (entA.current_cell_coords != new Vector2Int(0, 0) || entB.current_cell_coords != new Vector2Int(1, 0))
        {
            throw new Exception("[测试 25A-1] 空间网格坐标计算或挂载映射错误！");
        }
        if (entC.prev_grid_entity != null || entC.next_grid_entity != entA || entA.prev_grid_entity != entC)
        {
            throw new Exception("[测试 25A-2] 空间网格单元内置双向链表头插法及指针关联不正确！");
        }

        // ==========================================
        // [测试 25B] 邻居范围检索与 0 GC 托管堆分配校验
        // ==========================================
        var results = new List<HybridEntity>();

        // 预热检索，消除第一次执行的静态开销影响
        grid.GetEntitiesInRadiusNonAlloc(new Vector3(5f, 0f, 5f), 6f, results);

        long startMem = GC.GetTotalMemory(true);

        // 执行多次检索
        for (int i = 0; i < 100; i++)
        {
            grid.GetEntitiesInRadiusNonAlloc(new Vector3(5f, 0f, 5f), 6f, results);
        }

        long endMem = GC.GetTotalMemory(false);
        long allocated = endMem - startMem;

        if (allocated > 0)
        {
            throw new Exception($"[测试 25B-1] 空间哈希网格范围检索存在堆分配，未能达成 0 GC 约束！分配了: {allocated} 字节");
        }

        // 验证检索结果包含 A 和 C，不包含 B
        if (results.Count != 2 || !results.Contains(entA) || !results.Contains(entC) || results.Contains(entB))
        {
            throw new Exception($"[测试 25B-2] 空间哈希网格检索结果不符合预期！数量: {results.Count}");
        }

        // ==========================================
        // [测试 25C] 实体移动与跨网格单元自更新校验
        // ==========================================
        Vector3 oldPos = entA.GetPosition();
        Vector3 newPos = new Vector3(25f, 0f, 25f); // 跨越到 cell (2, 2)

        entA.SetPosition(newPos);
        grid.UpdateEntityPosition(entA, oldPos, newPos);

        if (entA.current_cell_coords != new Vector2Int(2, 2))
        {
            throw new Exception("[测试 25C-1] 实体位移后未能成功跨越并重新挂载新网格单元！");
        }

        // 再次在原中心点 (5,5) 进行检索，此时应该只有 C，没有 A 了
        grid.GetEntitiesInRadiusNonAlloc(new Vector3(5f, 0f, 5f), 6f, results);
        if (results.Count != 1 || results[0] != entC)
        {
            throw new Exception("[测试 25C-2] 实体移走后，原网格单元链表节点未成功移除！");
        }

        // ==========================================
        // [测试 25D] 实体注销与链表断连校验
        // ==========================================
        grid.Unregister(entC);
        if (entC.current_cell_coords != new Vector2Int(int.MinValue, int.MinValue) || entC.next_grid_entity != null)
        {
            throw new Exception("[测试 25D-1] 实体 Unregister 后链表引脚与状态清理未闭环！");
        }

        grid.GetEntitiesInRadiusNonAlloc(new Vector3(5f, 0f, 5f), 6f, results);
        if (results.Count != 0)
        {
            throw new Exception("[测试 25D-2] 实体注销后，依然能在网格空间查询中被检索到！");
        }

        // 清理
        grid.Clear();
        Debug.Log("✔ [测试 25] 零 GC 空间哈希网格系统 (O(1) 局部检索、链表无内存分配、移动自更新) 完整通过！");
    }

        private void RunMonteCarloSimulationTest()
        {
            Debug.Log("➡ [测试 26] 开始执行天道物理与心智蒙特卡洛原生无头多轮仿真...");

            string baseDir = "c:/Users/34663/Desktop/游戏设计/飞轮";
            string scenarioPath = Path.Combine(baseDir, "custom_scenario.json");
            string resultsPath = Path.Combine(baseDir, "simulation_results.json");

            if (!File.Exists(scenarioPath))
            {
                Debug.LogWarning($"[Test 26] 未找到场景 JSON 文件: {scenarioPath}，跳过蒙特卡洛仿真。");
                return;
            }

            string jsonText = File.ReadAllText(scenarioPath);
            JObject root = JObject.Parse(jsonText);

            string scenarioName = root["scenario_name"]?.ToString() ?? "Unnamed Scenario";
            int durationShichens = root["duration_shichens"]?.Value<int>() ?? 24;
            JObject setup = (JObject)root["setup"];
            JArray locations = (JArray)setup["locations"];
            JArray characters = (JArray)setup["characters"];
            JArray objects = (JArray)setup["objects"];
            JArray connections = (JArray)setup["connections"];
            JArray timeline = (JArray)root["environmental_timeline"];

            string recommendedPath = Path.Combine(baseDir, "recommended_balance.json");
            JObject configPatch = null;
            if (File.Exists(recommendedPath))
            {
                try
                {
                    configPatch = JObject.Parse(File.ReadAllText(recommendedPath));
                }
                catch {}
            }

            int monteCarloCount = 50;
            int totalSurvived = 0;
            int totalNPCs = characters != null ? characters.Count : 0;

            for (int r = 1; r <= monteCarloCount; r++)
            {
                WorldGraph simGraph = new WorldGraph();

                // 注入 world_rules_config 默认节点，确保代谢规则能够加载配置
                simGraph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "world_rules_config", NodeType = "Config" });
                simGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_rules_config", Key = "default_hunger_rate", FloatValue = 10f });
                simGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_rules_config", Key = "default_stamina_rate", FloatValue = 15f });
                simGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_rules_config", Key = "sleeping_hunger_multiplier", FloatValue = 0.5f });
                simGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_rules_config", Key = "sleeping_stamina_multiplier", FloatValue = -2.0f });
                simGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_rules_config", Key = "starve_damage_rate", FloatValue = 20f });
                simGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_rules_config", Key = "sleep_hp_protection_line", FloatValue = 10f });
                simGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_rules_config", Key = "wind_chill_factor", FloatValue = 2.0f });
                simGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_rules_config", Key = "freezing_temp_threshold", FloatValue = 5.0f });
                simGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_rules_config", Key = "cold_damage_multiplier", FloatValue = 0.2f });

                // 写入世界状态
                simGraph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "world_state", NodeType = "State" });
                simGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = "world_state", Key = "weather", StringValue = "clear" });
                simGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_state", Key = "temperature_offset", FloatValue = 0f });

                if (locations != null)
                {
                    foreach (var loc in locations)
                    {
                        string id = loc["id"]?.ToString();
                        float temp = loc["temperature"]?.Value<float>() ?? 15f;
                        float moisture = loc["moisture"]?.Value<float>() ?? 50f;
                        bool indoor = loc["indoor"]?.Value<bool>() ?? false;

                        simGraph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = id, NodeType = "Location" });
                        simGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = id, Key = "temperature", FloatValue = temp });
                        simGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = id, Key = "moisture", FloatValue = moisture });
                        if (indoor) simGraph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = id, Key = "indoor" });
                    }
                }

                if (characters != null)
                {
                    foreach (var ch in characters)
                    {
                        string id = ch["id"]?.ToString();
                        string locId = ch["loc_id"]?.ToString();
                        float hp = ch["hp"]?.Value<float>() ?? 100f;
                        float cond = ch["conductive_factor"]?.Value<float>() ?? 1.0f;

                        simGraph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = id, NodeType = "Character" });
                        simGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = id, Key = "hp", FloatValue = hp });
                        simGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = id, Key = "stamina", FloatValue = 100f });
                        simGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = id, Key = "conductive_factor", FloatValue = cond });
                        simGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = id, Key = "loc_id", StringValue = locId });
                    }
                }

                if (objects != null)
                {
                    foreach (var obj in objects)
                    {
                        string id = obj["id"]?.ToString();
                        string locId = obj["loc_id"]?.ToString();
                        float heat = obj["heat_source"]?.Value<float>() ?? 0f;
                        float fuel = obj["fuel_duration"]?.Value<float>() ?? 0f;
                        var tags = (JArray)obj["tags"];

                        simGraph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = id, NodeType = "Object" });
                        simGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = id, Key = "loc_id", StringValue = locId });
                        if (heat > 0)
                        {
                            simGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = id, Key = "heat_source", FloatValue = heat });
                            simGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = id, Key = "fuel_duration", FloatValue = fuel });
                        }
                        if (tags != null)
                        {
                            foreach (var tag in tags)
                            {
                                simGraph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = id, Key = tag.ToString() });
                            }
                        }
                    }
                }

                if (connections != null)
                {
                    foreach (var conn in connections)
                    {
                        string u = conn[0]?.ToString();
                        string v = conn[1]?.ToString();
                        simGraph.ApplyChange(new WorldChange { Type = ChangeType.AddEdge, NodeId = u, TargetId = v, Relation = "connected", Category = "topology" });
                        simGraph.ApplyChange(new WorldChange { Type = ChangeType.AddEdge, NodeId = v, TargetId = u, Relation = "connected", Category = "topology" });
                    }
                }

                RuleEngine.Instance.ClearAllRules();
                RuleEngine.Instance.Initialize(simGraph);
                RuleEngine.Instance.RegisterRule(new Rule_NPCMetabolism());
                RuleEngine.Instance.RegisterRule(new Rule_WeatherCycle());

                if (configPatch != null)
                {
                    foreach (var kp in configPatch)
                    {
                        simGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_rules_config", Key = kp.Key, FloatValue = kp.Value.Value<float>() });
                    }
                }

                // 重置本轮的时序心跳计数
                TimeManager.Instance.RollbackTime(new GameTime(1, 0, 0));

                for (int shichen = 0; shichen < durationShichens; shichen++)
                {
                    if (timeline != null)
                    {
                        foreach (var ev in timeline)
                        {
                            int t = ev["shichen"]?.Value<int>() ?? ev["time"]?.Value<int>() ?? 0;
                            if (t == shichen)
                            {
                                string weather = ev["weather"]?.ToString() ?? "clear";
                                float tempOffset = ev["temperature_offset"]?.Value<float>() ?? ev["temperature_change"]?.Value<float>() ?? 0f;
                                simGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = "world_state", Key = "weather", StringValue = weather });
                                simGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "world_state", Key = "temperature_offset", FloatValue = tempOffset });
                            }
                        }
                    }

                    // 推进 1 个时辰 (4 刻 = 4 次 AdvanceTime)
                    TimeManager.Instance.AdvanceTime(4);
                }

                int survivedInRound = 0;
                if (characters != null)
                {
                    foreach (var ch in characters)
                    {
                        string id = ch["id"]?.ToString();
                        var node = simGraph.GetNode(id);
                        if (node != null && node.GetNumericProp("hp", 0f) > 0f) survivedInRound++;
                    }
                }
                totalSurvived += survivedInRound;

                // 打印进度条
                float progress = (float)r / monteCarloCount;
                int barLength = 20;
                int fillLength = (int)(progress * barLength);
                string bar = new string('=', fillLength) + new string('-', barLength - fillLength);
                System.Console.Write($"\r[C# Simulation] Progress: [{bar}] {(progress * 100):0.0}% (Round {r}/{monteCarloCount}) Survived: {survivedInRound}/{totalNPCs}  ");
            }
            System.Console.WriteLine();

            float avgSurvival = (float)totalSurvived / (totalNPCs * monteCarloCount);
            var resultsJson = new JObject
            {
                ["scenario_name"] = scenarioName,
                ["runs"] = monteCarloCount,
                ["total"] = totalNPCs,
                ["avg_survived"] = (float)totalSurvived / monteCarloCount,
                ["avg_survival_rate"] = avgSurvival
            };

            File.WriteAllText(resultsPath, resultsJson.ToString(Formatting.Indented));
            Debug.Log($"✔ [测试 26] 蒙特卡洛多轮仿真成功完成，统计报告保存至: {resultsPath}");

            // 恢复环境，防止破坏主测试环路
            RuleEngine.Instance.ClearAllRules();
            RuleEngine.Instance.Initialize(graph);
            TimeManager.Instance.RollbackTime(new GameTime(1, 0, 0));
        }
    }
}
#else
// transition_debt CLOSED 2026-07-15 (exit=TC-gshc-slice-probe-runner).
// Default Play channel = SliceProbeRunner + RunGshcProbe. This #else branch = legacy_audit / food-slice only when manually placed in scene.
namespace Guishan.Box
{
    public class BoxVerification : MonoBehaviour
    {
        private void Start()
        {
            Debug.LogWarning("[BoxVerification] Legacy verification harness is disabled. Running food slice verification instead.");

            // GSHC probes first — must not be blocked by food-slice integration failures (TC-autosetup follow-up).
            try
            {
                RunSceneSeedExamProbe();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[seed_load.validator_tests_mounted] FAIL: {ex.Message}\n{ex.StackTrace}");
            }

            try
            {
                RunExecExamProbe();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[exec_process.exec_tests_mounted] FAIL: {ex.Message}\n{ex.StackTrace}");
            }

            try
            {
                RunFoodSliceTest();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Custom Slice ERROR] Food slice test failed: {ex.Message}\n{ex.StackTrace}");
            }
        }

        private void RunFoodSliceTest()
        {
            Debug.Log("<color=cyan>====== [Custom Slice] 开始执行食物获取与消耗垂直切片集成测试 =====</color>");

            // 1. 初始化依赖组件
            var decManager = Guishan.Brain.Decision.DecisionManager.Instance;
            decManager.Clear();

            var planManager = Guishan.Brain.Planning.PlanningManager.Instance;
            planManager.Clear();
            planManager.InitializeConfigsFallback();

            var feedbackManager = Guishan.Brain.Feedback.FeedbackManager.Instance;
            feedbackManager.Clear();

            WorldGraph simGraph = new WorldGraph();

            string laotie = "npc_laotie";
            string bread = "bread_001";
            string stone = "stone_001";
            string rottenApple = "apple_rotten";

            // 注册 NPC
            decManager.RegisterNPC(laotie);
            planManager.RegisterNPC(laotie, "miner");
            feedbackManager.RegisterNPC(laotie);

            // --- 构造初始世界图 ---
            // 角色：老铁（DecisionManager 用 QueryNodesByTag("character")，Category 不够）
            simGraph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = laotie, NodeType = "Character", Category = "character" });
            simGraph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = laotie, Key = "character" });
            simGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = laotie, Key = "npc_type", StringValue = "miner" });
            simGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = laotie, Key = "x", FloatValue = 0f });
            simGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = laotie, Key = "y", FloatValue = 0f });
            simGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = laotie, Key = "hp", FloatValue = 100f });
            simGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = laotie, Key = "stamina", FloatValue = 100f });
            simGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = laotie, Key = "wetness", FloatValue = 0f });

            // 写入高饥饿度：hunger = 70f
            simGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = laotie, Key = "hunger", FloatValue = 70f });

            // 地块：水井
            simGraph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "loc_well", NodeType = "Location", Category = "location" });
            simGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = laotie, Key = "loc_id", StringValue = "loc_well" });

            // 道具：面包 (food + pickable — C2 RecipeMatcher 要求 tag_pickable)
            simGraph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = bread, NodeType = "Item", Category = "item" });
            simGraph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = bread, Key = "tag_food" });
            simGraph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = bread, Key = "tag_pickable" });
            simGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = bread, Key = "nutrition", FloatValue = 40f });
            simGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = bread, Key = "hp", FloatValue = 10f });
            simGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = bread, Key = "amount", FloatValue = 1f });
            simGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = bread, Key = "x", FloatValue = 0.5f });
            simGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = bread, Key = "y", FloatValue = 0.5f });

            // 道具：石头 (非食物)
            simGraph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = stone, NodeType = "Item", Category = "item" });
            simGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = stone, Key = "x", FloatValue = 0.2f });
            simGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = stone, Key = "y", FloatValue = 0.2f });

            // 道具：烂苹果 (无营养食物)
            simGraph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = rottenApple, NodeType = "Item", Category = "item" });
            simGraph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = rottenApple, Key = "tag_food" });
            simGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = rottenApple, Key = "nutrition", FloatValue = 0f });
            simGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = rottenApple, Key = "x", FloatValue = 0.1f });
            simGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = rottenApple, Key = "y", FloatValue = 0.1f });

            // ===================================================
            // C2 只读验收：QueryRecipeCandidates（非 find_food 自主全链路）
            // ===================================================
            var c2Candidates = planManager.QueryRecipeCandidates(laotie, bread, simGraph);
            bool c2HasPickup = false;
            bool c2HasConsume = false;
            foreach (var c2 in c2Candidates)
            {
                if (c2.ActionId == "pickup") c2HasPickup = true;
                if (c2.ActionId == "consume") c2HasConsume = true;
            }
            if (!c2HasPickup)
            {
                throw new Exception("[C2] QueryRecipeCandidates 应对 tag_pickable 面包返回 pickup。");
            }
            if (!c2HasConsume)
            {
                throw new Exception("[C2] QueryRecipeCandidates 应对可食用面包返回 consume。");
            }
            Debug.Log("[C2] QueryRecipeCandidates pickup+consume OK（laotie → bread）。");

            // ===================================================
            // 验证 1. hunger high -> find_food goal
            // ===================================================
            decManager.UpdateDecision(simGraph, 1.0f);
            var planLaotie = planManager.GetPlanMemory(laotie);
            if (planLaotie.CurrentGoal?.GoalId != "find_food")
            {
                throw new Exception($"[测试 1] 决策层未能正确根据饥饿产生 find_food 目标！实际目标为: {planLaotie.CurrentGoal?.GoalId}");
            }
            Debug.Log("[测试 1] 成功根据高饥饿值（70）产生 find_food 目标！");

            // ===================================================
            // 验证 2. 有食物 -> plan 包含 move_to + pickup + consume
            // ===================================================
            planManager.UpdatePlanning(simGraph, 1.0f);
            var plan = planLaotie.CurrentPlan;
            if (plan == null || plan.Status != Guishan.Brain.Planning.Core.PlanStatus.Active)
            {
                throw new Exception("[测试 2] GOAP 规划失败，未生成活动计划！");
            }
            if (plan.Actions.Count != 3 ||
                plan.Actions[0].ActionId != "move_to" ||
                plan.Actions[1].ActionId != "pickup" ||
                plan.Actions[2].ActionId != "consume")
            {
                string planSeq = "";
                foreach (var a in plan.Actions) planSeq += a.ActionId + " -> ";
                throw new Exception($"[测试 2] 动作序列不符合预期！实际序列为: {planSeq}");
            }
            Debug.Log("[测试 2] 成功规划出 move_to -> pickup -> consume 动作链！");

            // ===================================================
            // 验证 3. consume 成功 -> hunger 下降，food 被消耗
            // ===================================================
            // 执行 move_to
            var act0 = plan.Actions[0];
            var res0 = Guishan.Execution.AtomicActionExecutor.Execute(act0.ActionId, act0.ActionId, laotie, bread, simGraph);
            if (!res0.Success) throw new Exception($"[测试 3-1] move_to 执行失败！理由: {res0.FailureReason}");
            planManager.ReportComplete(laotie, act0.ActionId, 0f);

            // 执行 pickup
            var act1 = plan.Actions[1];
            var res1 = Guishan.Execution.AtomicActionExecutor.Execute(act1.ActionId, act1.ActionId, laotie, bread, simGraph);
            if (!res1.Success) throw new Exception($"[测试 3-2] pickup 执行失败！理由: {res1.FailureReason}");
            planManager.ReportComplete(laotie, act1.ActionId, 0f);

            // 执行 consume
            var act2 = plan.Actions[2];
            var res2 = Guishan.Execution.AtomicActionExecutor.Execute(act2.ActionId, act2.ActionId, laotie, bread, simGraph);
            if (!res2.Success) throw new Exception($"[测试 3-3] consume 执行失败！理由: {res2.FailureReason}");
            planManager.ReportComplete(laotie, act2.ActionId, 0f);

            // 检查饥饿和食物状态
            var laotieNode = simGraph.GetNode(laotie);
            var breadNode = simGraph.GetNode(bread);
            if (laotieNode.GetNumericProp("hunger") != 30f)
            {
                throw new Exception($"[测试 3-4] NPC 饥饿值没有正常扣减！当前: {laotieNode.GetNumericProp("hunger")}");
            }
            if (breadNode.GetNumericProp("hp") != 0f || !breadNode.HasTag("consumed"))
            {
                throw new Exception($"[测试 3-5] 食物状态没有正确更新为已消耗！hp: {breadNode.GetNumericProp("hp")}");
            }
            Debug.Log("[测试 3] 成功吃掉面包，饥饿度从 70 降低到 30，面包 hp 归 0 并打上 consumed 标签！");

            // ===================================================
            // 验证 4. 食物不存在 -> target_missing
            // ===================================================
            var resMissing = Guishan.Execution.AtomicActionExecutor.Execute("consume", "consume", laotie, "missing_food", simGraph);
            if (resMissing.Success || resMissing.FailureReason != "target_missing")
            {
                throw new Exception($"[测试 4] 应该返回 target_missing！当前: success={resMissing.Success}, reason={resMissing.FailureReason}");
            }
            Debug.Log("[测试 4] 食物不存在的异常处理校验成功！");

            // ===================================================
            // 验证 5. 非食物 -> not_food
            // ===================================================
            var resNotFood = Guishan.Execution.AtomicActionExecutor.Execute("consume", "consume", laotie, stone, simGraph);
            if (resNotFood.Success || resNotFood.FailureReason != "not_food")
            {
                throw new Exception($"[测试 5] 应该返回 not_food！当前: success={resNotFood.Success}, reason={resNotFood.FailureReason}");
            }
            Debug.Log("[测试 5] 目标为非食物的异常处理校验成功！");

            // ===================================================
            // 验证 6. nutrition <= 0 -> no_nutrition
            // ===================================================
            var resNoNutrition = Guishan.Execution.AtomicActionExecutor.Execute("consume", "consume", laotie, rottenApple, simGraph);
            if (resNoNutrition.Success || resNoNutrition.FailureReason != "no_nutrition")
            {
                throw new Exception($"[测试 6] 应该返回 no_nutrition！当前: success={resNoNutrition.Success}, reason={resNoNutrition.FailureReason}");
            }
            Debug.Log("[测试 6] 食物没有营养的异常处理校验成功！");

            // ===================================================
            // 验证 7. 已被消耗的食物再次消费 -> already_consumed
            // ===================================================
            var resAlreadyConsumed = Guishan.Execution.AtomicActionExecutor.Execute("consume", "consume", laotie, bread, simGraph);
            if (resAlreadyConsumed.Success || resAlreadyConsumed.FailureReason != "already_consumed")
            {
                throw new Exception($"[测试 7] 应该返回 already_consumed！当前: success={resAlreadyConsumed.Success}, reason={resAlreadyConsumed.FailureReason}");
            }
            Debug.Log("[测试 7] 二次消费的异常处理校验成功！");

            RunViewFieldBindingTest();

            Debug.Log("<color=green>====== [Custom Slice SUCCESS] 食物垂直切片所有单元测试均成功通过！ =====</color>");
        }

        /// <summary>
        /// GSHC seed_load.validator_tests_mounted — default food-slice profile only.
        /// Does not enable GUISHAN_ENABLE_LEGACY_BOX_VERIFICATION.
        /// </summary>
        private void RunSceneSeedExamProbe()
        {
            Debug.Log("[seed_load.validator_tests_mounted] START");
            Guishan.Brain.SceneSeed.SceneSeedValidatorTests.RunTests();
            Debug.Log("[seed_load.validator_tests_mounted] SUCCESS");
        }

        /// <summary>
        /// GSHC exec_process.exec_tests_mounted - default food-slice profile only.
        /// Does not enable GUISHAN_ENABLE_LEGACY_BOX_VERIFICATION.
        /// </summary>
        private void RunExecExamProbe()
        {
            Debug.Log("[exec_process.exec_tests_mounted] START");
            Guishan.Execution.ExecutionEngineTests.RunTests();
            Debug.Log("[exec_process.exec_tests_mounted] SUCCESS");
        }

        private void RunViewFieldBindingTest()
        {
            Debug.Log("[Test 22F] Running default-path View field binding regression.");

            WorldGraph viewGraph = new WorldGraph();
            string actorId = "view_field_actor";

            viewGraph.ApplyChange(new WorldChange
            {
                Type = ChangeType.AddNode,
                NodeId = actorId,
                NodeType = "Character",
                Category = "character",
                PositionValue = new Vector3(2f, 0f, 3f)
            });
            viewGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = actorId, Key = "name", StringValue = "Laotie View Probe" });
            viewGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = actorId, Key = "state", StringValue = "burning" });
            viewGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = actorId, Key = "prefab_id", StringValue = "prefab_missing_view_probe" });
            viewGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = actorId, Key = "prefab_path", StringValue = "Assets/Prefabs/MissingViewProbe.prefab" });
            viewGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = actorId, Key = "hp", FloatValue = 75f });
            viewGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = actorId, Key = "stamina", FloatValue = 40f });
            viewGraph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = actorId, Key = "tag_view_probe" });

            SyncPackage pkg = viewGraph.GetLatestPackage();
            if (pkg == null || pkg.Entities.Count != 1)
            {
                throw new Exception("[Test 22F-1] Character dirty package was not emitted on the default food-slice path.");
            }

            DirtyEntitySnapshot snap = pkg.Entities[0];
            if (snap.EntityId != actorId || snap.NodeType != "Character" || snap.Name != "Laotie View Probe" || snap.State != "burning")
            {
                throw new Exception("[Test 22F-2] Snapshot string fields were not copied from WorldGraph.");
            }
            if (!snap.HasHP || !snap.HasStamina || !Approximately(snap.HP, 75f) || !Approximately(snap.Stamina, 40f))
            {
                throw new Exception("[Test 22F-3] Snapshot HP/Stamina fields were not copied from WorldGraph.");
            }
            if (!snap.Tags.Contains("tag_view_probe") || snap.PrefabId != "prefab_missing_view_probe" || snap.PrefabPath != "Assets/Prefabs/MissingViewProbe.prefab")
            {
                throw new Exception("[Test 22F-4] Snapshot tags or prefab fields were not copied from WorldGraph.");
            }

            GameObject viewGo = new GameObject("ViewFieldBinding_Test");
            var view = viewGo.AddComponent<Guishan.View.EntityView>();
            view.ApplySnapshot(snap);

            if (view.CachedSnapshot.EntityId != actorId ||
                view.CachedSnapshot.NodeType != "Character" ||
                view.CachedSnapshot.Name != "Laotie View Probe" ||
                view.CachedSnapshot.State != "burning" ||
                !view.CachedSnapshot.Tags.Contains("tag_view_probe"))
            {
                throw new Exception("[Test 22F-5] EntityView did not cache snapshot identity/state/tag fields.");
            }
            if (!view.CachedSnapshot.HasHP || !view.CachedSnapshot.HasStamina ||
                !Approximately(view.CachedSnapshot.HP, 75f) ||
                !Approximately(view.CachedSnapshot.Stamina, 40f))
            {
                throw new Exception("[Test 22F-6] EntityView did not cache HP/Stamina fields.");
            }
            if (view.HPSlider == null || !view.HPSlider.gameObject.activeSelf || !Approximately(view.HPSlider.value, 0.75f))
            {
                throw new Exception("[Test 22F-7] EntityView HP slider did not reflect the snapshot.");
            }
            if (view.StaminaSlider == null || !view.StaminaSlider.gameObject.activeSelf || !Approximately(view.StaminaSlider.value, 0.4f))
            {
                throw new Exception("[Test 22F-8] EntityView Stamina slider did not reflect the snapshot.");
            }
            if (view.InfoTextMesh == null ||
                !view.InfoTextMesh.text.Contains("Laotie View Probe") ||
                !view.InfoTextMesh.text.Contains("burning"))
            {
                throw new Exception("[Test 22F-9] EntityView info text did not include name and state.");
            }

            string infoTextBeforePositionOnly = view.InfoTextMesh.text;
            float hpBeforePositionOnly = view.HPSlider.value;
            float staminaBeforePositionOnly = view.StaminaSlider.value;

            DirtyEntitySnapshot positionOnly = new DirtyEntitySnapshot
            {
                EntityId = actorId,
                Position = new Vector3(90f, 0f, 90f),
                Version = snap.Version + 1,
                PositionOnly = true,
                NodeType = "Character"
            };
            view.ApplySnapshot(positionOnly);

            if (view.TargetPosition != positionOnly.Position)
            {
                throw new Exception("[Test 22F-10] PositionOnly snapshot did not update TargetPosition.");
            }
            if (view.InfoTextMesh.text != infoTextBeforePositionOnly ||
                !Approximately(view.HPSlider.value, hpBeforePositionOnly) ||
                !Approximately(view.StaminaSlider.value, staminaBeforePositionOnly))
            {
                throw new Exception("[Test 22F-11] PositionOnly snapshot should not overwrite UI text or slider presentation.");
            }

            SyncPackagePool.ReleasePackage(pkg);
            UnityEngine.Object.DestroyImmediate(viewGo);

            WorldGraph locationGraph = new WorldGraph();
            locationGraph.ApplyChange(new WorldChange
            {
                Type = ChangeType.AddNode,
                NodeId = "loc_view_boundary",
                NodeType = "Location",
                Category = "location",
                PositionValue = Vector3.zero
            });
            locationGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = "loc_view_boundary", Key = "prefab_id", StringValue = "prefab_hut" });
            locationGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = "loc_view_boundary", Key = "prefab_path", StringValue = "Assets/Prefabs/Hut.prefab" });

            SyncPackage locationPkg = locationGraph.GetLatestPackage();
            if (locationPkg != null)
            {
                SyncPackagePool.ReleasePackage(locationPkg);
                throw new Exception("[Test 22F-12] Location should not be emitted by the current dirty View package whitelist.");
            }

            Debug.Log("[Test 22F] View field binding, PositionOnly presentation, and Location boundary regression passed on the default food-slice path.");
        }

        private bool Approximately(float a, float b)
        {
            return Mathf.Abs(a - b) <= 0.001f;
        }
    }
}
#endif
