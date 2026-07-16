using System;
using System.Collections.Generic;
using UnityEngine;
using Guishan.Box;
using Guishan.Shared;
using Guishan.Brain;
using Guishan.Brain.Planning;
using Guishan.Brain.Config;
using Guishan.Execution.Recipe;
using Guishan.Execution.StateSync;
using Guishan.Brain.SceneSeed;
using Guishan.Brain.Translation;
using Guishan.Brain.HybridEngine;
using Guishan.Brain.HybridEngine.Lifecycle;
using Guishan.Brain.Feedback;
using Guishan.Brain.Feedback.Core;
using Guishan.Brain.Feedback.Updater;
using Guishan.View;

namespace Guishan.Execution
{
    public static class ExecutionEngineTests
    {
        /// <summary>GSHC Play 窄探针：调度器生命周期 + move/pickup 集成（不跑 Router/负例全卷）。</summary>
        public static void RunGshcProbe()
        {
            IsolatePlayExam();
            try
            {
                TestDummyProcessLifecycle();
                TestMoveToAndPickupIntegration();
                TestPickupProcessRejectsNonPickable();
                TestTransactionBufferDoesNotTraceNoOpWorldChange();
            }
            finally
            {
                StateProjector.DisableThrottling = false;
            }
        }

        public static void RunTemplateAuthorityProbe()
        {
            IsolatePlayExam();
            TestTemplateAuthorityMapAndMaterialize();
        }

        /// <summary>C8 窄探针：iron_ingot DesignConfig formal 合流。</summary>
        public static void RunHybridC8TemplateMergeProbe()
        {
            IsolatePlayExam();
            TestTemplateDesignFormalMerge();
        }

        /// <summary>C9 窄探针：产品 loot/spawn 进 WorldGraph（非 ActiveEntities SSOT）。</summary>
        public static void RunHybridC9SpawnLootProbe()
        {
            IsolatePlayExam();
            TestProductSpawnLootToGraph();
        }

        /// <summary>C10 窄探针：旁路/生命周期产品路径审计。</summary>
        public static void RunHybridC10BypassAuditProbe()
        {
            IsolatePlayExam();
            TestHybridC10BypassAudit();
        }

        /// <summary>C4 窄探针：默认不注册 Spawner/Reclaimer 心跳 + 手动 OnTick 保留。</summary>
        public static void RunHybridC4LifecycleProbe()
        {
            IsolatePlayExam();
            TestHybridC4LifecycleHeartbeat();
        }

        public static void RunRecipeRegistryRuntimeProbe()
        {
            IsolatePlayExam();
            TestConsumeRouteThroughScheduler();
            TestRecipeMatcherBasicQueries();
        }

        /// <summary>
        /// GSHC Phase 2 负例/深度剖面：Router 拒绝、打断、消费路由等（不进默认 Play 烟测）。
        /// </summary>
        public static void RunExecNegativeProbe()
        {
            Debug.Log("<color=cyan>====== GSHC exec_process_negative profile (Phase 2) =====</color>");
            IsolatePlayExam();
            try
            {
                TestMoveToInterruption();
                TestZombieProcessWatchdog();
                TestSystemEventDispatcher();
                TestSystemEventDispatcherSourceValidationAndAtomicCount();
                TestConsumeRouteThroughScheduler();
                TestRecipeMatcherBasicQueries();
                TestBrainGateAndResetGuard();
                TestPlayerCommandRouter();
                TestPlayerOrderBoardQueueAndReplaceSemantics();
                Debug.Log("<color=green>====== [SUCCESS] exec_process_negative profile passed =====</color>");
            }
            catch (Exception ex)
            {
                Debug.LogError($"<color=red>====== [ERROR] exec_process_negative failed: {ex.Message} =====</color>\n{ex.StackTrace}");
                throw;
            }
        }

        /// <summary>M5 F1 窄探针：backpack_full + drop 正门（不跑 Router 全卷）。</summary>
        public static void RunM5F1InventoryProbe()
        {
            IsolatePlayExam();
            TestM5F1InventoryHeld();
            TestM5F1FarDropMovesBeforeDrop();
        }

        /// <summary>M5 F2 窄探针：点己 use_on 穿戴 + drop 卸装。</summary>
        public static void RunM5F2EquipmentProbe()
        {
            IsolatePlayExam();
            TestM5F2Equipment();
        }

        /// <summary>M5 F3 窄探针：入箱/出箱 + 满空拒 + 箱不可捡 + 点地 drop 回归。</summary>
        public static void RunM5F3ContainersProbe()
        {
            IsolatePlayExam();
            TestM5F3Containers();
        }

        /// <summary>P3 窄探针：AdaptiveTunableGate 白名单界内热调 / 越界与非法键拒绝。</summary>
        public static void RunAdaptiveTunableGateP3Probe()
        {
            if (!Guishan.Brain.Config.AdaptiveTunableGate.RunAcceptanceSelfCheck(out string report))
            {
                Debug.LogError($"<color=red>[AdaptiveTunableGate][P3] FAIL</color>\n{report}");
                throw new Exception("AdaptiveTunableGate P3 acceptance failed: " + report);
            }

            Debug.Log($"<color=green>[AdaptiveTunableGate][P3] PASS</color>\n{report}");
        }

        public static void RunTests()
        {
            Debug.Log("<color=cyan>====== 开始执行《归山：清河村》执行层集成测试 (DEC-063) =====</color>");

            IsolatePlayExam();

            try
            {
                TestDummyProcessLifecycle();
                TestMoveToAndPickupIntegration();
                TestPickupProcessRejectsNonPickable();
                TestMoveToInterruption();
                TestZombieProcessWatchdog();
                TestSystemEventDispatcher();
                TestSystemEventDispatcherSourceValidationAndAtomicCount();
                TestConsumeRouteThroughScheduler();
                TestRecipeMatcherBasicQueries();
                TestTemplateAuthorityMapAndMaterialize();
                TestHybridC4LifecycleHeartbeat();
                TestBrainGateAndResetGuard();
                TestPlayerCommandRouter();
                TestPlayerOrderBoardQueueAndReplaceSemantics();
                TestM5F1InventoryHeld();
                TestM5F1FarDropMovesBeforeDrop();
                TestM5F2Equipment();
                TestM5F3Containers();
                TestTransactionBufferDoesNotTraceNoOpWorldChange();
                TestWorldGraphPositionNumericMirror();
                TestPhaseRuleBridgeClockAlignment();
                TestPlayerFeedbackHygieneBHeavenlyDaoVoice();

                Debug.Log("<color=green>====== [SUCCESS] 所有执行层单元/集成测试均成功通过！ =====</color>");
            }
            catch (Exception ex)
            {
                Debug.LogError($"<color=red>====== [ERROR] 执行层单元测试失败: {ex.Message} =====</color>\n{ex.StackTrace}");
                throw;
            }
            finally
            {
                StateProjector.DisableThrottling = false;
            }
        }

        private static void IsolatePlayExam()
        {
            BrainGate.Clear();
            ActionScheduler.Instance.CancelAllActiveProcesses(new InterruptReason("exam_isolation", "ExecutionEngineTests", InterruptReason.L3));
            ActionScheduler.Instance.Clear();
            StateProjector.DisableThrottling = true;
            StateProjector.Instance.Clear();
        }

        private static void TestDummyProcessLifecycle()
        {
            Debug.Log("[Test] Running TestDummyProcessLifecycle...");

            WorldGraph graph = new WorldGraph();
            // 初始化 PlanningManager
            PlanningManager.Instance.Clear();
            PlanningManager.Instance.RegisterNPC("npc_test", "default");

            // 初始化 ActionScheduler
            ActionScheduler.Instance.Clear();
            ActionScheduler.Instance.Initialize(graph);
            BrainGate.Clear();

            var req = new ActionRequest("dummy", "npc_test", "target_dummy", "test_source", Time.time);
            req.string_args["neverComplete"] = "false";

            ActionScheduler.Instance.EnqueueRequest(req);

            // Tick 1: 启动 process
            ActionScheduler.Instance.Tick(0.1f);
            if (ActionScheduler.Instance.ActiveProcesses.Count != 1)
                throw new Exception("DummyProcess failed to start and enter activeProcesses.");

            var process = ActionScheduler.Instance.ActiveProcesses["npc_test"];
            if (process.IsComplete)
                throw new Exception("DummyProcess should not be complete on tick 1.");

            // Tick 9 more times
            for (int i = 0; i < 9; i++)
            {
                ActionScheduler.Instance.Tick(0.1f);
            }

            // At tick 10 (total 10 ticks), the process completes
            if (ActionScheduler.Instance.ActiveProcesses.Count != 0)
                throw new Exception("DummyProcess should have finalized and been removed from ActiveProcesses.");

            Debug.Log("✔ [Test] TestDummyProcessLifecycle Passed.");
        }

        private static void TestMoveToAndPickupIntegration()
        {
            Debug.Log("[Test] Running TestMoveToAndPickupIntegration...");

            WorldGraph graph = new WorldGraph();
            PlanningManager.Instance.Clear();
            PlanningManager.Instance.RegisterNPC("npc_laotie", "default");

            // 1. 设置老铁和面包节点
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "npc_laotie", StringValue = "Character" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "npc_laotie", Key = "x", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "npc_laotie", Key = "y", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "npc_laotie", Key = "z", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "npc_laotie", Key = "carry_capacity", FloatValue = 3f });

            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "item_bread", StringValue = "Item" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = "item_bread", Key = "tag_pickable" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "item_bread", Key = "x", FloatValue = 10f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "item_bread", Key = "y", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "item_bread", Key = "z", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = "item_bread", Key = "reserved_by", StringValue = "npc_laotie" });

            ActionScheduler.Instance.Clear();
            ActionScheduler.Instance.Initialize(graph);
            BrainGate.Clear();

            // 2. 发起 move_to 请求
            var moveReq = new ActionRequest("move_to", "npc_laotie", "item_bread", "test", Time.time);
            ActionScheduler.Instance.EnqueueRequest(moveReq);

            // 3. 运行 Tick 循环模拟移动过程 (Speed: 5.0m/s, Distance: 10m -> 需要 2 秒完成)
            // 注意：Enqueue 后 ActiveProcesses 仍为 0，必须先 Tick 才能启动进程。
            float dt = 0.5f;
            int maxTicks = 10;
            int ticks = 0;
            while (ticks < maxTicks)
            {
                ActionScheduler.Instance.Tick(dt);
                ticks++;

                var node = graph.GetNode("npc_laotie");
                float cx = node.GetNumericProp("x");
                Debug.Log($"[Test] Move Tick: x={cx:F2}. Position: {node.Position}");

                if (Mathf.Abs(cx - 10f) <= 0.1f)
                    break;
            }

            var laotieNode = graph.GetNode("npc_laotie");
            if (Mathf.Abs(laotieNode.GetNumericProp("x") - 10f) > 0.1f)
                throw new Exception($"NPC Laotie coordinates not aligned with target (x={laotieNode.GetNumericProp("x")}).");

            // Ensure any active MoveProcess is fully finalized before enqueuing pickup
            while (ActionScheduler.Instance.ActiveProcesses.ContainsKey("npc_laotie"))
            {
                ActionScheduler.Instance.Tick(0.1f);
            }

            // 4. 移动到位后，发起 pickup 请求
            var pickupReq = new ActionRequest("pickup", "npc_laotie", "item_bread", "test", Time.time);
            ActionScheduler.Instance.EnqueueRequest(pickupReq);

            // Tick 启动并执行 pickup (瞬发动作，在一个 Tick 内完成)
            ActionScheduler.Instance.Tick(0.1f);

            // 5. 验证结果性写入已提交
            if (laotieNode.GetNumericProp("has_food_item") < 0.5f)
                throw new Exception("Laotie should have has_food_item = 1.0f.");

            var edges = graph.GetInEdges("npc_laotie", "held_by");
            if (edges.Count != 1 || edges[0].FromId != "item_bread")
                throw new Exception("item_bread held_by npc_laotie edge not committed.");

            var breadNode = graph.GetNode("item_bread");
            if (breadNode.GetStringProp("holder_id") != "npc_laotie")
                throw new Exception("bread node holder_id does not match.");

            // 6. 验证清理性写入已执行 (reserved_by 释放，带持有者校验)
            if (breadNode.GetStringProp("reserved_by") != "")
                throw new Exception("bread reserved_by should be cleared after pickup.");

            Debug.Log("✔ [Test] TestMoveToAndPickupIntegration Passed.");
        }

        private static void TestPickupProcessRejectsNonPickable()
        {
            Debug.Log("[Test] Running TestPickupProcessRejectsNonPickable...");

            WorldGraph graph = new WorldGraph();

            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "npc_laotie", StringValue = "Character" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "npc_laotie", Key = "x", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "npc_laotie", Key = "z", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "npc_laotie", Key = "carry_capacity", FloatValue = 3f });

            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "static_stone", StringValue = "Object" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "static_stone", Key = "x", FloatValue = 0.5f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "static_stone", Key = "z", FloatValue = 0f });

            var process = new PickupProcess("npc_laotie", "static_stone", "test", graph);
            process.OnStart();

            if (!process.IsComplete || process.IsSuccess || process.Trace.FailureReason != "not_pickable")
                throw new Exception($"Expected not_pickable rejection, got success={process.IsSuccess} reason={process.Trace.FailureReason}");

            if (graph.GetInEdges("npc_laotie", "held_by").Count != 0)
                throw new Exception("Non-pickable target must not create held_by edge.");

            var targetNode = graph.GetNode("static_stone");
            if (targetNode.GetStringProp("holder_id", "") != "" || targetNode.GetStringProp("state", "") == "held")
                throw new Exception("Non-pickable target must not become held.");

            Debug.Log("鉁?[Test] TestPickupProcessRejectsNonPickable Passed.");
        }

        private static void TestMoveToInterruption()
        {
            Debug.Log("[Test] Running TestMoveToInterruption...");

            WorldGraph graph = new WorldGraph();
            PlanningManager.Instance.Clear();
            PlanningManager.Instance.RegisterNPC("npc_laotie", "default");

            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "npc_laotie", StringValue = "Character" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "npc_laotie", Key = "x", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "npc_laotie", Key = "y", FloatValue = 0f });

            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "item_bread", StringValue = "Item" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "item_bread", Key = "x", FloatValue = 10f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "item_bread", Key = "y", FloatValue = 0f });

            ActionScheduler.Instance.Clear();
            ActionScheduler.Instance.Initialize(graph);
            BrainGate.Clear();

            var moveReq = new ActionRequest("move_to", "npc_laotie", "item_bread", "test", Time.time);
            ActionScheduler.Instance.EnqueueRequest(moveReq);

            // Tick 1: 启动 move_to，锁住 BrainGate
            ActionScheduler.Instance.Tick(0.1f);
            if (!BrainGate.IsLocked("npc_laotie"))
                throw new Exception("BrainGate should be locked for long action.");

            // 打断
            var active = ActionScheduler.Instance.ActiveProcesses["npc_laotie"];
            var reason = new InterruptReason("combat_hit", "monster", InterruptReason.L2);
            InterruptManager.Interrupt(active, reason);

            // Tick 2: 处理器结算完成并清除活跃状态与释放门锁
            ActionScheduler.Instance.Tick(0.1f);

            if (ActionScheduler.Instance.ActiveProcesses.ContainsKey("npc_laotie"))
                throw new Exception("Laotie process should have been finalized.");

            if (BrainGate.IsLocked("npc_laotie"))
                throw new Exception("BrainGate should be unlocked after action failure.");

            // 验证 trace 中记录打断原因
            if (active.Trace.InterruptReason != "combat_hit" || active.Trace.Success)
                throw new Exception("Trace failure status mismatch.");

            Debug.Log("✔ [Test] TestMoveToInterruption Passed.");
        }

        private static void TestZombieProcessWatchdog()
        {
            Debug.Log("[Test] Running TestZombieProcessWatchdog...");

            WorldGraph graph = new WorldGraph();
            PlanningManager.Instance.Clear();
            PlanningManager.Instance.RegisterNPC("npc_zombie", "default");

            ActionScheduler.Instance.Clear();
            ActionScheduler.Instance.Initialize(graph);
            BrainGate.Clear();
            HealthMonitor.Instance.Clear();

            // 启动一个 NeverComplete 的时间敏感 dummy 动作
            var req = new ActionRequest("dummy", "npc_zombie", "target_dummy", "test", Time.time);
            req.string_args["neverComplete"] = "true";

            ActionScheduler.Instance.EnqueueRequest(req);
            ActionScheduler.Instance.Tick(0.1f); // 启动

            // 模拟 601 帧的 Tick
            for (int i = 0; i < 601; i++)
            {
                ActionScheduler.Instance.Tick(0.1f);
            }

            // 此时应该已被打断并尝试终止 3 次以上（因为我们每帧超额 Tick 均检测到超时）
            if (ActionScheduler.Instance.ActiveProcesses.ContainsKey("npc_zombie"))
                throw new Exception("Zombie process should be forcefully removed by HealthMonitor watchdog.");

            Debug.Log("✔ [Test] TestZombieProcessWatchdog Passed.");
        }

        private static void TestSystemEventDispatcher()
        {
            Debug.Log("[Test] Running TestSystemEventDispatcher...");

            WorldGraph graph = new WorldGraph();
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "loc_forest", StringValue = "Location" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "loc_forest", Key = "temperature", FloatValue = 20f });

            bool eventFired = false;
            GameEvent receivedEvent = null;
            SystemEventDispatcher.OnSystemEventDispatched += ev =>
            {
                eventFired = true;
                receivedEvent = ev;
            };

            // 发送系统雷击/气温外力更新 (路径 C)
            var change = new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "loc_forest", Key = "temperature", FloatValue = -5f };
            SystemEventDispatcher.ApplySystemChange("lightning_weather", change, graph);

            if (!eventFired || receivedEvent == null)
                throw new Exception("SystemChange event was not dispatched via SystemEventDispatcher.");

            if (receivedEvent.GetParam<string>("source") != "lightning_weather")
                throw new Exception("SystemChange parameters source mismatch.");

            if (graph.GetNode("loc_forest").GetNumericProp("temperature") != -5f)
                throw new Exception("Location temperature was not modified on graph.");

            Debug.Log("✔ [Test] TestSystemEventDispatcher Passed.");
        }

        private static void TestSystemEventDispatcherSourceValidationAndAtomicCount()
        {
            Debug.Log("[Test] Running TestSystemEventDispatcherSourceValidationAndAtomicCount...");

            // 1. Test empty/whitespace source does not write
            WorldGraph graph = new WorldGraph();
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "loc_swamp", StringValue = "Location" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "loc_swamp", Key = "temperature", FloatValue = 15f });

            bool eventFired = false;
            Action<GameEvent> handler = ev => { eventFired = true; };
            SystemEventDispatcher.OnSystemEventDispatched += handler;

            try
            {
                var change = new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "loc_swamp", Key = "temperature", FloatValue = 30f };
                SystemEventDispatcher.ApplySystemChange("", change, graph);

                if (eventFired)
                    throw new Exception("Event should not fire when source is empty!");

                if (graph.GetNode("loc_swamp").GetNumericProp("temperature") != 15f)
                    throw new Exception("Graph should not be modified when source is empty!");

                SystemEventDispatcher.ApplySystemChange("   ", change, graph);
                if (eventFired)
                    throw new Exception("Event should not fire when source is whitespace!");

                if (graph.GetNode("loc_swamp").GetNumericProp("temperature") != 15f)
                    throw new Exception("Graph should not be modified when source is whitespace!");
            }
            finally
            {
                SystemEventDispatcher.OnSystemEventDispatched -= handler;
            }

            // 2. Test AtomicActionExecutor WorldChangeCount equals actual successfully written count
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "actor_test", StringValue = "Character" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "actor_test", Key = "x", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "actor_test", Key = "y", FloatValue = 0f });

            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "target_test", StringValue = "Location" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "target_test", Key = "x", FloatValue = 5f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "target_test", Key = "y", FloatValue = 10f });

            var result = AtomicActionExecutor.Execute("act_001", "move_to", "actor_test", "target_test", graph);
            if (!result.Success)
                throw new Exception($"AtomicActionExecutor Execute failed: {result.FailureReason}");

            if (result.WorldChangeCount != 3)
                throw new Exception($"WorldChangeCount mismatch! Expected 3, got {result.WorldChangeCount}");

            var actorNode = graph.GetNode("actor_test");
            if (actorNode.GetNumericProp("x") != 5f || actorNode.GetNumericProp("y") != 10f || actorNode.GetNumericProp("is_at_food_location") != 1f)
                throw new Exception("Actor node coordinates or properties were not written correctly.");

            var helper = typeof(AtomicActionExecutor).GetMethod(
                "ApplyAtomicChange",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            if (helper == null)
                throw new Exception("AtomicActionExecutor private helper ApplyAtomicChange should exist.");

            var noopResult = new ExecutionResult
            {
                ActionId = "act_noop",
                AtomicAction = "test_noop",
                ActorId = "actor_test",
                TargetId = "missing_atomic_node"
            };
            helper.Invoke(null, new object[]
            {
                graph,
                new WorldChange
                {
                    Type = ChangeType.ModifyNumericProp,
                    NodeId = "missing_atomic_node",
                    Key = "hp",
                    FloatValue = 1f
                },
                noopResult
            });
            if (noopResult.WorldChangeCount != 0)
                throw new Exception("AtomicActionExecutor must not count rejected/no-op WorldChange writes.");

            Debug.Log("✔ [Test] TestSystemEventDispatcherSourceValidationAndAtomicCount Passed.");
        }

        private static void TestConsumeRouteThroughScheduler()
        {
            Debug.Log("[Test] Running TestConsumeRouteThroughScheduler...");

            WorldGraph graph = new WorldGraph();
            PlanningManager.Instance.Clear();
            PlanningManager.Instance.RegisterNPC("npc_consumer", "default");
            ConfigRegistry.LoadRecipeRegistry(RecipeRegistry.CreatePlayBaseline());

            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "npc_consumer", StringValue = "Character" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "npc_consumer", Key = "x", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "npc_consumer", Key = "y", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "npc_consumer", Key = "hunger", FloatValue = 70f });

            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "item_bread_consume", StringValue = "Item" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = "item_bread_consume", Key = "tag_food" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "item_bread_consume", Key = "nutrition", FloatValue = 40f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "item_bread_consume", Key = "hp", FloatValue = 10f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "item_bread_consume", Key = "amount", FloatValue = 1f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "item_bread_consume", Key = "x", FloatValue = 0.5f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "item_bread_consume", Key = "y", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddEdge, NodeId = "item_bread_consume", TargetId = "npc_consumer", Relation = "held_by", Category = "possession" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = "item_bread_consume", Key = "holder_id", StringValue = "npc_consumer" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = "item_bread_consume", Key = "state", StringValue = "held" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "npc_consumer", Key = "has_food_item", FloatValue = 1f });

            ActionScheduler.Instance.Clear();
            ActionScheduler.Instance.Initialize(graph);
            BrainGate.Clear();

            var req = new ActionRequest("consume", "npc_consumer", "item_bread_consume", "test", Time.time);
            ActionScheduler.Instance.EnqueueRequest(req);

            ActionScheduler.Instance.Tick(0.1f);

            if (ActionScheduler.Instance.PendingQueue.Count != 0)
                throw new Exception("Consume request should leave pending queue after scheduler tick.");

            if (ActionScheduler.Instance.ActiveProcesses.Count != 0)
                throw new Exception("ConsumeProcess should complete and finalize in one scheduler tick.");

            var actorNode = graph.GetNode("npc_consumer");
            var breadNode = graph.GetNode("item_bread_consume");
            if (actorNode.GetNumericProp("hunger") != 30f)
                throw new Exception($"Consume route should lower hunger to 30, got {actorNode.GetNumericProp("hunger")}.");

            if (actorNode.GetNumericProp("hunger_satisfied") != 1f)
                throw new Exception("Consume route should set hunger_satisfied.");

            if (breadNode.GetNumericProp("hp") != 0f || breadNode.GetNumericProp("amount") != 0f || !breadNode.HasTag("consumed"))
                throw new Exception("Consume route should mark food as consumed.");

            if (breadNode.GetStringProp("state") != "consumed")
                throw new Exception("Consumed food state should become consumed.");

            if (breadNode.GetStringProp("holder_id") != "")
                throw new Exception("Consumed food holder_id should be cleared.");

            if (graph.GetInEdges("npc_consumer", "held_by").Count != 0)
                throw new Exception("Consume should clear held_by so consumed food cannot be dropped from hand.");

            if (actorNode.GetNumericProp("has_food_item") != 0f)
                throw new Exception("Consume should clear actor has_food_item when the consumed food was the only held item.");

            bool canDropConsumed = DropRecipeCompiler.CanDrop(
                "npc_consumer",
                "item_bread_consume",
                graph,
                0.5f,
                0f,
                0.5f,
                out _,
                out string dropConsumedReason);
            if (canDropConsumed || dropConsumedReason != "not_holding")
                throw new Exception($"Consumed food must not be droppable, reason={dropConsumedReason}.");

            var repeatConsume = AtomicActionExecutor.Execute("consume", "consume", "npc_consumer", "item_bread_consume", graph);
            if (repeatConsume.Success || repeatConsume.FailureReason != "already_consumed")
                throw new Exception($"Repeat consume should fail with already_consumed, got success={repeatConsume.Success}, reason={repeatConsume.FailureReason}.");

            if (actorNode.GetNumericProp("hunger") != 30f ||
                breadNode.GetNumericProp("hp") != 0f ||
                breadNode.GetNumericProp("amount") != 0f ||
                !breadNode.HasTag("consumed") ||
                graph.GetInEdges("npc_consumer", "held_by").Count != 0)
                throw new Exception("Repeat consume must preserve consumed food and actor hunger state.");

            Debug.Log("鉁?[Test] TestConsumeRouteThroughScheduler Passed.");
        }

        private static void TestRecipeMatcherBasicQueries()
        {
            Debug.Log("[Test] Running TestRecipeMatcherBasicQueries...");

            WorldGraph graph = new WorldGraph();
            PlanningManager.Instance.Clear();
            PlanningManager.Instance.RegisterNPC("npc_matcher", "default");
            ConfigRegistry.LoadRecipeRegistry(new RecipeRegistry());

            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "npc_matcher", StringValue = "Character" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "npc_matcher", Key = "x", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "npc_matcher", Key = "y", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "npc_matcher", Key = "hunger", FloatValue = 60f });

            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "item_matcher_food", StringValue = "Item" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = "item_matcher_food", Key = "tag_pickable" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = "item_matcher_food", Key = "tag_food" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "item_matcher_food", Key = "nutrition", FloatValue = 35f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "item_matcher_food", Key = "hp", FloatValue = 10f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "item_matcher_food", Key = "amount", FloatValue = 1f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "item_matcher_food", Key = "x", FloatValue = 0.5f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "item_matcher_food", Key = "y", FloatValue = 0f });

            IReadOnlyList<RecipeCandidate> unregisteredCandidates = RecipeMatcher.Query("npc_matcher", "item_matcher_food", graph);
            if (ContainsRecipeAction(unregisteredCandidates, "consume"))
                throw new Exception("RecipeMatcher must not include consume when RecipeRegistry lacks baseline consume recipe.");
            if (ConsumeRecipeCompiler.CanConsume("npc_matcher", "item_matcher_food", graph, out string missingRecipeReason) || missingRecipeReason != "recipe_missing")
                throw new Exception($"Consume compiler should fail through registry absence, got '{missingRecipeReason}'.");

            ConfigRegistry.LoadRecipeRegistry(RecipeRegistry.CreatePlayBaseline());
            IReadOnlyList<RecipeCandidate> candidates = RecipeMatcher.Query("npc_matcher", "item_matcher_food", graph);
            if (!ContainsRecipeAction(candidates, "pickup"))
                throw new Exception("RecipeMatcher should include pickup for tag_pickable target.");
            if (!ContainsRecipeAction(candidates, "consume"))
                throw new Exception("RecipeMatcher should include consume for edible unconsumed food.");
            AssertRecipeActionsWhitelisted(candidates);

            IReadOnlyList<RecipeCandidate> wrappedCandidates = PlanningManager.Instance.QueryRecipeCandidates("npc_matcher", "item_matcher_food", graph);
            if (!ContainsRecipeAction(wrappedCandidates, "consume"))
                throw new Exception("PlanningManager query wrapper should forward RecipeMatcher candidates.");

            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = "item_matcher_food", Key = "consumed" });
            IReadOnlyList<RecipeCandidate> consumedCandidates = RecipeMatcher.Query("npc_matcher", "item_matcher_food", graph);
            if (ContainsRecipeAction(consumedCandidates, "consume"))
                throw new Exception("RecipeMatcher should not include consume for consumed food.");
            AssertRecipeActionsWhitelisted(consumedCandidates);

            Debug.Log("[PASS] [Test] TestRecipeMatcherBasicQueries Passed.");
        }

        private static void TestTemplateAuthorityMapAndMaterialize()
        {
            Debug.Log("[Test] Running TestTemplateAuthorityMapAndMaterialize...");

            ItemTemplateRegistry.Initialize();
            TemplateAuthorityMap.EnsureInitialized();

            foreach (string templateId in ItemTemplateRegistry.GetRegisteredTemplateIds())
            {
                if (TemplateAuthorityMap.Resolve(templateId) == TemplateAuthority.Unmapped)
                    throw new Exception($"Default ItemTemplate '{templateId}' must appear in TemplateAuthorityMap.");
            }

            if (!TemplateAuthorityMap.IsLegacyOnly("iron_sword"))
                throw new Exception("iron_sword should remain LegacyHybridOnly.");

            if (TemplateAuthorityMap.Resolve("iron_ingot") != TemplateAuthority.FormalDesignOrSeed)
                throw new Exception("iron_ingot must be FormalDesignOrSeed after C8 merge.");

            if (!TemplateDesignMergeResolver.HasFormalDesignBinding("iron_ingot"))
                throw new Exception("iron_ingot must bind a DesignConfig formal template.");

            if (!TemplateAuthorityMap.CanMaterialize(TemplateAuthorityMap.MaterializeWhitelistId))
                throw new Exception("iron_ingot must be on C3 materialize whitelist.");

            int activeBefore = Spawner.Instance.ActiveEntities.Count;
            WorldGraph graph = new WorldGraph();
            string nodeId = "c3_iron_ingot_box";

            if (!ItemTemplateGraphMaterializer.TryMaterializeItemTemplateToGraph(
                    TemplateAuthorityMap.MaterializeWhitelistId,
                    nodeId,
                    graph,
                    new Vector3(1f, 0f, 2f),
                    out string failReason))
            {
                throw new Exception($"Materialize iron_ingot into WorldGraph failed: {failReason}");
            }

            GraphNode node = graph.GetNode(nodeId);
            if (node == null)
                throw new Exception("Materialize must create graph node; ActiveEntities growth is not box authority.");

            if (!node.HasTag("tag_metal_product"))
                throw new Exception("Materialized iron_ingot must carry tag_metal_product from ItemTemplate.");

            if (!node.HasTag("tag_pickable"))
                throw new Exception("Materialized iron_ingot must carry tag_pickable from DesignConfig formal merge.");

            if (Math.Abs(node.GetNumericProp("hp", -1f) - 100f) > 0.001f)
                throw new Exception("Materialized iron_ingot must carry base_hp=100 from ItemTemplate.");

            if (Math.Abs(node.GetNumericProp("durability", -1f) - 80f) > 0.001f)
                throw new Exception("Materialized iron_ingot must carry durability=80 from DesignConfig formal merge.");

            // Assert / policy: ActiveEntities.Count growth ≠ 箱权威通过.
            int activeAfter = Spawner.Instance.ActiveEntities.Count;
            if (activeAfter != activeBefore)
                throw new Exception("C3 Materialize must not use Spawner.ActiveEntities as success signal.");

            if (ItemTemplateGraphMaterializer.TryMaterializeItemTemplateToGraph(
                    "oak_tree",
                    "c3_oak_should_fail",
                    graph,
                    null,
                    out string nonWhitelistReason) ||
                nonWhitelistReason != "not_in_materialize_whitelist")
            {
                throw new Exception("Non-whitelist templates must fail materialize with not_in_materialize_whitelist.");
            }

            Debug.Log("[PASS] [Test] TestTemplateAuthorityMapAndMaterialize Passed.");
        }

        private static void TestTemplateDesignFormalMerge()
        {
            Debug.Log("[Test] Running TestTemplateDesignFormalMerge...");

            ItemTemplateRegistry.Initialize();
            TemplateAuthorityMap.EnsureInitialized();

            if (TemplateAuthorityMap.Resolve("iron_ingot") != TemplateAuthority.FormalDesignOrSeed)
                throw new Exception("C8: iron_ingot authority must be FormalDesignOrSeed.");

            if (!TemplateDesignMergeResolver.HasFormalDesignBinding("iron_ingot"))
                throw new Exception("C8: iron_ingot must resolve DesignConfig formal template.");

            WorldGraph graph = new WorldGraph();
            string nodeId = "c8_iron_ingot_formal";
            if (!ItemTemplateGraphMaterializer.TryMaterializeItemTemplateToGraph(
                    "iron_ingot",
                    nodeId,
                    graph,
                    new Vector3(2f, 0f, 3f),
                    out string failReason))
            {
                throw new Exception($"C8 formal materialize failed: {failReason}");
            }

            GraphNode node = graph.GetNode(nodeId);
            if (node == null)
                throw new Exception("C8: materialize must create graph node.");

            if (!node.HasTag("tag_pickable"))
                throw new Exception("C8: formal merge must add tag_pickable from DesignConfig.");

            if (Math.Abs(node.GetNumericProp("durability", -1f) - 80f) > 0.001f)
                throw new Exception("C8: formal merge must add durability=80 from DesignConfig.");

            if (node.GetStringProp("name", "") != "Iron Ingot")
                throw new Exception("C8: formal merge must add name string prop from DesignConfig.");

            Debug.Log("[PASS] [Test] TestTemplateDesignFormalMerge Passed.");
        }

        private static void TestProductSpawnLootToGraph()
        {
            Debug.Log("[Test] Running TestProductSpawnLootToGraph...");

            ItemTemplateRegistry.Initialize();
            TemplateAuthorityMap.EnsureInitialized();
            Spawner.Instance.Clear();

            // 试卷图临时占 Locator；结束必须还原 Play 图，禁止 Unbind 后留下 null（SEC-08）
            WorldGraph previous = WorldGraphLocator.Active;
            WorldGraph graph = new WorldGraph();
            WorldGraphLocator.Bind(graph);
            try
            {
                string directNodeId = "c9_direct_iron_ingot";
                if (!ProductSpawnPort.TrySpawnToGraph(
                        "iron_ingot",
                        directNodeId,
                        new Vector3(3f, 0f, 1f),
                        graph,
                        out string directFail))
                {
                    throw new Exception($"C9 ProductSpawnPort direct spawn failed: {directFail}");
                }

                GraphNode direct = graph.GetNode(directNodeId);
                if (direct == null)
                    throw new Exception("C9 ProductSpawnPort must create WorldGraph node.");
                if (!direct.HasTag("tag_pickable"))
                    throw new Exception("C9 direct spawn must carry formal tag_pickable.");

                if (ProductSpawnPort.TrySpawnToGraph(
                        "oak_tree",
                        "c9_oak_should_fail",
                        null,
                        graph,
                        out string nonWhitelist) ||
                    nonWhitelist != "not_in_materialize_whitelist")
                {
                    throw new Exception("C9 non-whitelist spawn must fail with not_in_materialize_whitelist.");
                }

                HybridEntity ore = ItemTemplateRegistry.CreateEntity("iron_ore");
                if (ore == null)
                    throw new Exception("C9 iron_ore template missing.");
                ore.temperature = 1600f;
                ore.hp = 0f;
                ore.is_active = true;
                ore.SetPosition(new Vector3(4f, 0f, 2f));
                Spawner.Instance.ActiveEntities.Add(ore);

                int activeBefore = Spawner.Instance.ActiveEntities.Count;
                Reclaimer.Instance.OnTick(1.0f);

                bool foundIngot = false;
                foreach (GraphNode n in graph.GetAllNodes())
                {
                    if (n == null) continue;
                    if (string.Equals(n.GetStringProp("template_id", ""), "iron_ingot", StringComparison.Ordinal) &&
                        n.Id != directNodeId)
                    {
                        foundIngot = true;
                        if (!n.HasTag("tag_metal_product"))
                            throw new Exception("C9 Reclaimer loot node must carry tag_metal_product.");
                        break;
                    }
                }

                if (!foundIngot)
                    throw new Exception("C9 Reclaimer hot-ore loot must Materialize iron_ingot into WorldGraph.");

                // ActiveEntities growth alone is not box authority.
                int activeAfter = Spawner.Instance.ActiveEntities.Count;
                if (activeAfter > activeBefore + 1)
                    throw new Exception("C9 whitelist loot should prefer graph; unexpected ActiveEntities balloon.");

                Debug.Log("[PASS] [Test] TestProductSpawnLootToGraph Passed.");
            }
            finally
            {
                if (previous != null)
                    WorldGraphLocator.Bind(previous);
                else
                    WorldGraphLocator.Unbind(graph);
                Spawner.Instance.Clear();
            }
        }

        private static void TestHybridC10BypassAudit()
        {
            Debug.Log("[Test] Running TestHybridC10BypassAudit...");

            HybridLifecyclePolicy.ResetToDefault();
            if (HybridLifecyclePolicy.CurrentMode != HybridLifecycleMode.LegacyManualOnly ||
                HybridLifecyclePolicy.DefaultMode != HybridLifecycleMode.LegacyManualOnly)
            {
                throw new Exception("C10: default HybridLifecycleMode must be LegacyManualOnly (CR-060 product heartbeat).");
            }

            TimeManager ticker = TimeManager.Instance;
            if (ticker == null)
                throw new Exception("C10: TimeManager.Instance required.");

            ticker.UnregisterHeartbeat(Spawner.Instance);
            ticker.UnregisterHeartbeat(Reclaimer.Instance);
            HybridLifecyclePolicy.ApplyLifecycleHeartbeats(ticker);

            if (ticker.IsHeartbeatRegistered(Spawner.Instance))
                throw new Exception("C10 CR-060: Spawner must not be on product heartbeat.");
            if (ticker.IsHeartbeatRegistered(Reclaimer.Instance))
                throw new Exception("C10 CR-060: Reclaimer must not be on product heartbeat.");

            TemplateAuthorityMap.EnsureInitialized();
            if (!TemplateAuthorityMap.CanMaterialize("iron_ingot"))
                throw new Exception("C10: iron_ingot must remain on materialize whitelist (C9 product spawn).");

            // 故意空 Locator 验 graph_not_bound；结束后还原 Play 图（SEC-08，勿留下 null）
            WorldGraph previousForUnbound = WorldGraphLocator.Active;
            WorldGraphLocator.Clear();
            try
            {
                if (ProductSpawnPort.TrySpawnToActiveGraph(
                        "iron_ingot",
                        "c10_should_need_bind",
                        null,
                        out string unboundReason) ||
                    unboundReason != "graph_not_bound")
                {
                    throw new Exception("C10: ProductSpawnPort without WorldGraphLocator must fail graph_not_bound.");
                }
            }
            finally
            {
                if (previousForUnbound != null)
                    WorldGraphLocator.Bind(previousForUnbound);
            }

            // Residual CR-007/031: Hybrid init APIs still exist (PARK delete-dir); must not imply click bypass.
            if (typeof(ACEngine).GetMethod("Execute") == null)
                throw new Exception("C10: ACEngine.Execute still expected as residual Hybrid API (not product click path).");

            Debug.Log("[hybrid_c10.bypass_audit] CR-060 product heartbeat closed");
            Debug.Log("[hybrid_c10.bypass_audit] CR-007/031 Hybrid init residual PARK (not click bypass)");
            Debug.Log("[PASS] [Test] TestHybridC10BypassAudit Passed.");
        }

        private static void TestHybridC4LifecycleHeartbeat()
        {
            Debug.Log("[Test] Running TestHybridC4LifecycleHeartbeat...");

            ItemTemplateRegistry.Initialize();
            HybridLifecyclePolicy.ResetToDefault();

            if (HybridLifecyclePolicy.CurrentMode != HybridLifecycleMode.LegacyManualOnly ||
                HybridLifecyclePolicy.DefaultMode != HybridLifecycleMode.LegacyManualOnly)
            {
                throw new Exception("C4 default HybridLifecycleMode must be LegacyManualOnly.");
            }

            TimeManager ticker = TimeManager.Instance;
            if (ticker == null)
                throw new Exception("TimeManager.Instance required for C4 heartbeat assertions.");

            // Ensure clean: unregister then apply default policy path (same helper Bootstrap uses).
            ticker.UnregisterHeartbeat(Spawner.Instance);
            ticker.UnregisterHeartbeat(Reclaimer.Instance);
            HybridLifecyclePolicy.ApplyLifecycleHeartbeats(ticker);

            if (ticker.IsHeartbeatRegistered(Spawner.Instance))
                throw new Exception("spawner_heartbeat_absent failed: Spawner still registered under default LegacyManualOnly.");
            if (ticker.IsHeartbeatRegistered(Reclaimer.Instance))
                throw new Exception("reclaimer_heartbeat_absent failed: Reclaimer still registered under default LegacyManualOnly.");

            Debug.Log("[hybrid_c4.lifecycle_heartbeat] spawner_heartbeat_absent");
            Debug.Log("[hybrid_c4.lifecycle_heartbeat] reclaimer_heartbeat_absent");

            // Manual OnTick still works on singletons after Hybrid init (not new Spawner()).
            Spawner.Instance.Clear();
            HybridEntity seedling = ItemTemplateRegistry.CreateEntity("oak_tree");
            if (seedling == null)
                throw new Exception("oak_tree template missing for Spawner.OnTick manual path.");
            seedling.growth_progress = 0.5f;
            seedling.temperature = 20f;
            seedling.wetness = 10f;
            Spawner.Instance.ActiveEntities.Add(seedling);
            float growthBefore = seedling.growth_progress;
            Spawner.Instance.OnTick(1.0f);
            if (seedling.growth_progress <= growthBefore)
                throw new Exception("Spawner.Instance.OnTick must still advance growth in LegacyManualOnly.");

            Spawner.Instance.Clear();
            HybridEntity dead = ItemTemplateRegistry.CreateEntity("iron_ingot");
            if (dead == null)
                throw new Exception("iron_ingot template missing for Reclaimer.OnTick manual path.");
            string deadId = dead.entity_id;
            dead.hp = 0f;
            dead.is_active = true;
            Spawner.Instance.ActiveEntities.Add(dead);
            Reclaimer.Instance.OnTick(1.0f);
            bool deadStillActive = false;
            foreach (HybridEntity e in Spawner.Instance.ActiveEntities)
            {
                if (e != null && e.entity_id == deadId)
                {
                    deadStillActive = true;
                    break;
                }
            }
            if (deadStillActive)
                throw new Exception("Reclaimer.Instance.OnTick must still reclaim hp<=0 ActiveEntities.");

            Spawner.Instance.Clear();
            Debug.Log("[PASS] [Test] TestHybridC4LifecycleHeartbeat Passed.");
        }

        private static bool ContainsRecipeAction(IReadOnlyList<RecipeCandidate> candidates, string actionId)
        {
            foreach (RecipeCandidate candidate in candidates)
            {
                if (candidate.ActionId == actionId)
                {
                    return true;
                }
            }

            return false;
        }

        private static void AssertRecipeActionsWhitelisted(IReadOnlyList<RecipeCandidate> candidates)
        {
            foreach (RecipeCandidate candidate in candidates)
            {
                if (candidate.ActionId != "move_to" && candidate.ActionId != "pickup" && candidate.ActionId != "consume")
                {
                    throw new Exception($"RecipeMatcher returned non-C2 action: {candidate.ActionId}");
                }
            }
        }

        private static void TestBrainGateAndResetGuard()
        {
            Debug.Log("[Test] Running TestBrainGateAndResetGuard...");

            // 1. BrainGate counter tests
            BrainGate.Clear();
            if (BrainGate.IsLocked("npc_a")) throw new Exception("npc_a should not be locked initially.");

            BrainGate.Lock("npc_a");
            if (!BrainGate.IsLocked("npc_a")) throw new Exception("npc_a should be locked after 1st lock.");

            BrainGate.Lock("npc_a");
            BrainGate.Unlock("npc_a");
            if (!BrainGate.IsLocked("npc_a")) throw new Exception("npc_a should still be locked after lock*2 and unlock*1.");

            BrainGate.Unlock("npc_a");
            if (BrainGate.IsLocked("npc_a")) throw new Exception("npc_a should be unlocked after lock*2 and unlock*2.");

            // Unlock again should trigger warning, but remain unlocked (not negative counter)
            BrainGate.Unlock("npc_a");
            if (BrainGate.IsLocked("npc_a")) throw new Exception("npc_a should remain unlocked.");

            // 2. PlanningManager Locked replan request retention test
            WorldGraph graph = new WorldGraph();
            PlanningManager.Instance.Clear();
            PlanningManager.Instance.RegisterNPC("npc_b", "default");
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "npc_b", StringValue = "Character" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = "npc_b", Key = "npc_type", StringValue = "default" });

            // Force request a replan
            PlanningManager.Instance.ForceReplan("npc_b", "test");

            // Lock npc_b
            BrainGate.Lock("npc_b");

            // Tick planning once. Since locked, the request should be deferred and still in queue
            PlanningManager.Instance.UpdatePlanning(graph, 1.0f);

            // Unlock npc_b
            BrainGate.Unlock("npc_b");

            // Check if npc_b can still be replanned (i.e. request is retained, not discarded)
            var memory = PlanningManager.Instance.GetPlanMemory("npc_b");
            if (memory != null)
            {
                int prevCount = memory.ReplanCount;
                PlanningManager.Instance.UpdatePlanning(graph, 2.0f);
                if (memory.ReplanCount == prevCount)
                {
                    throw new Exception("npc_b replan request was lost or discarded.");
                }
            }
            else
            {
                throw new Exception("npc_b plan memory not found.");
            }

            // 3. L0 InterruptAll reset guard storm suppression test
            ActionScheduler.Instance.Clear();
            ActionScheduler.Instance.Initialize(graph);
            BrainGate.Clear();

            // Register dummy action
            var req1 = new ActionRequest("dummy", "npc_b", "target_dummy", "test", Time.time);
            ActionScheduler.Instance.EnqueueRequest(req1);
            ActionScheduler.Instance.Tick(0.1f); // Start dummy process

            // We call InterruptAll with L0 epoch_reset
            var reason = new InterruptReason("epoch_reset", "Resetter", InterruptReason.L0);
            ActionScheduler.Instance.InterruptAll(reason);

            // Tick scheduler to process any finalizations
            ActionScheduler.Instance.Tick(0.1f);

            if (BrainGate.IsResetting)
                throw new Exception("IsResetting should be false after InterruptAll completes.");

            Debug.Log("✔ [Test] TestBrainGateAndResetGuard Passed.");
        }

        private static void TestPlayerCommandRouter()
        {
            Debug.Log("[Test] Running TestPlayerCommandRouter...");

            WorldGraph graph = new WorldGraph();
            PlanningManager.Instance.Clear();
            PlanningManager.Instance.RegisterNPC("player", "default");

            // Setup player and pickable object
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "player", StringValue = "Character" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "player", Key = "x", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "player", Key = "y", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "player", Key = "z", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "player", Key = "carry_capacity", FloatValue = 3f });

            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "item_apple", StringValue = "Item" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = "item_apple", Key = "tag_pickable" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "item_apple", Key = "x", FloatValue = 0.5f }); // in range
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "item_apple", Key = "y", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "item_apple", Key = "z", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "loc_ground", StringValue = "Location" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddEdge, NodeId = "item_apple", TargetId = "loc_ground", Relation = "located_in", Category = "spatial" });

            ActionScheduler.Instance.Clear();
            ActionScheduler.Instance.Initialize(graph);
            BrainGate.Clear();

            PlayerOrderBoard.Instance.Initialize(graph);
            PlayerOrderBoard.Instance.Clear();

            PlayerCommandRouter.Instance.Initialize(graph);
            PlayerCommandRouter.Instance.PlayerId = "player";

            // Track rejections
            string lastRejectedReason = null;
            Action<string, string> rejectionHandler = (tId, reason) => { lastRejectedReason = reason; };
            PlayerCommandRouter.OnRejected += rejectionHandler;

            try
            {
                // Test 1: Ground click with valid coordinates -> move_to
                var groundSignal = new InputSignal
                {
                    Type = SignalType.ClickType,
                    Key = "GroundClick",
                    TargetId = null,
                    Parameters = new Dictionary<string, string>
                    {
                        { "x", "10.0" },
                        { "y", "0.0" },
                        { "z", "0.0" }
                    }
                };
                bool routedGround = PlayerCommandRouter.Instance.RouteClick(groundSignal, out var reasonGround);
                if (!routedGround || reasonGround != null)
                    throw new Exception("Ground Click with valid coordinates should succeed routing.");

                if (ActionScheduler.Instance.PendingQueue.Count != 1)
                    throw new Exception("Ground Click should enqueue a request.");

                var enqueuedReq = ActionScheduler.Instance.PendingQueue[0];
                if (enqueuedReq.action_id != "move_to" || enqueuedReq.target_id != "_ground" || enqueuedReq.numeric_args["x"] != 10f)
                    throw new Exception("Enqueued Ground Click request mismatch.");

                ActionScheduler.Instance.Clear();

                // Test 1a: Ground click at world origin should remain valid.
                var originGroundSignal = new InputSignal
                {
                    Type = SignalType.ClickType,
                    Key = "GroundClick",
                    SourceDevice = "mouse",
                    Position = Vector3.zero
                };
                bool routedOriginGround = PlayerCommandRouter.Instance.RouteClick(originGroundSignal, out var reasonOriginGround);
                if (!routedOriginGround || reasonOriginGround != null)
                    throw new Exception("Ground Click at world origin should succeed routing.");

                if (ActionScheduler.Instance.PendingQueue.Count != 1)
                    throw new Exception("Origin Ground Click should enqueue a request.");

                var originReq = ActionScheduler.Instance.PendingQueue[0];
                if (originReq.action_id != "move_to" || originReq.target_id != "_ground" || originReq.numeric_args["x"] != 0f || originReq.numeric_args["y"] != 0f)
                    throw new Exception("Enqueued origin Ground Click request mismatch.");

                ActionScheduler.Instance.Clear();

                // Test 1b: Ground click with missing coordinates -> invalid_ground
                var badGroundSignal = new InputSignal
                {
                    Type = SignalType.ClickType,
                    Key = "GroundClick",
                    TargetId = null
                };
                bool routedBadGround = PlayerCommandRouter.Instance.RouteClick(badGroundSignal, out var reasonBadGround);
                if (routedBadGround || reasonBadGround != "invalid_ground" || lastRejectedReason != "invalid_ground")
                    throw new Exception("Ground Click with invalid coordinates should be rejected as invalid_ground.");
                lastRejectedReason = null;

                // Test 2: Click on non-existent target -> target_missing
                var missingSignal = new InputSignal
                {
                    Type = SignalType.ClickType,
                    Key = "EntityClick",
                    TargetId = "non_existent_entity"
                };
                bool routedMissing = PlayerCommandRouter.Instance.RouteClick(missingSignal, out var reasonMissing);
                if (routedMissing || reasonMissing != "target_missing" || lastRejectedReason != "target_missing")
                    throw new Exception("Expected target_missing rejection.");
                lastRejectedReason = null;

                // Test 3: Click on non-pickable entity -> move_to
                graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "static_stone", StringValue = "Object" });
                var notPickableSignal = new InputSignal
                {
                    Type = SignalType.ClickType,
                    Key = "EntityClick",
                    TargetId = "static_stone"
                };
                bool routedNotPickable = PlayerCommandRouter.Instance.RouteClick(notPickableSignal, out var reasonNotPickable);
                if (!routedNotPickable || reasonNotPickable != null)
                    throw new Exception("Click on non-pickable entity should successfully route to move_to.");

                if (ActionScheduler.Instance.PendingQueue.Count != 1)
                    throw new Exception("Non-pickable EntityClick should enqueue a request.");

                var moveEntityReq = ActionScheduler.Instance.PendingQueue[0];
                if (moveEntityReq.action_id != "move_to" || moveEntityReq.target_id != "static_stone")
                    throw new Exception("Enqueued non-pickable EntityClick request mismatch.");

                ActionScheduler.Instance.Clear();

                // Test 4: Far pickable click should NOT reject. Instead, it should expand to move_to -> pickup.
                // The first enqueued request should be move_to targeting item_far_pear.
                graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "item_far_pear", StringValue = "Item" });
                graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = "item_far_pear", Key = "tag_pickable" });
                graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "item_far_pear", Key = "x", FloatValue = 5.0f }); // out of range horizontally
                graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "item_far_pear", Key = "z", FloatValue = 0f });
                var farSignal = new InputSignal
                {
                    Type = SignalType.ClickType,
                    Key = "EntityClick",
                    TargetId = "item_far_pear"
                };
                bool routedFar = PlayerCommandRouter.Instance.RouteClick(farSignal, out var reasonFar);
                if (!routedFar || reasonFar != null)
                    throw new Exception("Clicking far pickable should be accepted and expanded.");

                if (ActionScheduler.Instance.PendingQueue.Count != 1)
                    throw new Exception("Should have enqueued move_to request.");
                var farMoveReq = ActionScheduler.Instance.PendingQueue[0];
                if (farMoveReq.action_id != "move_to" || farMoveReq.target_id != "item_far_pear")
                    throw new Exception("Expected move_to targeting item_far_pear.");

                ActionScheduler.Instance.Clear();
                PlayerOrderBoard.Instance.Clear();
                lastRejectedReason = null;

                // Test 5: Already held check -> already_held
                graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "item_held_orange", StringValue = "Item" });
                graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = "item_held_orange", Key = "tag_pickable" });
                graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "item_held_orange", Key = "x", FloatValue = 0.5f }); // in range
                graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "item_held_orange", Key = "z", FloatValue = 0f });
                graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = "item_held_orange", Key = "holder_id", StringValue = "npc_laotie" }); // already held
                var heldSignal = new InputSignal
                {
                    Type = SignalType.ClickType,
                    Key = "EntityClick",
                    TargetId = "item_held_orange"
                };
                bool routedHeld = PlayerCommandRouter.Instance.RouteClick(heldSignal, out var reasonHeld);
                if (routedHeld || reasonHeld != "already_held" || lastRejectedReason != "already_held")
                    throw new Exception("Expected already_held rejection.");
                lastRejectedReason = null;

                // Test 6: Already consumed check -> already_consumed
                graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "item_consumed_banana", StringValue = "Item" });
                graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = "item_consumed_banana", Key = "tag_pickable" });
                graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "item_consumed_banana", Key = "x", FloatValue = 0.5f }); // in range
                graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "item_consumed_banana", Key = "z", FloatValue = 0f });
                graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = "item_consumed_banana", Key = "consumed" }); // consumed tag
                var consumedSignal = new InputSignal
                {
                    Type = SignalType.ClickType,
                    Key = "EntityClick",
                    TargetId = "item_consumed_banana"
                };
                bool routedConsumed = PlayerCommandRouter.Instance.RouteClick(consumedSignal, out var reasonConsumed);
                if (routedConsumed || reasonConsumed != "already_consumed" || lastRejectedReason != "already_consumed")
                    throw new Exception("Expected already_consumed rejection.");
                lastRejectedReason = null;

                // Test 7: Action locked check -> should NOT reject for controlled actor to allow replacement
                BrainGate.Lock("player");
                var lockedSignal = new InputSignal
                {
                    Type = SignalType.ClickType,
                    Key = "EntityClick",
                    TargetId = "item_apple"
                };
                bool routedLocked = PlayerCommandRouter.Instance.RouteClick(lockedSignal, out var reasonLocked);
                if (!routedLocked || reasonLocked != null)
                    throw new Exception("Player command click should NOT be rejected by action_locked.");
                BrainGate.Unlock("player");
                ActionScheduler.Instance.Clear();
                PlayerOrderBoard.Instance.Clear();
                lastRejectedReason = null;

                // Test 8: Player not found -> player_not_found
                PlayerCommandRouter.Instance.PlayerId = "non_existent_player";
                var badPlayerSignal = new InputSignal
                {
                    Type = SignalType.ClickType,
                    Key = "EntityClick",
                    TargetId = "item_apple"
                };
                bool routedBadPlayer = PlayerCommandRouter.Instance.RouteClick(badPlayerSignal, out var reasonBadPlayer);
                if (routedBadPlayer || reasonBadPlayer != "player_not_found" || lastRejectedReason != "player_not_found")
                    throw new Exception("Expected player_not_found rejection.");
                PlayerCommandRouter.Instance.PlayerId = "player";
                lastRejectedReason = null;

                // Ensure queue is empty before Test 9
                ActionScheduler.Instance.Clear();

                // Test 9: Success case
                var successSignal = new InputSignal
                {
                    Type = SignalType.ClickType,
                    Key = "EntityClick",
                    TargetId = "item_apple"
                };
                bool routedSuccess = PlayerCommandRouter.Instance.RouteClick(successSignal, out var reasonSuccess);
                if (!routedSuccess || reasonSuccess != null || lastRejectedReason != null)
                    throw new Exception("Router should accept valid entity and enqueue request.");

                if (ActionScheduler.Instance.PendingQueue.Count != 1)
                    throw new Exception("ActionRequest was not enqueued.");

                // Pickup 是瞬发：单 Tick 内启动并完成，勿断言 ActiveProcesses==1
                ActionScheduler.Instance.Tick(0.1f);
                if (ActionScheduler.Instance.ActiveProcesses.Count != 0)
                    throw new Exception("PickupProcess should finalize within one tick.");

                // Verify world changes committed
                var playerNode = graph.GetNode("player");
                if (playerNode.GetNumericProp("has_food_item") < 0.5f)
                    throw new Exception("has_food_item should be set on player.");

                var itemNode = graph.GetNode("item_apple");
                if (itemNode.GetStringProp("holder_id") != "player")
                    throw new Exception("holder_id should be player on item.");

                if (itemNode.GetStringProp("state") != "held")
                    throw new Exception("item state should be held after pickup.");

                if (itemNode.HasTag("held"))
                    throw new Exception("pickup should not add an unregistered bare held tag; state=held is authoritative.");

                var possessionEdges = graph.GetInEdges("player", "held_by");
                if (possessionEdges.Count != 1 || possessionEdges[0].FromId != "item_apple")
                    throw new Exception("held_by edge should connect item to player.");

                // Verify located_in edge is cleaned up (removed)
                var spatialEdges = graph.GetOutEdges("item_apple", "located_in");
                if (spatialEdges.Count != 0)
                    throw new Exception("located_in edge should have been removed.");

                var syncPackage = graph.GetLatestPackage();
                if (syncPackage == null)
                    throw new Exception("dirty pull package should include pickup changes.");

                DirtyEntitySnapshot itemSnapshot = null;
                for (int i = 0; i < syncPackage.Entities.Count; i++)
                {
                    if (syncPackage.Entities[i].EntityId == "item_apple")
                    {
                        itemSnapshot = syncPackage.Entities[i];
                        break;
                    }
                }

                if (itemSnapshot == null)
                    throw new Exception("Item snapshot should be included in dirty pull after pickup.");

                if (itemSnapshot.NodeType != "Item" || itemSnapshot.State != "held")
                    throw new Exception("Item dirty pull snapshot should carry NodeType=Item and state=held.");

                if (!WorldViewSync.ShouldRecycleSnapshot(itemSnapshot))
                    throw new Exception("WorldViewSync should recycle snapshots with state=held.");

                if (!WorldViewSync.ShouldRecycleSnapshot(new DirtyEntitySnapshot
                {
                    EntityId = "consumed_bread_view",
                    NodeType = "Item",
                    State = "consumed",
                    HP = 0f,
                    HasHP = true
                }))
                    throw new Exception("WorldViewSync should recycle snapshots with state=consumed.");

                if (!WorldViewSync.ShouldRecycleSnapshot(new DirtyEntitySnapshot
                {
                    EntityId = "depleted_food_view",
                    NodeType = "Item",
                    State = "depleted",
                    HP = 0f,
                    HasHP = true
                }))
                    throw new Exception("WorldViewSync should recycle snapshots with state=depleted.");

                var consumedTagSnapshot = new DirtyEntitySnapshot
                {
                    EntityId = "consumed_tag_food_view",
                    NodeType = "Item",
                    State = "available",
                    HP = 0f,
                    HasHP = true
                };
                consumedTagSnapshot.Tags.Add("consumed");
                if (!WorldViewSync.ShouldRecycleSnapshot(consumedTagSnapshot))
                    throw new Exception("WorldViewSync should recycle snapshots tagged consumed.");

                // Contract: recycle/suppress must not depend on an existing active View.
                // Held food already recycled its View; after consume (HP=0, state=consumed) it must
                // still be suppressed, otherwise LateUpdate would re-spawn it because HP>=0.
                if (!WorldViewSync.ShouldRecycleSnapshot(new DirtyEntitySnapshot
                    {
                        EntityId = "held_then_consumed_respawn_trap",
                        NodeType = "Item",
                        State = "consumed",
                        HP = 0f,
                        HasHP = true
                    }))
                    throw new Exception("Consumed snapshot must suppress View even when HP is 0 and no active View exists.");

                SyncPackagePool.ReleasePackage(syncPackage);

                // Test 9b: Space / UseHeld should use held food on self, not drop it.
                ActionScheduler.Instance.Clear();
                PlayerOrderBoard.Instance.Clear();
                lastRejectedReason = null;

                var useGraph = new WorldGraph();
                useGraph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "player", StringValue = "Character" });
                useGraph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "space_bread", StringValue = "Item" });
                useGraph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = "space_bread", Key = "tag_food" });
                useGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "space_bread", Key = "nutrition", FloatValue = 10f });
                useGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "space_bread", Key = "hp", FloatValue = 10f });
                useGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "space_bread", Key = "amount", FloatValue = 1f });
                useGraph.ApplyChange(new WorldChange { Type = ChangeType.AddEdge, NodeId = "space_bread", TargetId = "player", Relation = "held_by", Category = "possession" });
                PlayerOrderBoard.Instance.Initialize(useGraph);
                PlayerCommandRouter.Instance.Initialize(useGraph);
                PlayerCommandRouter.Instance.PlayerId = "player";
                ActionScheduler.Instance.Initialize(useGraph);

                var useHeldSignal = new InputSignal
                {
                    Type = SignalType.KeyPress,
                    Key = "UseHeld",
                    SourceDevice = "keyboard",
                    Parameters = new Dictionary<string, string> { { "key", "space" } }
                };
                bool routedUseHeld = PlayerCommandRouter.Instance.RouteClick(useHeldSignal, out var reasonUseHeld);
                if (!routedUseHeld || reasonUseHeld != null)
                    throw new Exception($"UseHeld should route held food to consume, reason={reasonUseHeld}.");

                if (ActionScheduler.Instance.PendingQueue.Count != 1)
                    throw new Exception("UseHeld food should enqueue exactly one request.");

                var useReq = ActionScheduler.Instance.PendingQueue[0];
                if (useReq.action_id != "consume" || useReq.target_id != "space_bread")
                    throw new Exception("UseHeld food should enqueue consume targeting held bread.");

                ActionScheduler.Instance.Clear();
                PlayerOrderBoard.Instance.Clear();
                lastRejectedReason = null;

                var badUseGraph = new WorldGraph();
                badUseGraph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "player", StringValue = "Character" });
                badUseGraph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "space_stick", StringValue = "Item" });
                badUseGraph.ApplyChange(new WorldChange { Type = ChangeType.AddEdge, NodeId = "space_stick", TargetId = "player", Relation = "held_by", Category = "possession" });
                PlayerOrderBoard.Instance.Initialize(badUseGraph);
                PlayerCommandRouter.Instance.Initialize(badUseGraph);
                PlayerCommandRouter.Instance.PlayerId = "player";
                ActionScheduler.Instance.Initialize(badUseGraph);

                bool routedBadUseHeld = PlayerCommandRouter.Instance.RouteClick(useHeldSignal, out var reasonBadUseHeld);
                if (routedBadUseHeld || reasonBadUseHeld != "not_usable" || lastRejectedReason != "not_usable")
                    throw new Exception($"UseHeld with plain item should reject not_usable, reason={reasonBadUseHeld}.");

                if (ActionScheduler.Instance.PendingQueue.Count != 0)
                    throw new Exception("UseHeld with plain item must not enqueue drop or any other request.");

                // Test 10: Process-level missing coordinates failure test (fails with invalid_nodes, doesn't crash)
                var invalidGroundReq = new ActionRequest("move_to", "player", "_ground", "test", Time.time);
                var failProcess = new MoveProcess(invalidGroundReq, graph);

                failProcess.OnStart(); // This should trigger OnComplete(false, "invalid_nodes")
                if (!failProcess.IsComplete || failProcess.IsSuccess)
                    throw new Exception("MoveProcess should fail when coordinates are missing.");

                if (failProcess.Trace.FailureReason != "invalid_nodes")
                    throw new Exception($"Expected invalid_nodes reason, got: {failProcess.Trace.FailureReason}");

                ActionScheduler.Instance.Clear();

                Debug.Log("✔ [Test] TestPlayerCommandRouter Passed.");
            }
            finally
            {
                PlayerCommandRouter.OnRejected -= rejectionHandler;
            }
        }

        /// <summary>
        /// M5 F1: backpack_full 失败 reason；drop 成功拆 held；not_holding 失败；空手 GroundClick 仍 move。
        /// </summary>
        private static void TestPlayerOrderBoardQueueAndReplaceSemantics()
        {
            Debug.Log("[Test] Running TestPlayerOrderBoardQueueAndReplaceSemantics...");

            var graph = new WorldGraph();
            ActionScheduler.Instance.Initialize(graph);
            ActionScheduler.Instance.Clear();
            PlayerOrderBoard.Instance.Initialize(graph);
            PlayerOrderBoard.Instance.Clear();
            BrainGate.Clear();

            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "player", StringValue = "NPC" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "player", Key = "x", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "player", Key = "y", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "player", Key = "z", FloatValue = 0f });

            PlayerOrderBoard.Instance.SubmitMoveTo("player", "_ground", 10f, 0f, 0f, false);
            if (ActionScheduler.Instance.PendingQueue.Count != 1)
                throw new Exception("Queue/replace: first click should enqueue one move_to request.");

            ActionScheduler.Instance.Tick(0.1f);
            if (!ActionScheduler.Instance.ActiveProcesses.TryGetValue("player", out var firstMove) ||
                firstMove.ActionId != "move_to")
                throw new Exception("Queue/replace: first move_to should be active after tick.");

            PlayerOrderBoard.Instance.SubmitMoveTo("player", "_ground", 12f, 0f, 0f, true);
            if (!ActionScheduler.Instance.ActiveProcesses.ContainsKey("player"))
                throw new Exception("Queue/replace: queue=true must not interrupt the active move_to.");
            if (ActionScheduler.Instance.PendingQueue.Count != 0)
                throw new Exception("Queue/replace: queued order should stay on PlayerOrderBoard while actor is busy.");

            PlayerOrderBoard.Instance.SubmitMoveTo("player", "_ground", -3f, 0f, 0f, false);
            if (ActionScheduler.Instance.ActiveProcesses.ContainsKey("player"))
                throw new Exception("Queue/replace: queue=false should interrupt the active move_to immediately.");
            if (ActionScheduler.Instance.PendingQueue.Count != 1)
                throw new Exception("Queue/replace: replacement click should leave exactly one scheduler request.");

            var replacement = ActionScheduler.Instance.PendingQueue[0];
            if (replacement.action_id != "move_to" ||
                !replacement.numeric_args.TryGetValue("x", out var replacementX) ||
                Mathf.Abs(replacementX + 3f) > 0.01f)
                throw new Exception("Queue/replace: replacement request should be the latest click target.");

            ActionScheduler.Instance.Tick(0.1f);
            if (!ActionScheduler.Instance.ActiveProcesses.TryGetValue("player", out var replacementMove) ||
                replacementMove.ActionId != "move_to")
                throw new Exception("Queue/replace: replacement move_to should start after scheduler tick.");

            ActionScheduler.Instance.Clear();
            PlayerOrderBoard.Instance.Clear();
            BrainGate.Clear();

            Debug.Log("✔ [Test] TestPlayerOrderBoardQueueAndReplaceSemantics Passed.");
        }

        private static void TestM5F1InventoryHeld()
        {
            Debug.Log("[Test] Running TestM5F1InventoryHeld...");
            Debug.Log("[m5_f1.inventory_held] START");

            var graph = new WorldGraph();
            ActionScheduler.Instance.Initialize(graph);
            ActionScheduler.Instance.Clear();
            PlayerOrderBoard.Instance.Initialize(graph);
            PlayerOrderBoard.Instance.Clear();
            PlayerCommandRouter.Instance.Initialize(graph);
            PlayerCommandRouter.Instance.PlayerId = "player";

            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "player", StringValue = "NPC" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "player", Key = "x", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "player", Key = "z", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "player", Key = "carry_capacity", FloatValue = 1f });

            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "item_slot_a", StringValue = "Item" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = "item_slot_a", Key = "tag_pickable" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "item_slot_a", Key = "x", FloatValue = 0.3f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "item_slot_a", Key = "z", FloatValue = 0f });

            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "item_slot_b", StringValue = "Item" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = "item_slot_b", Key = "tag_pickable" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "item_slot_b", Key = "x", FloatValue = 0.4f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "item_slot_b", Key = "z", FloatValue = 0f });

            // A: pickup first item
            var pickA = new InputSignal
            {
                Type = SignalType.ClickType,
                Key = "EntityClick",
                TargetId = "item_slot_a"
            };
            if (!PlayerCommandRouter.Instance.RouteClick(pickA, out _))
                throw new Exception("M5 F1: first pickup should route.");
            ActionScheduler.Instance.Tick(0.1f);
            if (graph.GetNode("item_slot_a").GetStringProp("state") != "held")
                throw new Exception("M5 F1: first item should be held.");

            // B: second pickup → backpack_full; no held_by for B
            var pickBReq = new ActionRequest("pickup", "player", "item_slot_b", "test", Time.time);
            ActionScheduler.Instance.EnqueueRequest(pickBReq);
            ActionScheduler.Instance.Tick(0.1f);

            var heldAfterFull = graph.GetInEdges("player", "held_by");
            if (heldAfterFull.Count != 1 || heldAfterFull[0].FromId != "item_slot_a")
                throw new Exception("M5 F1: backpack_full must not add second held edge.");
            if (graph.GetNode("item_slot_b").GetStringProp("state", "") == "held")
                throw new Exception("M5 F1: second item must not become held when full.");

            // Direct process assert for reason string
            ActionScheduler.Instance.Clear();
            // re-seed held state after Clear buffers (graph still has item_slot_a held)
            var fullProbe = new PickupProcess("player", "item_slot_b", "probe", graph);
            // Need a transaction buffer — enqueue so Scheduler owns lifecycle
            ActionScheduler.Instance.Initialize(graph);
            var fullReq = new ActionRequest("pickup", "player", "item_slot_b", "test", Time.time);
            ActionScheduler.Instance.EnqueueRequest(fullReq);
            ActionScheduler.Instance.Tick(0.1f);
            // Factory path: if fail, no edge. Reason string validated via direct OnStart without buffer... use DropProcess style:
            // Construct pickup without scheduler commit for reason:
            var failPickup = new PickupProcess("player", "item_slot_b", "m5f1", graph);
            failPickup.OnStart();
            if (!failPickup.IsComplete || failPickup.IsSuccess || failPickup.Trace.FailureReason != "backpack_full")
                throw new Exception($"M5 F1: expected backpack_full, got success={failPickup.IsSuccess} reason={failPickup.Trace.FailureReason}");

            // C: holding + near GroundClick → drop（远距会先 move，本测用近点避免瞬移错觉）
            ActionScheduler.Instance.Clear();
            PlayerOrderBoard.Instance.Clear();
            var dropSignal = new InputSignal
            {
                Type = SignalType.ClickType,
                Key = "GroundClick",
                Parameters = new Dictionary<string, string>
                {
                    { "x", "0.5" },
                    { "y", "0" },
                    { "z", "0.5" }
                }
            };
            if (!PlayerCommandRouter.Instance.RouteClick(dropSignal, out _))
                throw new Exception("M5 F1: GroundClick while holding should route drop.");
            ActionScheduler.Instance.Tick(0.1f);

            var dropped = graph.GetNode("item_slot_a");
            if (dropped.GetStringProp("state") != "available")
                throw new Exception("M5 F1: dropped item state should be available.");
            if (!string.IsNullOrEmpty(dropped.GetStringProp("holder_id", "")))
                throw new Exception("M5 F1: holder_id should be cleared after drop.");
            if (Mathf.Abs(dropped.GetNumericProp("x") - 0.5f) > 0.01f || Mathf.Abs(dropped.GetNumericProp("z") - 0.5f) > 0.01f)
                throw new Exception("M5 F1: dropped item coords should match near GroundClick.");
            if (Vector3.Distance(dropped.Position, new Vector3(0.5f, 0f, 0.5f)) > 0.01f)
                throw new Exception("M5 F1: dropped item GraphNode.Position must match drop coords (View reads Position).");
            if (graph.GetInEdges("player", "held_by").Count != 0)
                throw new Exception("M5 F1: player should hold nothing after drop.");

            // D: empty hands GroundClick → move_to (not drop)
            ActionScheduler.Instance.Clear();
            PlayerOrderBoard.Instance.Clear();
            var moveSignal = new InputSignal
            {
                Type = SignalType.ClickType,
                Key = "GroundClick",
                Parameters = new Dictionary<string, string>
                {
                    { "x", "5" },
                    { "y", "0" },
                    { "z", "5" }
                }
            };
            if (!PlayerCommandRouter.Instance.RouteClick(moveSignal, out _))
                throw new Exception("M5 F1: empty GroundClick should still route.");

            bool sawMove = false;
            ActionScheduler.Instance.Tick(0.01f);
            foreach (var req in ActionScheduler.Instance.PendingQueue)
            {
                if (req.action_id == "move_to") sawMove = true;
            }
            if (!sawMove && ActionScheduler.Instance.ActiveProcesses.TryGetValue("player", out var moveProc) &&
                moveProc.ActionId == "move_to")
                sawMove = true;
            if (!sawMove)
                throw new Exception("M5 F1: empty GroundClick must submit move_to (regression).");

            ActionScheduler.Instance.Clear();
            PlayerOrderBoard.Instance.Clear();

            // E: not_holding via DropProcess direct
            var orphanDrop = new ActionRequest("drop", "player", "item_slot_b", "test", Time.time);
            orphanDrop.numeric_args["x"] = 1f;
            orphanDrop.numeric_args["y"] = 0f;
            orphanDrop.numeric_args["z"] = 1f;
            var orphanProc = new DropProcess(orphanDrop, graph);
            orphanProc.OnStart();
            if (!orphanProc.IsComplete || orphanProc.IsSuccess || orphanProc.Trace.FailureReason != "not_holding")
                throw new Exception($"M5 F1: expected not_holding, got {orphanProc.Trace.FailureReason}");

            Debug.Log("[m5_f1.inventory_held] SUCCESS");
            Debug.Log("✔ [Test] TestM5F1InventoryHeld Passed.");
        }

        /// <summary>
        /// M5 F2: 捡可装备 → 点己 use_on → equipped_item；not_equippable；slot_occupied；drop 卸落地。
        /// </summary>
        private static void TestM5F2Equipment()
        {
            Debug.Log("[Test] Running TestM5F2Equipment...");
            Debug.Log("[m5_f2.equipment] START");

            var graph = new WorldGraph();
            ActionScheduler.Instance.Initialize(graph);
            ActionScheduler.Instance.Clear();
            PlayerOrderBoard.Instance.Initialize(graph);
            PlayerOrderBoard.Instance.Clear();
            PlayerCommandRouter.Instance.Initialize(graph);
            PlayerCommandRouter.Instance.PlayerId = "player";
            BrainGate.Clear();

            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "player", StringValue = "NPC" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "player", Key = "x", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "player", Key = "y", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "player", Key = "z", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "player", Key = "carry_capacity", FloatValue = 3f });

            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "charm", StringValue = "Item" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = "charm", Key = "tag_pickable" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = "charm", Key = "tag_equippable" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "charm", Key = "x", FloatValue = 0.2f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "charm", Key = "z", FloatValue = 0f });

            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "bread", StringValue = "Item" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = "bread", Key = "tag_pickable" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "bread", Key = "x", FloatValue = 0.3f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "bread", Key = "z", FloatValue = 0f });

            // A: pickup charm
            var pickCharm = new InputSignal
            {
                Type = SignalType.ClickType,
                Key = "EntityClick",
                TargetId = "charm"
            };
            if (!PlayerCommandRouter.Instance.RouteClick(pickCharm, out _))
                throw new Exception("M5 F2: charm pickup should route.");
            ActionScheduler.Instance.Tick(0.1f);
            if (graph.GetNode("charm").GetStringProp("state") != "held")
                throw new Exception("M5 F2: charm should be held.");

            // B: click self → use_on equip
            var clickSelf = new InputSignal
            {
                Type = SignalType.ClickType,
                Key = "EntityClick",
                TargetId = "player"
            };
            if (!PlayerCommandRouter.Instance.RouteClick(clickSelf, out _))
                throw new Exception("M5 F2: click self should route use_on.");
            ActionScheduler.Instance.Tick(0.1f);

            if (graph.GetNode("player").GetStringProp("equipped_item", "") != "charm")
                throw new Exception("M5 F2: player.equipped_item should be charm.");
            if (graph.GetNode("charm").GetStringProp("state") != "equipped")
                throw new Exception("M5 F2: charm state should be equipped.");
            if (graph.GetInEdges("player", "held_by").Count != 0)
                throw new Exception("M5 F2: held_by must be cleared after equip (no ghost dual-state).");
            if (!string.IsNullOrEmpty(graph.GetNode("charm").GetStringProp("holder_id", "")))
                throw new Exception("M5 F2: holder_id must be cleared after equip.");

            // C: pickup while equipped → slot_occupied
            var pickWhileEq = new PickupProcess("player", "bread", "m5f2", graph);
            pickWhileEq.OnStart();
            if (!pickWhileEq.IsComplete || pickWhileEq.IsSuccess || pickWhileEq.Trace.FailureReason != "slot_occupied")
                throw new Exception($"M5 F2: expected slot_occupied on pickup while equipped, got {pickWhileEq.Trace.FailureReason}");

            // D: GroundClick → drop equipped
            var groundDrop = new InputSignal
            {
                Type = SignalType.ClickType,
                Key = "GroundClick",
                Parameters = new Dictionary<string, string>
                {
                    { "x", "0.5" },
                    { "y", "0" },
                    { "z", "0.5" }
                }
            };
            if (!PlayerCommandRouter.Instance.RouteClick(groundDrop, out _))
                throw new Exception("M5 F2: GroundClick while equipped should route drop.");
            ActionScheduler.Instance.Tick(0.1f);

            if (!string.IsNullOrEmpty(graph.GetNode("player").GetStringProp("equipped_item", "")))
                throw new Exception("M5 F2: equipped_item should clear after drop.");
            if (graph.GetNode("charm").GetStringProp("state") != "available")
                throw new Exception("M5 F2: charm should be available on ground.");
            if (Mathf.Abs(graph.GetNode("charm").GetNumericProp("x", -99f) - 0.5f) > 0.01f)
                throw new Exception("M5 F2: charm drop x should match GroundClick.");

            // E: not_equippable — hold bread, click self
            ActionScheduler.Instance.Clear();
            PlayerOrderBoard.Instance.Clear();
            if (!PlayerCommandRouter.Instance.RouteClick(new InputSignal
            {
                Type = SignalType.ClickType,
                Key = "EntityClick",
                TargetId = "bread"
            }, out _))
                throw new Exception("M5 F2: bread pickup should route.");
            ActionScheduler.Instance.Tick(0.1f);

            if (!PlayerCommandRouter.Instance.RouteClick(clickSelf, out _))
                throw new Exception("M5 F2: click self with bread should still route.");
            ActionScheduler.Instance.Tick(0.1f);

            // Process fails with not_equippable; bread remains held
            if (graph.GetNode("bread").GetStringProp("state") != "held")
                throw new Exception("M5 F2: non-equippable click-self must not consume held bread.");
            if (!string.IsNullOrEmpty(graph.GetNode("player").GetStringProp("equipped_item", "")))
                throw new Exception("M5 F2: equipped_item must stay empty after not_equippable.");

            var failEquip = new UseOnProcess(
                new ActionRequest("use_on", "player", "bread", "test", Time.time)
                {
                    string_args = new Dictionary<string, string> { { "on", "self" } }
                },
                graph);
            failEquip.OnStart();
            if (!failEquip.IsComplete || failEquip.IsSuccess || failEquip.Trace.FailureReason != "not_equippable")
                throw new Exception($"M5 F2: expected not_equippable, got {failEquip.Trace.FailureReason}");

            // F: slot_occupied on second equip while still wearing (re-equip path)
            ActionScheduler.Instance.Clear();
            PlayerOrderBoard.Instance.Clear();
            // drop bread first via process success path already held — release bread then re-setup charm wear
            var dropBread = new ActionRequest("drop", "player", "bread", "test", Time.time);
            dropBread.numeric_args["x"] = 1f;
            dropBread.numeric_args["y"] = 0f;
            dropBread.numeric_args["z"] = 1f;
            ActionScheduler.Instance.EnqueueRequest(dropBread);
            ActionScheduler.Instance.Tick(0.1f);

            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = "charm", Key = "tag_equippable" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = "charm", Key = "state", StringValue = "available" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "charm", Key = "x", FloatValue = 0.2f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "charm", Key = "z", FloatValue = 0f });

            if (!PlayerCommandRouter.Instance.RouteClick(pickCharm, out _))
                throw new Exception("M5 F2: re-pickup charm should route.");
            ActionScheduler.Instance.Tick(0.1f);
            if (!PlayerCommandRouter.Instance.RouteClick(clickSelf, out _))
                throw new Exception("M5 F2: re-equip click self should route.");
            ActionScheduler.Instance.Tick(0.1f);
            if (graph.GetNode("player").GetStringProp("equipped_item", "") != "charm")
                throw new Exception("M5 F2: re-equip should set equipped_item.");

            // force hold a second equippable while already equipped is blocked at pickup — so direct UseOnProcess with ghost held:
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "charm2", StringValue = "Item" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = "charm2", Key = "tag_equippable" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = "charm2", Key = "holder_id", StringValue = "player" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddEdge, NodeId = "charm2", TargetId = "player", Relation = "held_by", Category = "possession" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = "charm2", Key = "state", StringValue = "held" });

            var slotFail = new UseOnProcess(
                new ActionRequest("use_on", "player", "charm2", "test", Time.time)
                {
                    string_args = new Dictionary<string, string> { { "on", "self" } }
                },
                graph);
            slotFail.OnStart();
            if (!slotFail.IsComplete || slotFail.IsSuccess || slotFail.Trace.FailureReason != "slot_occupied")
                throw new Exception($"M5 F2: expected slot_occupied on second equip, got {slotFail.Trace.FailureReason}");

            Debug.Log("[m5_f2.equipment] SUCCESS");
            Debug.Log("✔ [Test] TestM5F2Equipment Passed.");
        }

        /// <summary>
        /// M5 F3: put/take 正门；container_full/empty；target_not_container；箱不可捡；点地 drop 回归。
        /// </summary>
        private static void TestM5F3Containers()
        {
            Debug.Log("[Test] Running TestM5F3Containers...");
            Debug.Log("[m5_f3.containers] START");

            var graph = new WorldGraph();
            ActionScheduler.Instance.Initialize(graph);
            ActionScheduler.Instance.Clear();
            PlayerOrderBoard.Instance.Initialize(graph);
            PlayerOrderBoard.Instance.Clear();
            PlayerCommandRouter.Instance.Initialize(graph);
            PlayerCommandRouter.Instance.PlayerId = "player";
            BrainGate.Clear();

            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "player", StringValue = "NPC" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "player", Key = "x", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "player", Key = "y", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "player", Key = "z", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "player", Key = "carry_capacity", FloatValue = 1f });

            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "chest", StringValue = "Object" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = "chest", Key = "tag_container" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "chest", Key = "x", FloatValue = 0.2f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "chest", Key = "y", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "chest", Key = "z", FloatValue = 0f });

            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "stick", StringValue = "Item" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = "stick", Key = "tag_pickable" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "stick", Key = "x", FloatValue = 0.3f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "stick", Key = "z", FloatValue = 0f });

            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "bread", StringValue = "Item" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = "bread", Key = "tag_pickable" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "bread", Key = "x", FloatValue = 0.4f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "bread", Key = "z", FloatValue = 0f });

            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "rock", StringValue = "Object" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "rock", Key = "x", FloatValue = 0.2f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "rock", Key = "z", FloatValue = 0f });

            // A: pickup stick then click chest → put into
            var pickStick = new InputSignal { Type = SignalType.ClickType, Key = "EntityClick", TargetId = "stick" };
            if (!PlayerCommandRouter.Instance.RouteClick(pickStick, out _))
                throw new Exception("M5 F3: pickup stick should route.");
            ActionScheduler.Instance.Tick(0.1f);
            if (graph.GetNode("stick").GetStringProp("state") != "held")
                throw new Exception("M5 F3: stick should be held before put.");

            var clickChest = new InputSignal { Type = SignalType.ClickType, Key = "EntityClick", TargetId = "chest" };
            if (!PlayerCommandRouter.Instance.RouteClick(clickChest, out _))
                throw new Exception("M5 F3: put-into click chest should route.");
            ActionScheduler.Instance.Tick(0.1f);

            if (graph.GetInEdges("player", "held_by").Count != 0)
                throw new Exception("M5 F3: player must hold nothing after put-into.");
            var stickInChest = graph.GetOutEdges("stick", "located_in");
            bool locatedInChest = false;
            if (stickInChest != null)
            {
                foreach (var e in stickInChest)
                {
                    if (e.ToId == "chest") { locatedInChest = true; break; }
                }
            }
            if (!locatedInChest)
                throw new Exception("M5 F3: stick must have located_in → chest after put.");
            if (graph.GetInEdges("chest", "located_in").Count != 1)
                throw new Exception("M5 F3: chest should have exactly one content edge.");

            // B: empty chest take while still full is wrong path — first take stick out
            if (!PlayerCommandRouter.Instance.RouteClick(clickChest, out _))
                throw new Exception("M5 F3: take-from click chest should route.");
            ActionScheduler.Instance.Tick(0.1f);
            if (graph.GetNode("stick").GetStringProp("state") != "held")
                throw new Exception("M5 F3: stick should return to held after take-from.");
            if (graph.GetInEdges("chest", "located_in").Count != 0)
                throw new Exception("M5 F3: chest should be empty after take.");

            // C: put again then container_full on second put
            if (!PlayerCommandRouter.Instance.RouteClick(clickChest, out _))
                throw new Exception("M5 F3: second put-into should route.");
            ActionScheduler.Instance.Tick(0.1f);
            if (graph.GetInEdges("chest", "located_in").Count != 1)
                throw new Exception("M5 F3: stick should be back in chest.");

            // Hold bread while chest full → container_full
            ActionScheduler.Instance.Clear();
            PlayerOrderBoard.Instance.Clear();
            if (graph.GetInEdges("chest", "located_in").Count != 1)
                throw new Exception("M5 F3: clear must not wipe graph contents.");

            var pickBread = new InputSignal { Type = SignalType.ClickType, Key = "EntityClick", TargetId = "bread" };
            if (!PlayerCommandRouter.Instance.RouteClick(pickBread, out _))
                throw new Exception("M5 F3: pickup bread should route.");
            ActionScheduler.Instance.Tick(0.1f);
            if (graph.GetNode("bread").GetStringProp("state") != "held")
                throw new Exception("M5 F3: bread should be held.");

            var fullFail = new ActionRequest("drop", "player", "bread", "test", Time.time);
            fullFail.string_args["container_id"] = "chest";
            var fullProc = new DropProcess(fullFail, graph);
            fullProc.OnStart();
            if (!fullProc.IsComplete || fullProc.IsSuccess || fullProc.Trace.FailureReason != "container_full")
                throw new Exception($"M5 F3: expected container_full, got {fullProc.Trace.FailureReason}");

            // D: target_not_container
            var badDest = new ActionRequest("drop", "player", "bread", "test", Time.time);
            badDest.string_args["container_id"] = "rock";
            var badProc = new DropProcess(badDest, graph);
            badProc.OnStart();
            if (!badProc.IsComplete || badProc.IsSuccess || badProc.Trace.FailureReason != "target_not_container")
                throw new Exception($"M5 F3: expected target_not_container, got {badProc.Trace.FailureReason}");

            // E: container_empty reject at Router
            // empty chest first: take stick, drop stick to ground, then click empty chest
            ActionScheduler.Instance.Clear();
            PlayerOrderBoard.Instance.Clear();
            // take stick from chest (hands hold bread — capacity 1! backpack_full if try take)
            // Drop bread to ground first
            var dropBreadGround = new InputSignal
            {
                Type = SignalType.ClickType,
                Key = "GroundClick",
                Parameters = new Dictionary<string, string> { { "x", "0.5" }, { "y", "0" }, { "z", "0.5" } }
            };
            if (!PlayerCommandRouter.Instance.RouteClick(dropBreadGround, out _))
                throw new Exception("M5 F3: drop bread to ground should route (F1 regression).");
            ActionScheduler.Instance.Tick(0.1f);
            if (graph.GetNode("bread").GetStringProp("state") != "available")
                throw new Exception("M5 F3: F1 ground drop after hold must leave bread available.");

            if (!PlayerCommandRouter.Instance.RouteClick(clickChest, out _))
                throw new Exception("M5 F3: take stick from chest should route.");
            ActionScheduler.Instance.Tick(0.1f);
            if (graph.GetNode("stick").GetStringProp("state") != "held")
                throw new Exception("M5 F3: should hold stick after emptying path step.");

            // Drop stick to ground to free hands, chest empty now
            if (!PlayerCommandRouter.Instance.RouteClick(dropBreadGround, out _))
                throw new Exception("M5 F3: drop stick should route.");
            ActionScheduler.Instance.Tick(0.1f);

            string emptyReason;
            if (PlayerCommandRouter.Instance.RouteClick(clickChest, out emptyReason) || emptyReason != "container_empty")
                throw new Exception($"M5 F3: expected container_empty reject, got routed={emptyReason == null} reason={emptyReason}");

            // F: pickup chest itself → not_pickable
            var pickChest = new PickupProcess("player", "chest", "m5f3", graph);
            pickChest.OnStart();
            if (!pickChest.IsComplete || pickChest.IsSuccess || pickChest.Trace.FailureReason != "not_pickable")
                throw new Exception($"M5 F3: expected not_pickable on chest, got {pickChest.Trace.FailureReason}");

            ActionScheduler.Instance.Clear();
            PlayerOrderBoard.Instance.Clear();
            BrainGate.Clear();

            Debug.Log("[m5_f3.containers] SUCCESS");
            Debug.Log("✔ [Test] TestM5F3Containers Passed.");
        }

        /// <summary>
        /// M5 F1: 远距 GroundClick 放下须先 move_to 再 drop（禁物品瞬移）。
        /// </summary>
        private static void TestM5F1FarDropMovesBeforeDrop()
        {
            Debug.Log("[Test] Running TestM5F1FarDropMovesBeforeDrop...");

            var graph = new WorldGraph();
            ActionScheduler.Instance.Initialize(graph);
            ActionScheduler.Instance.Clear();
            PlayerOrderBoard.Instance.Initialize(graph);
            PlayerOrderBoard.Instance.Clear();
            PlayerCommandRouter.Instance.Initialize(graph);
            PlayerCommandRouter.Instance.PlayerId = "player";
            BrainGate.Clear();

            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "player", StringValue = "NPC" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "player", Key = "x", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "player", Key = "y", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "player", Key = "z", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "player", Key = "has_food_item", FloatValue = 1f });

            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "item_far_drop", StringValue = "Item" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = "item_far_drop", Key = "state", StringValue = "held" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = "item_far_drop", Key = "holder_id", StringValue = "player" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddEdge, NodeId = "item_far_drop", TargetId = "player", Relation = "held_by", Category = "possession" });

            var farDrop = new InputSignal
            {
                Type = SignalType.ClickType,
                Key = "GroundClick",
                Parameters = new Dictionary<string, string>
                {
                    { "x", "4" },
                    { "y", "0" },
                    { "z", "0" }
                }
            };

            if (!PlayerCommandRouter.Instance.RouteClick(farDrop, out var reason) || reason != null)
                throw new Exception($"Far drop: GroundClick while holding should route, reason={reason}.");

            if (ActionScheduler.Instance.PendingQueue.Count != 1 ||
                ActionScheduler.Instance.PendingQueue[0].action_id != "move_to")
                throw new Exception("Far drop: first scheduled request must be move_to, not drop.");

            ActionScheduler.Instance.Tick(0.1f);
            if (!ActionScheduler.Instance.ActiveProcesses.TryGetValue("player", out var activeMove) ||
                activeMove.ActionId != "move_to")
                throw new Exception("Far drop: move_to should be active before drop can execute.");

            var itemDuringMove = graph.GetNode("item_far_drop");
            if (itemDuringMove.GetStringProp("state") != "held" ||
                itemDuringMove.GetStringProp("holder_id") != "player" ||
                graph.GetInEdges("player", "held_by").Count != 1)
                throw new Exception("Far drop: item must remain held while actor is still moving.");

            for (int i = 0; i < 30; i++)
            {
                ActionScheduler.Instance.Tick(0.1f);
            }

            var dropped = graph.GetNode("item_far_drop");
            if (dropped.GetStringProp("state") != "available")
                throw new Exception("Far drop: item should become available after arrival and drop.");
            if (!string.IsNullOrEmpty(dropped.GetStringProp("holder_id", "")))
                throw new Exception("Far drop: holder_id should be cleared after drop.");
            if (graph.GetInEdges("player", "held_by").Count != 0)
                throw new Exception("Far drop: held_by edge should be removed after drop.");
            if (Mathf.Abs(dropped.GetNumericProp("x") - 4f) > 0.01f ||
                Mathf.Abs(dropped.GetNumericProp("z") - 0f) > 0.01f)
                throw new Exception("Far drop: item numeric position should match the far target.");
            if (Vector3.Distance(dropped.Position, new Vector3(4f, 0f, 0f)) > 0.01f)
                throw new Exception("Far drop: GraphNode.Position should match the far target.");

            ActionScheduler.Instance.Clear();
            PlayerOrderBoard.Instance.Clear();
            BrainGate.Clear();

            Debug.Log("✔ [Test] TestM5F1FarDropMovesBeforeDrop Passed.");
        }

        private static void TestWorldGraphPositionNumericMirror()
        {
            Debug.Log("[Test] Running TestWorldGraphPositionNumericMirror...");
            var graph = new WorldGraph();
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "mirror_item", StringValue = "Item" });

            graph.ApplyChange(new WorldChange
            {
                Type = ChangeType.ModifyNumericProp,
                NodeId = "mirror_item",
                Key = "x",
                FloatValue = 7f
            });
            graph.ApplyChange(new WorldChange
            {
                Type = ChangeType.ModifyNumericProp,
                NodeId = "mirror_item",
                Key = "z",
                FloatValue = 9f
            });

            var node = graph.GetNode("mirror_item");
            if (Mathf.Abs(node.Position.x - 7f) > 0.01f || Mathf.Abs(node.Position.z - 9f) > 0.01f)
                throw new Exception("Mirror: numeric x/z must update GraphNode.Position.");

            graph.ApplyChange(new WorldChange
            {
                Type = ChangeType.ModifyPosition,
                NodeId = "mirror_item",
                PositionValue = new Vector3(1f, 2f, 3f)
            });
            if (Mathf.Abs(node.GetNumericProp("x") - 1f) > 0.01f ||
                Mathf.Abs(node.GetNumericProp("y") - 2f) > 0.01f ||
                Mathf.Abs(node.GetNumericProp("z") - 3f) > 0.01f)
                throw new Exception("Mirror: ModifyPosition must update numeric x/y/z.");

            Debug.Log("✔ [Test] TestWorldGraphPositionNumericMirror Passed.");
        }

        private static void TestTransactionBufferDoesNotTraceNoOpWorldChange()
        {
            Debug.Log("[Test] Running TestTransactionBufferDoesNotTraceNoOpWorldChange...");

            var graph = new WorldGraph();
            PlanningManager.Instance.Clear();
            PlanningManager.Instance.RegisterNPC("npc_trace", "default");
            ActionScheduler.Instance.Clear();
            ActionScheduler.Instance.Initialize(graph);
            BrainGate.Clear();

            var req = new ActionRequest("dummy", "npc_trace", "target_dummy", "test", Time.time);
            req.string_args["neverComplete"] = "true";
            ActionScheduler.Instance.EnqueueRequest(req);
            ActionScheduler.Instance.Tick(0.1f);

            if (!ActionScheduler.Instance.ActiveProcesses.TryGetValue("npc_trace", out var process))
                throw new Exception("Trace test process should remain active.");

            var buffer = new TransactionBuffer("npc_trace", graph);
            buffer.AddProcessChange(new WorldChange
            {
                Type = ChangeType.ModifyNumericProp,
                NodeId = "missing_trace_node",
                Key = "hp",
                FloatValue = 1f
            });

            if (process.Trace.WorldChangesCount != 0)
                throw new Exception("No-op graph writes must not increment ExecutionTrace.WorldChangesCount.");

            buffer.AddProcessChange(new WorldChange
            {
                Type = ChangeType.AddNode,
                NodeId = "trace_valid_node",
                StringValue = "Object"
            });

            if (process.Trace.WorldChangesCount != 1)
                throw new Exception("Applied graph writes must increment ExecutionTrace.WorldChangesCount exactly once.");

            ActionScheduler.Instance.Clear();
            BrainGate.Clear();

            Debug.Log("[Test] TestTransactionBufferDoesNotTraceNoOpWorldChange Passed.");
        }

        private class MockShichenRule : IRule
        {
            public string Id => "MockShichenRule";
            public string TriggerEventType => "time_tick_shichen";
            public int Priority => 0;
            public int ExecuteCount { get; private set; }

            public bool Evaluate(IReadOnlyWorldGraph graph, GameEvent evt)
            {
                return evt.EventType == "time_tick_shichen";
            }

            public RuleFlowControl Execute(WorldGraph graph, GameEvent evt)
            {
                ExecuteCount++;
                return RuleFlowControl.Continue;
            }
        }

        private static void TestPhaseRuleBridgeClockAlignment()
        {
            Debug.Log("[Test] Running TestPhaseRuleBridgeClockAlignment...");

            WorldGraph graph = new WorldGraph();
            WorldPhysicsState physicsState = WorldPhysicsState.Instance; // WorldPhysicsState has private constructor, use singleton Instance

            // Create a mock rule that listens to "time_tick_shichen"
            var mockRule = new MockShichenRule();
            var bridge = new PhaseRuleBridge(mockRule, RulePhase.NPCObjectiveState);

            // 1. Initial tick: should trigger to initialize
            graph.SetCurrentTime(new GameTime(1, 0, 0));
            bridge.Tick(graph, physicsState, 5.0f);
            if (mockRule.ExecuteCount != 1)
                throw new Exception("Clock alignment: first tick must execute the rule to initialize.");

            // 2. Second tick without time change: should NOT trigger
            bridge.Tick(graph, physicsState, 5.0f);
            if (mockRule.ExecuteCount != 1)
                throw new Exception("Clock alignment: subsequent tick without time change must not execute.");

            // 3. Advance time by 1 Ke (still same Shichen): should NOT trigger
            graph.SetCurrentTime(new GameTime(1, 0, 1));
            bridge.Tick(graph, physicsState, 5.0f);
            if (mockRule.ExecuteCount != 1)
                throw new Exception("Clock alignment: advancing Ke within same Shichen must not execute.");

            // 4. Advance time to next Shichen: should trigger
            graph.SetCurrentTime(new GameTime(1, 1, 0));
            bridge.Tick(graph, physicsState, 5.0f);
            if (mockRule.ExecuteCount != 2)
                throw new Exception("Clock alignment: advancing to next Shichen must execute.");

            // 5. Subsequent tick in next Shichen: should NOT trigger
            bridge.Tick(graph, physicsState, 5.0f);
            if (mockRule.ExecuteCount != 2)
                throw new Exception("Clock alignment: subsequent tick in new Shichen must not execute.");

            Debug.Log("✔ [Test] TestPhaseRuleBridgeClockAlignment Passed.");
        }

        /// <summary>
        /// Hygiene B：玩家仍进 Feedback（可崩、可写箱）；话术走天道旁白通道；NPC 仍非天道通道。
        /// </summary>
        private static void TestPlayerFeedbackHygieneBHeavenlyDaoVoice()
        {
            Debug.Log("[Test] Running TestPlayerFeedbackHygieneBHeavenlyDaoVoice...");

            PlayerCommandRouter.Instance.PlayerId = "player";
            if (!FeedbackVoice.UseHeavenlyDaoNarration("player"))
            {
                throw new Exception("Hygiene B: controlled player must use 天道 narration channel.");
            }

            if (FeedbackVoice.UseHeavenlyDaoNarration("npc_awang"))
            {
                throw new Exception("Hygiene B: NPC must not use 天道 narration channel.");
            }

            var graph = new WorldGraph();
            WorldGraphLocator.Bind(graph);
            FeedbackManager.Instance.Clear();

            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "player", NodeType = "Character", Category = "character" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "player", Key = "corruption", FloatValue = 0f });

            // Plan B keeps the pipeline: auto-register player mind on feedback.
            FeedbackManager.Instance.ProcessActionFeedback(
                graph,
                "player",
                "act_player_pickup_1",
                "pickup",
                rawSuccess: true,
                targetId: "bread",
                locationId: "loc_yard",
                spentStamina: 0f,
                interrupted: false,
                extraEvents: null,
                currentTime: 1f);

            var mind = FeedbackManager.Instance.GetMind("player");
            if (mind == null)
            {
                throw new Exception("Hygiene B: player must remain registered in Feedback after action feedback.");
            }

            mind.WorldTrust = 0.05f;
            mind.IsEnemyToAll = false;

            var fact = new FeedbackFact
            {
                ActionType = "gather",
                Result = FeedbackResultState.Success
            };

            ConfidenceUpdater.UpdateConfidenceAndTrust(
                mind,
                fact,
                emotionalValence: 0f,
                emotionalIntensity: 0.1f,
                meaningWeight: 0.1f,
                distorted: false,
                distResult: null,
                currentTime: 2f,
                out var result);

            if (!mind.IsEnemyToAll || result == null || !result.TriggeredEnemyToAll)
            {
                throw new Exception("Hygiene B: player low WorldTrust must still trigger IsEnemyToAll state (rail switch kept).");
            }

            OutputDistributor.DistributeSignals(graph, result, mind);
            var node = graph.GetNode("player");
            if (node == null || node.GetNumericProp("is_enemy_to_all", 0f) < 0.5f)
            {
                throw new Exception("Hygiene B: player IsEnemyToAll must persist to graph.");
            }

            FeedbackPool.ReleaseFact(fact);
            FeedbackPool.ReleaseResult(result);
            FeedbackManager.Instance.Clear();
            WorldGraphLocator.Unbind(graph);

            Debug.Log("✔ [Test] TestPlayerFeedbackHygieneBHeavenlyDaoVoice Passed.");
        }
    }
}
