using System.Collections.Generic;
using UnityEngine;
using Guishan.Box;
using Guishan.Brain;
using Guishan.Brain.Config;
using Guishan.Brain.Translation;
using Guishan.Brain.SceneSeed;
using Guishan.Brain.Decision;
using Guishan.Brain.Feedback;
using Guishan.Brain.Planning;
using Guishan.View;
using Guishan.View.PrefabBinding;

namespace Guishan.Brain
{
    /// <summary>
    /// 大世界前后端交互沙盒演示用例（可视化 Sandbox）
    /// 动态构建：雪地 Plane、木屋 Cube、雾化天空、3D Billboard UI 及上帝键位
    /// </summary>
    public class GuishanSandboxDemo : MonoBehaviour
    {
        [Header("绑定的核心组件（为空时会自动从场景查找）")]
        public GameBootstrap Bootstrap;
        public WorldViewSync ViewSync;

        private WorldGraph graph;
        private bool isInitialized = false;

        private void Start()
        {
            // 延后一帧执行，确保 GameBootstrap 的 Awake 已经彻底初始化三层架构
            Invoke("InitSandbox", 0.1f);
        }

        private void InitSandbox()
        {
            if (Bootstrap == null) Bootstrap = FindObjectOfType<GameBootstrap>();
            if (ViewSync == null) ViewSync = FindObjectOfType<WorldViewSync>();

            if (Bootstrap == null || ViewSync == null)
            {
                Debug.LogError("[Sandbox] ❌ 未能找到 GameBootstrap 或 WorldViewSync！演示初始化中断。");
                return;
            }

            // 获取 Bootstrap 持有的 WorldGraph（L5：公开只读，替代反射）
            graph = Bootstrap.ActiveWorldGraph;

            if (graph == null)
            {
                Debug.LogError("[Sandbox] ❌ 无法从 GameBootstrap 获取 WorldGraph 实例！");
                return;
            }

            // 绑定窗层拉取源
            if (ViewSync.SnapshotProvider == null)
            {
                ViewSync.SnapshotProvider = graph;
                Debug.LogWarning("[Sandbox] SnapshotProvider was null, fallback bound to Sandbox graph in demo mode.");
            }

            // 1. 构建演示用的 3D 可视化地面与建筑
            BuildSandboxEnvironments();

            // 2. 写入沙盒世界的初始数据 (雪地、暖屋、阿旺、篝火、玩家)
            SetupSandboxState();

            // 3. 粘合上行输入派发管道
            BindUpwardInput();

            // 4. 配置主摄像机视角，方便直观俯瞰
            SetupCameraView();

            // 5. 开启时序流动
            TimeManager.Instance.IsPaused = false;
            TimeManager.Instance.SetGlobalScale(1.0f);

            // PLAY-BASELINE 截面断言（L5：公开 readiness API，禁止反射读 _graph）
            if (!GameBootstrap.TryAssertPlayBaselineReadiness(out string readinessFailure))
            {
                Debug.LogError($"[PLAY-BASELINE] ❌ Runtime validation failed! {readinessFailure}");
            }
            else
            {
                Debug.Log("[PLAY-BASELINE] ✅ Runtime validation passed! All core systems are properly initialized and wired.");
            }

            isInitialized = true;
            Debug.Log("[Sandbox] ☯️ 极寒生存暖屋取暖沙盒世界构建完成！");
        }

        private void Update()
        {
            if (!isInitialized) return;

            // 上帝快捷键操作
            HandleGodCommands();
        }

        /// <summary>
        /// 动态构造雪地 Plane 与木屋 Cube 材质，提供视觉上的体验感
        /// </summary>
        private void BuildSandboxEnvironments()
        {
            // 1. 生成室外大雪地 Plane
            var fieldGo = GameObject.CreatePrimitive(PrimitiveType.Plane);
            fieldGo.name = "SnowField_Plane";
            fieldGo.transform.position = new Vector3(0, 0, 0);
            fieldGo.transform.localScale = new Vector3(3, 1, 3);
            fieldGo.GetComponent<Renderer>().material = CreateColorMaterial(new Color(0.88f, 0.93f, 0.96f), "SnowField");
            TrySetGroundTag(fieldGo);

            // 2. 生成室内地块 Plane (避寒木屋地基)
            var hutFloorGo = GameObject.CreatePrimitive(PrimitiveType.Plane);
            hutFloorGo.name = "HutFloor_Plane";
            hutFloorGo.transform.position = new Vector3(15, 0.01f, 0);
            hutFloorGo.transform.localScale = new Vector3(1, 1, 1);
            hutFloorGo.GetComponent<Renderer>().material = CreateColorMaterial(new Color(0.7f, 0.5f, 0.3f), "HutWood");
            TrySetGroundTag(hutFloorGo);

            // 3. 用 Cube 拼装简易小屋墙壁
            CreateWall("Wall_Back", new Vector3(15, 1.5f, 5f), new Vector3(10, 3, 0.3f));
            CreateWall("Wall_Left", new Vector3(10, 1.5f, 0), new Vector3(0.3f, 3, 10));
            CreateWall("Wall_Right", new Vector3(20, 1.5f, 0), new Vector3(0.3f, 3, 10));

            // 4. 开启雪雾效果，营造暴风雪气场
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.8f, 0.85f, 0.9f);
            RenderSettings.fogDensity = 0.015f;
        }

        private static void TrySetGroundTag(GameObject go)
        {
            try
            {
                go.tag = "Ground";
            }
            catch (UnityException)
            {
                Debug.LogError("[PLAY-BASELINE] Tag 'Ground' is not defined. Add it via Edit → Project Settings → Tags and Layers → Tags → +, then replay.");
            }
        }

        private void CreateWall(string wallName, Vector3 pos, Vector3 scale)
        {
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = wallName;
            wall.transform.position = pos;
            wall.transform.localScale = scale;
            wall.GetComponent<Renderer>().material = CreateColorMaterial(new Color(0.4f, 0.3f, 0.2f), "WallDark");
        }

        /// <summary>
        /// 写入初始图数据库物理状态，阿旺在室外，篝火在木屋
        /// </summary>
        private void SetupSandboxState()
        {
            // 1. 清理预制体绑定并注册演示所需的预制体
            PrefabRegistry.Clear();
            PrefabRegistry.Register("prefab_field", "Assets/Prefabs/Field.prefab");
            PrefabRegistry.Register("prefab_hut", "Assets/Prefabs/Hut.prefab");
            PrefabRegistry.Register("prefab_fireplace", "Assets/Prefabs/Fireplace.prefab");
            PrefabRegistry.Register("prefab_awang", "Assets/Prefabs/Awang.prefab");
            PrefabRegistry.Register("prefab_player", "Assets/Prefabs/Player.prefab");
            PrefabRegistry.Register("prefab_bread", "Assets/Prefabs/Bread.prefab");

            // 2. 执行 SceneSeed 安全加载 (使用同源的 PlayBaseline seed source)
            string baselineJson = PlayBaselineSeedSource.GetBaselineJson();
            if (SceneSeedLoader.FullReplaceLoad(graph, baselineJson, out var loadResult))
            {
                Debug.Log("[Sandbox] 🚀 正式 SceneSeed 小屋场景装填成功！");
            }
            else
            {
                Debug.LogError("[Sandbox] ❌ SceneSeed 装填失败！错误与警告报告详情如下：");
                if (loadResult.Report != null && loadResult.Report.issues != null)
                {
                    foreach (var issue in loadResult.Report.issues)
                    {
                        string issueMsg = $"[{issue.code}] {(issue.is_error ? "Error" : "Warning")}: {issue.message}";
                        if (issue.is_error)
                        {
                            Debug.LogError(issueMsg);
                        }
                        else
                        {
                            Debug.LogWarning(issueMsg);
                        }
                    }
                }
            }

            // SceneSeed 装填后重绑执行层单例（GSHC 探针或启动序可能曾指向试卷图）
            Execution.BrainGate.Clear();
            Execution.ActionScheduler.Instance.Initialize(graph);
            Execution.ActionScheduler.Instance.Clear();
            PlayerOrderBoard.Instance.Initialize(graph);
            PlayerOrderBoard.Instance.Clear();
            PlayerCommandRouter.Instance.Initialize(graph);
            PlayerCommandRouter.Instance.PlayerId = "player";

            RegisterShowcaseNpcs();
        }

        private void RegisterShowcaseNpcs()
        {
            const string awangId = "npc_awang";
            if (graph.GetNode(awangId) == null)
            {
                Debug.LogWarning("[Sandbox] npc_awang missing after seed load; skip Showcase NPC register.");
                return;
            }

            PlanningManager.Instance.InitializeConfigsFallback();
            DecisionManager.Instance.RegisterNPC(awangId);
            PlanningManager.Instance.RegisterNPC(awangId, "villager");
            FeedbackManager.Instance.RegisterNPC(awangId);

            DecisionManager.Instance.UpdateDecision(graph, 5f, 5f);
            PlanningManager.Instance.UpdatePlanning(graph, Time.time);

            Debug.Log("[Sandbox] Showcase: npc_awang registered (Decision/Planning/Feedback + CR-040 dispatch bridge).");
        }

        private void BindUpwardInput()
        {
            if (WorldViewSync.OnInputSignalCaptured == null)
            {
                Debug.LogError("[Sandbox] WorldViewSync.OnInputSignalCaptured is null! Bootstrap wiring might have failed.");
            }
            else
            {
                Debug.Log("[Sandbox] WorldViewSync.OnInputSignalCaptured is already wired by GameBootstrap. Skipping demo overwrite.");
            }
        }

        private void SetupCameraView()
        {
            var cam = Camera.main;
            if (cam != null)
            {
                cam.transform.position = new Vector3(7.5f, 15f, -18f);
                cam.transform.rotation = Quaternion.Euler(40f, 0f, 0f);
            }
        }

        private void HandleGodCommands()
        {
            // P 键：暂停/恢复
            if (Input.GetKeyDown(KeyCode.P))
            {
                TimeManager.Instance.IsPaused = !TimeManager.Instance.IsPaused;
                Debug.Log($"[Sandbox God] 游戏物理时间已切换为: {(TimeManager.Instance.IsPaused ? "暂停" : "运行")}");
            }

            // T 键：时间流速切换 (1.0x vs 10.0x 快进)
            if (Input.GetKeyDown(KeyCode.T))
            {
                float currentScale = TimeManager.Instance.GetEffectiveScale();
                float newScale = currentScale > 1f ? 1.0f : 10.0f;
                TimeManager.Instance.SetGlobalScale(newScale);
                Debug.Log($"[Sandbox God] 游戏物理时间流速已切换为: {newScale}x");
            }

            // K 键：在室外降下雷雨/高热（模拟实时雷击与天罚）
            if (Input.GetKeyDown(KeyCode.K))
            {
                Debug.Log("[Sandbox God] ⚡ 上帝意志：向室外降下天罚雷击！[PLAY-BASELINE] God command K pressed (Temperature write skipped).");
            }
        }

        private Material CreateColorMaterial(Color color, string name)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Diffuse");
            var mat = new Material(shader) { name = name };
            mat.color = color;
            return mat;
        }
    }
}
