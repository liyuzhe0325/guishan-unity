using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Guishan.Box;
using Guishan.Brain.Config;
using Guishan.Brain.HybridEngine;
using Guishan.Brain.HybridEngine.Lifecycle;
using Guishan.View.PrefabBinding;

namespace Guishan.Brain
{
    // =============================================================================
    // 模块定位：脑 / 组合根（窗-脑-箱唯一启动顺序所有者）
    // 职责：Awake 按固定序初始化箱→配置→脑→转译→因果→传染→Hybrid→窗；Update 只 Tick ActionScheduler。
    // 关联：GuishanAutoSetup（搭台）→ GameBootstrap → WorldViewSync / PhaseRuleEngine / PlayerCommandRouter。
    // 扩展：加管理器只往本类追加 Initialize* + 心跳注册；勿在其它 MonoBehaviour 里抢启动序。
    // 红线：点击写箱正门 = WorldViewSync.OnInputSignalCaptured 由本类 = 挂到 PlayerCommandRouter.RouteClick；禁止第三方再盖掉。
    // 文档：docs/how-to/plans/architecture-literacy-plan.md · docs/reference/Runtime_Wiring_Map.md
    // =============================================================================

    public class GameBootstrap : MonoBehaviour
    {
        [Header("箱 (Box) - 世界状态载体")]
        [SerializeField] private WorldGraph worldGraph;

        [Header("脑 (Brain) - 规则与心智")]
        [SerializeField] private RuleEngine legacyRuleEngine;       // 旧版，保留兼容
        [SerializeField] private PhaseRuleEngine phaseRuleEngine;   // 新版分相引擎

        [Header("窗 (Window) - 表现层")]
        // TODO: 绑定 UI Manager、VFX Manager、Sound Manager 等表现层引用

        // ---------------------------------------------------------------
        // ▶ 世界物理常数 JSON 路径（可在 Inspector 配置）
        // ---------------------------------------------------------------
        [Header("配置文件路径（相对于 StreamingAssets）")]
        [SerializeField] private string worldConfigPath = "Config/world_physics_config.json";
        [SerializeField] private string npcTemplatesFolderPath = "Config/NPCTemplates/";

        [Header("策划配置安全注册表（M2 Assets）")]
        [SerializeField] private Guishan.Brain.SceneSeed.DesignConfigAsset designConfigAsset;

        // ---------------------------------------------------------------
        // ▶ 启动入口
        // ---------------------------------------------------------------
        private void Awake()
        {
            InitializeBox();
            InitializeConfig();
            InitializeBrain();
            InitializeTranslation();
            InitializeCausality();
            InitializeEpidemiology();
            InitializeHybridEngine();
            InitializeWindow();
            RegisterHeartbeats();

            Debug.Log("[GameBootstrap] ✅ 清河村大世界三层架构启动完毕！窗-脑-箱全部就绪。");
        }

        private void Update()
        {
            Guishan.Execution.ActionScheduler.Instance.Tick(Time.deltaTime);
        }

        /// <summary>只读：Bootstrap 持有的箱图（demo/断言用，非第二写箱入口）。</summary>
        public WorldGraph ActiveWorldGraph => worldGraph;

        /// <summary>
        /// PLAY-BASELINE 截面：组合根、执行通道、formal 点击铃均已接线。
        /// </summary>
        public static bool TryAssertPlayBaselineReadiness(out string failureReason)
        {
            var bootstrap = FindObjectOfType<GameBootstrap>();
            if (bootstrap == null || bootstrap.worldGraph == null)
            {
                failureReason = "bootstrap_or_world_graph_null";
                return false;
            }

            if (!Guishan.Execution.ActionScheduler.Instance.IsChannelReady)
            {
                failureReason = "scheduler_not_initialized";
                return false;
            }

            if (!Guishan.Brain.Translation.PlayerCommandRouter.Instance.IsChannelReady)
            {
                failureReason = "router_not_initialized";
                return false;
            }

            if (Guishan.View.WorldViewSync.OnInputSignalCaptured == null)
            {
                failureReason = "formal_input_handler_null";
                return false;
            }

            failureReason = null;
            return true;
        }

        private void InitializeHybridEngine()
        {
            Debug.Log("[GameBootstrap] 初始化万物统一物理交互引擎 (Hybrid ACE Engine)...");
            ItemTemplateRegistry.Initialize();
            ACEngine.Initialize();
            GOAPActionReflector.Initialize();
            Guishan.Brain.HybridEngine.Spatial.SpatialHashGrid.Instance.Initialize();
        }

        private void RegisterHeartbeats()
        {
            Debug.Log("[GameBootstrap] 注册脑层管理器到 HeartbeatCenter 时序心跳中...");

            var ticker = TimeManager.Instance;
            ticker.RegisterHeartbeat(Decision.DecisionManager.Instance);
            ticker.RegisterHeartbeat(Planning.PlanningManager.Instance);
            ticker.RegisterHeartbeat(Feedback.FeedbackManager.Instance);

            // C4：Spawner/Reclaimer 默认 LegacyManualOnly，不进产品心跳（见 HybridLifecyclePolicy）。
            HybridLifecyclePolicy.ApplyLifecycleHeartbeats(ticker);

            Debug.Log("[GameBootstrap] ✅ 脑层心跳注册完毕（Hybrid lifecycle 按 Policy）！");
        }

        // ---------------------------------------------------------------
        // ▶ Step 1: 箱层初始化
        // ---------------------------------------------------------------
        private void InitializeBox()
        {
            Debug.Log("[GameBootstrap] Step 1/9: 初始化箱层 (Box)...");

            // WorldGraph 应已在场景中存在，在此处做空值保护与兜底
            if (worldGraph == null)
            {
                worldGraph = new WorldGraph();
                Debug.LogWarning("[GameBootstrap] ⚠️ WorldGraph 未绑定！已自动生成 new WorldGraph() 兜底，正式场景请在 Inspector 中指定。");
            }

            // 清空物理状态块（确保无跨场景残留数据）
            WorldPhysicsState.Instance.Clear();

            // 清空响应式事件总线
            WorldGraphEventBus.Clear();

            // CR-045：权威图定位 — 心智/系统取图走 Locator，不经 RuleEngine 壳
            WorldGraphLocator.Bind(worldGraph);

            Debug.Log("[GameBootstrap] ✅ 箱层 (Box) 初始化完毕。");
        }

        // ---------------------------------------------------------------
        // ▶ Step 2: 配置注册中心初始化
        // ---------------------------------------------------------------
        private void InitializeConfig()
        {
            Debug.Log("[GameBootstrap] Step 2/9: 加载世界配置与 NPC 模板...");

            // Load design config registry from ScriptableObject asset
            if (designConfigAsset != null)
            {
                var registry = designConfigAsset.CreateRegistry();
                ConfigRegistry.LoadDesignConfig(registry);
                Debug.Log("[GameBootstrap] [M2] DesignConfigAsset → ConfigRegistry 已加载。");
            }
            else
            {
                ConfigRegistry.LoadDesignConfig(
                    Guishan.Brain.SceneSeed.PlayBaselineDesignConfig.Create(null));
                Debug.LogWarning(
                    "[GameBootstrap] [M2] 未指定 DesignConfigAsset，已 Load "
                    + Guishan.Brain.SceneSeed.PlayBaselineDesignConfig.PackId
                    + " 命名包（海关正门可用）。");
            }

            // CR-004：优先从 Inspector 序列化路径加载，失败再兜底
            if (!TryLoadWorldConfigFromPath())
            {
                ConfigRegistry.LoadWorldConfig(new WorldPhysicsConfig());
            }

            if (!TryLoadNPCTemplatesFromFolder())
            {
                RegisterDefaultNPCTemplates();
            }

            // CR-009：非 Sandbox 场景也需要 PlayBaseline 名册（Sandbox 仍会 Clear+重登）
            RegisterPlayBaselinePrefabsIfNeeded();

            Debug.Log("[GameBootstrap] ✅ 配置注册中心初始化完毕。");
        }

        private bool TryLoadWorldConfigFromPath()
        {
            if (string.IsNullOrEmpty(worldConfigPath)) return false;

            string fullPath = Path.Combine(Application.streamingAssetsPath, worldConfigPath);
            if (!File.Exists(fullPath)) return false;

            try
            {
                string json = File.ReadAllText(fullPath);
                var config = JsonUtility.FromJson<WorldPhysicsConfig>(json);
                if (config == null) return false;

                ConfigRegistry.LoadWorldConfig(config);
                Debug.Log($"[GameBootstrap] 已从 {worldConfigPath} 加载 WorldPhysicsConfig。");
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[GameBootstrap] 读取 {worldConfigPath} 失败: {ex.Message}，将使用默认 WorldPhysicsConfig。");
                return false;
            }
        }

        private bool TryLoadNPCTemplatesFromFolder()
        {
            if (string.IsNullOrEmpty(npcTemplatesFolderPath)) return false;

            string folderPath = Path.Combine(Application.streamingAssetsPath, npcTemplatesFolderPath);
            if (!Directory.Exists(folderPath)) return false;

            bool anyLoaded = false;
            foreach (string file in Directory.GetFiles(folderPath, "*.json"))
            {
                try
                {
                    string json = File.ReadAllText(file);
                    var template = JsonUtility.FromJson<NPCTemplate>(json);
                    if (template == null || string.IsNullOrEmpty(template.npc_type)) continue;

                    ConfigRegistry.RegisterNPCTemplate(template);
                    anyLoaded = true;
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[GameBootstrap] 读取 NPC 模板 {file} 失败: {ex.Message}");
                }
            }

            if (anyLoaded)
            {
                Debug.Log($"[GameBootstrap] 已从 {npcTemplatesFolderPath} 加载 NPC 模板。");
            }

            return anyLoaded;
        }

        private static void RegisterPlayBaselinePrefabsIfNeeded()
        {
            RegisterPrefabIfAbsent("prefab_field", "Assets/Prefabs/Field.prefab");
            RegisterPrefabIfAbsent("prefab_hut", "Assets/Prefabs/Hut.prefab");
            RegisterPrefabIfAbsent("prefab_fireplace", "Assets/Prefabs/Fireplace.prefab");
            RegisterPrefabIfAbsent("prefab_awang", "Assets/Prefabs/Awang.prefab");
            RegisterPrefabIfAbsent("prefab_player", "Assets/Prefabs/Player.prefab");
            RegisterPrefabIfAbsent("prefab_bread", "Assets/Prefabs/Bread.prefab");
        }

        private static void RegisterPrefabIfAbsent(string prefabId, string unityPrefabPath)
        {
            if (!PrefabRegistry.Contains(prefabId))
            {
                PrefabRegistry.Register(prefabId, unityPrefabPath);
            }
        }

        // ---------------------------------------------------------------
        // ▶ Step 3: 脑层初始化
        // ---------------------------------------------------------------
        private void InitializeBrain()
        {
            Debug.Log("[GameBootstrap] Step 3/9: 初始化脑层 (Brain)...");

            if (phaseRuleEngine != null && worldGraph != null)
            {
                phaseRuleEngine.Initialize(worldGraph, WorldPhysicsState.Instance, ConfigRegistry.World);

                // 🌟 注册客观物理规则（五相拓扑顺序）
                phaseRuleEngine.RegisterPhaseRule(new PhaseRuleBridge(new Rule_WeatherCycle(), RulePhase.InputAndWeather));
                phaseRuleEngine.RegisterPhaseRule(new PhaseRuleBridge(new Rule_EnvironmentPhysics(), RulePhase.EnvironmentSpread));
                phaseRuleEngine.RegisterPhaseRule(new PhaseRuleBridge(new Rule_NPCMetabolism(), RulePhase.NPCObjectiveState));
                phaseRuleEngine.RegisterPhaseRule(new PhaseRuleBridge(new Rule_WeatherStatusImpact(), RulePhase.NPCObjectiveState));
                phaseRuleEngine.RegisterPhaseRule(new PhaseRuleBridge(new Rule_CorpseDecay(), RulePhase.NPCObjectiveState));
                phaseRuleEngine.RegisterPhaseRule(new PhaseRuleBridge(new Rule_MiningAndSmelting(), RulePhase.ActionExecution));
            }

            // Legacy RuleEngine：仅绑图定位壳（SE-2a）。② tick 正身 = PhaseRuleEngine 上方注册表。
            // 禁止在此 RegisterRule；默认 registeredRules 必须为 0（试卷除外）。
            // LOCK: EL-010 · 账本 docs/how-to/workflow/engineering-locks-ledger.md#el-010
            if (legacyRuleEngine != null && worldGraph != null)
            {
                legacyRuleEngine.Initialize(worldGraph);
                if (legacyRuleEngine.RegisteredRuleCount != 0)
                {
                    Debug.LogError(
                        $"[GameBootstrap] SE-2a: legacy RuleEngine registeredRules={legacyRuleEngine.RegisteredRuleCount} " +
                        "(expected 0). ② physics must not run on EventHub legacy path.");
                }
            }

            Debug.Log("[GameBootstrap] ✅ 脑层 (Brain) 初始化完毕。");
        }

        // ---------------------------------------------------------------
        // ▶ Step 4: 窗层初始化
        // ---------------------------------------------------------------
        private void InitializeWindow()
        {
            Debug.Log("[GameBootstrap] Step 4/9: 初始化窗层 (Window) 表现与同步通道...");

            // 自动寻找场景中的 WorldViewSync 单例并挂接
            var viewSync = FindObjectOfType<Guishan.View.WorldViewSync>();
            if (viewSync != null)
            {
                viewSync.SnapshotProvider = worldGraph;
                Debug.Log("[GameBootstrap] ✅ 成功将 WorldGraph 绑定到 WorldViewSync 脏快照拉取源。");

                // 粘合上行输入信号转译并派发
                if (Guishan.View.WorldViewSync.OnInputSignalCaptured != null)
                {
                    Debug.LogWarning("[GameBootstrap] WorldViewSync.OnInputSignalCaptured was already bound! Overwriting.");
                }
                Guishan.View.WorldViewSync.OnInputSignalCaptured = (sig) =>
                {
                    // M6 S1: UseHeld is already a formal player command; route it before legacy semantic mappings.
                    if (sig != null && string.Equals(sig.Key, "UseHeld", StringComparison.Ordinal))
                    {
                        string useHeldRejectReason;
                        bool useHeldRouted = Guishan.Brain.Translation.PlayerCommandRouter.Instance.RouteClick(sig, out useHeldRejectReason);
                        Debug.Log($"[Bootstrap Sync] Routed UseHeld command: routed={useHeldRouted}, reject={useHeldRejectReason ?? "none"}");
                        return;
                    }

                    var translator = Guishan.Brain.Translation.SemanticTranslationManager.Instance;
                    if (translator != null)
                    {
                        var ev = translator.Upward.Translate(sig);
                        if (ev != null)
                        {
                            Guishan.Brain.Translation.EventDispatcher.Instance.Dispatch(ev);
                            Debug.Log($"[Bootstrap Sync] 玩家上行输入转换派发事件: {ev.Type}");
                        }
                    }

                    // M4 Phase A command routing
                    string rejectReason;
                    Guishan.Brain.Translation.PlayerCommandRouter.Instance.RouteClick(sig, out rejectReason);
                };
            }
            else
            {
                Debug.LogWarning("[GameBootstrap] ⚠️ 未在场景中发现 WorldViewSync 组件，跳过物理表现同步绑定。");
            }
        }

        private void InitializeTranslation()
        {
            Debug.Log("[GameBootstrap] 初始化物理动作与语义转译系统 (Translation)...");
            var manager = Guishan.Brain.Translation.SemanticTranslationManager.Instance;
            manager.LoadAllConfigurations();

            if (worldGraph != null)
            {
                BindRuntimeChannelsToWorldGraph(worldGraph);
            }
        }

        public bool RebindRuntimeChannels(string source)
        {
            if (worldGraph == null)
            {
                Debug.LogWarning($"[GameBootstrap] Cannot rebind runtime channels for {source}: WorldGraph is null.");
                return false;
            }

            Guishan.Execution.BrainGate.Clear();
            Guishan.Execution.ActionScheduler.Instance.CancelAllActiveProcesses(
                new Guishan.Execution.InterruptReason(
                    "runtime_channel_rebind",
                    string.IsNullOrEmpty(source) ? "GameBootstrap" : source,
                    Guishan.Execution.InterruptReason.L3));
            Guishan.Execution.ActionScheduler.Instance.Clear();
            Guishan.Brain.Translation.PlayerOrderBoard.Instance.Clear();
            BindRuntimeChannelsToWorldGraph(worldGraph);
            Debug.Log($"[GameBootstrap] Runtime channels rebound to Bootstrap WorldGraph by {source}.");
            return true;
        }

        private void BindRuntimeChannelsToWorldGraph(WorldGraph graph)
        {
            // GSHC 试卷可能临时 Bind/Unbind Locator；还原正门时必须连 Locator 一起绑回（SEC-08）
            WorldGraphLocator.Bind(graph);
            Guishan.Execution.ActionScheduler.Instance.Initialize(graph);
            Guishan.Brain.Translation.PlayerOrderBoard.Instance.Initialize(graph);
            Guishan.Brain.Translation.PlayerOrderBoard.Instance.SetControlledActor("player");
            Guishan.Brain.Translation.PlayerCommandRouter.Instance.Initialize(graph);
            Guishan.Brain.Translation.PlayerCommandRouter.Instance.PlayerId = "player";
        }

        private void InitializeCausality()
        {
            Debug.Log("[GameBootstrap] 初始化因果蝴蝶效应与剧情导演系统 (Causality)...");
            Guishan.Brain.Causality.CausalitySystemManager.Instance.Initialize();
        }

        private void InitializeEpidemiology()
        {
            Debug.Log("[GameBootstrap] 初始化认知传染与信息隔离系统 (Epidemiology)...");
            Guishan.Brain.Epidemiology.GossipPropagateService.Instance.Initialize();
        }

        // ---------------------------------------------------------------
        // ▶ 默认 NPC 模板兜底（保障测试通过，后续替换为 JSON 加载）
        // ---------------------------------------------------------------
        private void RegisterDefaultNPCTemplates()
        {
            ConfigRegistry.RegisterNPCTemplate(new NPCTemplate
            {
                npc_type = "miner",
                display_name = "矿工",
                base_movement_speed = 4.5f,
                has_demon_qualification = true,
                preferred_actions = new System.Collections.Generic.List<string> { "mine_iron" },
                avoided_actions = new System.Collections.Generic.List<string> { "trade_iron" },
                action_cost_modifiers = new System.Collections.Generic.Dictionary<string, float>
                {
                    { "mine_iron", 0.7f }
                }
            });

            ConfigRegistry.RegisterNPCTemplate(new NPCTemplate
            {
                npc_type = "villager",
                display_name = "普通村民",
                base_movement_speed = 3.8f,
                has_demon_qualification = false,
                preferred_actions = new System.Collections.Generic.List<string> { "trade_iron" },
                action_cost_modifiers = new System.Collections.Generic.Dictionary<string, float>
                {
                    { "mine_iron", 3.0f }
                }
            });

            ConfigRegistry.RegisterNPCTemplate(new NPCTemplate
            {
                npc_type = "default",
                display_name = "默认 NPC"
            });
        }
    }
}
