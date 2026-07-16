using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using Guishan.Box;
using Guishan.Brain.Translation;
using Guishan.View.PrefabBinding;

namespace Guishan.View
{
    // =============================================================================
    // 模块定位：窗 / 脏快照同步 + 输入捕获
    // 职责：LateUpdate 从 IWorldSnapshotProvider 拉脏实体建/更 View；把点击打成 InputSignal 上行。
    // 关联：GameBootstrap 绑定 SnapshotProvider + OnInputSignalCaptured → PlayerCommandRouter。
    // 扩展：Prefab/EntityView 绑定走 View 层；成品 UI 另开，勿把 DEBUG OnGUI 当产品界面。
    // 红线：只拉不写图；禁止在本类调用 ApplyChange / 改 GraphNode；点击铃最终订阅权归 Bootstrap。
    // 文档：ARCHITECTURE_MAP.md（窗层）· docs/how-to/plans/architecture-literacy-plan.md
    // =============================================================================
    public class WorldViewSync : MonoBehaviour
    {
        public static WorldViewSync Instance { get; private set; }

        [Header("数据提供源")]
        public IWorldSnapshotProvider SnapshotProvider;

        [Header("视口相机")]
        public Camera MainCamera;

        [Header("实体 View 预制件（可空，若空则动态生成空 GameObject 挂载 View 模拟）")]
        public GameObject EntityViewPrefab;

        // 委托：当捕获到玩家点击等输入信号时触发（解耦上行流）
        public static System.Action<InputSignal> OnInputSignalCaptured;

        private readonly Dictionary<string, EntityView> activeViews = new Dictionary<string, EntityView>();

        // M3 Phase B 修改：分类回收对象池，以 Prefab 路径或 "__placeholder__" 为 Key
        private readonly Dictionary<string, List<GameObject>> viewPools = new Dictionary<string, List<GameObject>>();
        private const string PlaceholderPoolKey = "__placeholder__";
        private const string DefaultEntityViewPrefabPoolKey = "__default_entity_view_prefab__";

        public int ResolvedPrefabActivationCount { get; private set; }
        public int DefaultPrefabFallbackActivationCount { get; private set; }
        public int PlaceholderSpawnCount { get; private set; }
        public bool HasPlaceholderFallbacks => PlaceholderSpawnCount > 0;

        private string selectedEntityId;
        private Texture2D selectionPanelTexture;
        private GUIStyle selectionPanelStyle;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
            }

            if (MainCamera == null)
            {
                MainCamera = Camera.main;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            if (selectionPanelTexture != null)
            {
                Destroy(selectionPanelTexture);
                selectionPanelTexture = null;
            }
        }

        private void Update()
        {
            HandlePlayerInput();
        }

        private void LateUpdate()
        {
            if (SnapshotProvider == null) return;

            // 1. 统一拉取本帧脏实体快照包
            SyncPackage pkg = SnapshotProvider.GetLatestPackage();
            if (pkg == null)
            {
                return; // 空包快速通道，直接跳过
            }

            // 2. 遍历同步实体
            int entityCount = pkg.Entities.Count;
            for (int i = 0; i < entityCount; i++)
            {
                var snap = pkg.Entities[i];

                // 情况 A: 销毁 / held / equipped / consumed → 有 View 则回收；无 View 也必须跳过 Spawn。
                // 陷阱：持有时 View 已回收，吃完后 state=consumed 且 HP=0；若只在「有 activeView」时 continue，
                // 会落入 HP>=0 分支把已吃面包重新实例化到地面。
                if (ShouldRecycleSnapshot(snap))
                {
                    if (activeViews.TryGetValue(snap.EntityId, out var existingView))
                    {
                        string poolKey = existingView.PrefabPoolKey;
                        existingView.Recycle();
                        activeViews.Remove(snap.EntityId);
                        RecycleGameObject(existingView.gameObject, poolKey);
                    }
                    continue;
                }

                // 情况 B: 节点有效，更新或实例化
                if (snap.HP >= 0f)
                {
                    if (!activeViews.TryGetValue(snap.EntityId, out var view))
                    {
                        var go = SpawnGameObject(snap);
                        view = go.GetComponent<EntityView>();
                        view.EntityId = snap.EntityId;
                        activeViews[snap.EntityId] = view;
                    }

                    // 原子写入与表现覆写
                    view.ApplySnapshot(snap);
                }
            }

            // 3. 消费完毕，释放 package 和里面的 snapshot 返回池中（零 GC 约束）
            SyncPackagePool.ReleasePackage(pkg);
        }

        internal static bool ShouldRecycleSnapshot(DirtyEntitySnapshot snap)
        {
            if (snap == null)
            {
                return false;
            }

            if (snap.HP < 0f || snap.State == "held" || snap.State == "equipped")
            {
                return true;
            }

            if (snap.State == "consumed" || snap.State == "depleted")
            {
                return true;
            }

            return snap.Tags != null && snap.Tags.Contains("consumed");
        }

        /// <summary>
        /// 捕获玩家交互输入并向上派发信号
        /// </summary>
        private void HandlePlayerInput()
        {
            // S1 Survival: Space maps to the same formal player command route as click-self use.
            if (Input.GetKeyDown(KeyCode.Space))
            {
                bool isShift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                var signal = new InputSignal
                {
                    Type = SignalType.KeyPress,
                    Key = "UseHeld",
                    Timestamp = Time.time,
                    SourceDevice = "keyboard",
                    Parameters = new Dictionary<string, string>
                    {
                        { "key", "space" }
                    }
                };
                if (isShift)
                {
                    signal.Parameters["queue"] = "1";
                }
                Debug.Log("[WorldViewSync] Captured Space -> UseHeld");
                OnInputSignalCaptured?.Invoke(signal);
            }

            if (MainCamera == null) return;

            // 监听鼠标左键点击
            if (Input.GetMouseButtonDown(0))
            {
                Ray ray = MainCamera.ScreenPointToRay(Input.mousePosition);
                if (Physics.Raycast(ray, out RaycastHit hit))
                {
                    var hitView = hit.collider.GetComponentInParent<EntityView>();
                    if (hitView != null)
                    {
                        // 1. 命中实体 View 并选中
                        selectedEntityId = hitView.EntityId;

                        bool isShift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                        var signal = new InputSignal
                        {
                            Type = SignalType.ClickType,
                            Key = "EntityClick",
                            Timestamp = Time.time,
                            SourceDevice = "mouse",
                            TargetId = hitView.EntityId,
                            Parameters = new Dictionary<string, string>
                            {
                                { "entity_id", hitView.EntityId }
                            }
                        };
                        if (isShift)
                        {
                            signal.Parameters["queue"] = "1";
                        }
                        OnInputSignalCaptured?.Invoke(signal);
                    }
                    else
                    {
                        // 没点到 EntityView，检查是否点到地面
                        selectedEntityId = null;

                        if (hit.collider.CompareTag("Ground"))
                        {
                            var pos = hit.point;
                            bool isShift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                            var signal = new InputSignal
                            {
                                Type = SignalType.ClickType,
                                Key = "GroundClick",
                                Position = pos,
                                Timestamp = Time.time,
                                SourceDevice = "mouse",
                                Parameters = new Dictionary<string, string>
                                {
                                    { "x", pos.x.ToString("F2", CultureInfo.InvariantCulture) },
                                    { "y", pos.y.ToString("F2", CultureInfo.InvariantCulture) },
                                    { "z", pos.z.ToString("F2", CultureInfo.InvariantCulture) }
                                }
                            };
                            if (isShift)
                            {
                                signal.Parameters["queue"] = "1";
                            }
                            OnInputSignalCaptured?.Invoke(signal);
                        }
                    }
                }
                else
                {
                    // 没射中任何物体
                    selectedEntityId = null;
                }
            }
        }

        private GameObject LoadPrefab(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
#if UNITY_EDITOR
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null)
            {
                return prefab;
            }
#endif
            var loaded = Resources.Load<GameObject>(path);
            if (loaded != null)
            {
                return loaded;
            }

            string resourcesPath = StripResourcesPrefix(path);
            if (!string.Equals(resourcesPath, path, StringComparison.Ordinal))
            {
                loaded = Resources.Load<GameObject>(resourcesPath);
                if (loaded != null)
                {
                    return loaded;
                }
            }

            return null;
        }

        private static string StripResourcesPrefix(string path)
        {
            const string marker = "/Resources/";
            int idx = path.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
            if (idx < 0) return path;

            string remainder = path.Substring(idx + marker.Length);
            if (remainder.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
            {
                remainder = remainder.Substring(0, remainder.Length - ".prefab".Length);
            }

            return remainder;
        }

        #region == 极简分类复用池逻辑（零 GC 托管压力） ==

        private GameObject SpawnGameObject(DirtyEntitySnapshot snap)
        {
            string resolvedPath = null;
            GameObject prefabAsset = null;

            // 1. 优先级 A: prefab_id 映射
            if (!string.IsNullOrEmpty(snap.PrefabId) && PrefabRegistry.TryResolve(snap.PrefabId, out resolvedPath))
            {
                prefabAsset = LoadPrefab(resolvedPath);
            }

            // 2. 优先级 B: prefab_path 直接加载（Loader 写入的 fallback）
            if (prefabAsset == null && !string.IsNullOrEmpty(snap.PrefabPath))
            {
                resolvedPath = snap.PrefabPath;
                prefabAsset = LoadPrefab(resolvedPath);
            }

            // 3. 优先级 C: NodeType + 首个可映射 tag 拼接映射
            if (prefabAsset == null && snap.Tags != null)
            {
                foreach (var tag in snap.Tags)
                {
                    if (PrefabRegistry.TryResolve($"{snap.NodeType}_{tag}", out resolvedPath))
                    {
                        prefabAsset = LoadPrefab(resolvedPath);
                        if (prefabAsset != null) break;
                    }
                }
            }

            // 4. 优先级 D: NodeType 映射
            if (prefabAsset == null && PrefabRegistry.TryResolve(snap.NodeType, out resolvedPath))
            {
                prefabAsset = LoadPrefab(resolvedPath);
            }

            // 确定对象池分类 Key
            string poolKey = prefabAsset != null
                ? resolvedPath
                : (EntityViewPrefab != null ? DefaultEntityViewPrefabPoolKey : PlaceholderPoolKey);

            RecordSpawnDiagnostic(poolKey);

            GameObject go = null;
            if (viewPools.TryGetValue(poolKey, out var poolList) && poolList.Count > 0)
            {
                int lastIdx = poolList.Count - 1;
                go = poolList[lastIdx];
                poolList.RemoveAt(lastIdx);
                go.SetActive(true);
            }
            else
            {
                if (prefabAsset != null)
                {
                    go = Instantiate(prefabAsset);
                }
                else if (EntityViewPrefab != null)
                {
                    // 使用全局默认 EntityViewPrefab
                    Debug.LogWarning($"[WorldViewSync] Cannot resolve or load prefab for Entity '{snap.EntityId}' (PrefabId: '{snap.PrefabId}', PrefabPath: '{snap.PrefabPath}', NodeType: '{snap.NodeType}', ResolvedPath: '{resolvedPath}'). Fallback to default EntityViewPrefab.");
                    go = Instantiate(EntityViewPrefab);
                }
                else
                {
                    // 5. 最终 fallback: 占位立方体 + Warning
                    Debug.LogWarning($"[WorldViewSync] Cannot resolve or load prefab for Entity '{snap.EntityId}' (PrefabId: '{snap.PrefabId}', PrefabPath: '{snap.PrefabPath}', NodeType: '{snap.NodeType}', ResolvedPath: '{resolvedPath}'). Fallback to placeholder cube.");
                    go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    go.name = $"Placeholder_{snap.EntityId}";
                }
            }

            var view = go.GetComponent<EntityView>();
            if (view == null)
            {
                view = go.AddComponent<EntityView>();
            }
            view.PrefabPoolKey = poolKey;

            return go;
        }

        public void ResetSpawnDiagnostics()
        {
            ResolvedPrefabActivationCount = 0;
            DefaultPrefabFallbackActivationCount = 0;
            PlaceholderSpawnCount = 0;
        }

        private void RecordSpawnDiagnostic(string poolKey)
        {
            if (poolKey == PlaceholderPoolKey)
            {
                PlaceholderSpawnCount++;
            }
            else if (poolKey == DefaultEntityViewPrefabPoolKey)
            {
                DefaultPrefabFallbackActivationCount++;
            }
            else
            {
                ResolvedPrefabActivationCount++;
            }
        }

        private void RecycleGameObject(GameObject go, string poolKey)
        {
            if (go == null) return;
            if (string.IsNullOrEmpty(poolKey)) poolKey = PlaceholderPoolKey;

            go.SetActive(false);
            if (!viewPools.TryGetValue(poolKey, out var poolList))
            {
                poolList = new List<GameObject>();
                viewPools[poolKey] = poolList;
            }

            if (!poolList.Contains(go))
            {
                poolList.Add(go);
            }
        }

        #endregion

        #region == OnGUI Debug Select Info Panel ==

        private void OnGUI()
        {
            if (string.IsNullOrEmpty(selectedEntityId)) return;

            if (!activeViews.TryGetValue(selectedEntityId, out var view) || view == null)
            {
                selectedEntityId = null;
                return;
            }

            var snap = view.CachedSnapshot;
            if (snap == null) return;

            float width = 320;
            float height = 180;
            float x = 20;
            float y = 20;

            // 绘制背景
            EnsureSelectionPanelStyles();
            GUI.Box(new Rect(x, y, width, height), "", selectionPanelStyle);

            float padding = 15;
            float currentY = y + padding;
            float itemHeight = 20;

            var titleStyle = new GUIStyle();
            titleStyle.normal.textColor = new Color(0.2f, 0.8f, 1f, 1f); // 科技蓝
            titleStyle.fontStyle = FontStyle.Bold;
            titleStyle.fontSize = 13;
            GUI.Label(new Rect(x + padding, currentY, width - padding * 2, 22), "[DEBUG]", titleStyle);
            currentY += 25;

            DrawInfoRow("Entity ID", snap.EntityId, x, ref currentY, width, padding, itemHeight);
            DrawInfoRow("Node Type", snap.NodeType, x, ref currentY, width, padding, itemHeight);
            DrawInfoRow("Name", string.IsNullOrEmpty(snap.Name) ? "(None)" : snap.Name, x, ref currentY, width, padding, itemHeight);

            string hpText = snap.HasHP ? $"{snap.HP:F1} / 100" : "N/A (Hidden)";
            DrawInfoRow("HP", hpText, x, ref currentY, width, padding, itemHeight);

            string staminaText = snap.HasStamina ? $"{snap.Stamina:F1} / 100" : "N/A (Hidden)";
            DrawInfoRow("Stamina", staminaText, x, ref currentY, width, padding, itemHeight);

            string stateText = string.IsNullOrEmpty(snap.State) ? "(None)" : snap.State;
            DrawInfoRow("Visual State", stateText, x, ref currentY, width, padding, itemHeight);

            string tagsText = (snap.Tags != null && snap.Tags.Count > 0) ? string.Join(", ", snap.Tags) : "(None)";
            DrawInfoRow("Tags", tagsText, x, ref currentY, width, padding, itemHeight);
        }

        private void DrawInfoRow(string label, string value, float x, ref float currentY, float width, float padding, float itemHeight)
        {
            var labelStyle = new GUIStyle();
            labelStyle.normal.textColor = new Color(0.7f, 0.7f, 0.7f, 1f);
            labelStyle.fontSize = 11;

            var valueStyle = new GUIStyle();
            valueStyle.normal.textColor = Color.white;
            valueStyle.fontSize = 11;
            valueStyle.fontStyle = FontStyle.Bold;

            GUI.Label(new Rect(x + padding, currentY, 100, itemHeight), label + ":", labelStyle);
            GUI.Label(new Rect(x + padding + 100, currentY, width - padding * 2 - 100, itemHeight), value, valueStyle);
            currentY += itemHeight;
        }

        private void EnsureSelectionPanelStyles()
        {
            if (selectionPanelStyle != null) return;

            selectionPanelTexture = new Texture2D(1, 1);
            selectionPanelTexture.SetPixel(0, 0, new Color(0.08f, 0.09f, 0.12f, 0.85f));
            selectionPanelTexture.Apply();

            selectionPanelStyle = new GUIStyle();
            selectionPanelStyle.normal.background = selectionPanelTexture;
        }

        #endregion
    }
}
