using UnityEngine;
using UnityEngine.UI;
using Guishan.Box;

namespace Guishan.View
{
    /// <summary>
    /// 窗层（视图层）实体投射表现组件，挂载在 Unity 具体 GameObject 上
    /// </summary>
    public class EntityView : MonoBehaviour
    {
        public string EntityId;
        public ulong LastSyncedVersion;

        [Header("插值参数")]
        public Vector3 TargetPosition;
        public float SmoothTime = 0.15f;
        public float TeleportThreshold = 10f;
        private Vector3 moveVelocity;

        [Header("视图渲染组件关联")]
        public GameObject FireVFX;         // 火焰粒子特效 GameObject 引用
        public Slider StaminaSlider;       // 头顶体力 UI 滑动条引用
        public Slider HPSlider;            // 头顶血量 UI 滑动条引用

        // M3 Phase B 新增：视图状态与快照缓存
        public string PrefabPoolKey;
        [System.NonSerialized] public DirtyEntitySnapshot CachedSnapshot = new DirtyEntitySnapshot();
        public TextMesh InfoTextMesh;

        private bool isVisualBurning;
        private bool isVisualBroken;
        private MaterialPropertyBlock propBlock;

        private void Awake()
        {
            propBlock = new MaterialPropertyBlock();

            // 如果 Slider 为空，则在运行时动态构建极简 3D Billboard UI Canvas，防止场景中没有预设 UI 导致白板
            if (HPSlider == null || StaminaSlider == null)
            {
                CreateDynamicBillboardUI();
            }

            if (InfoTextMesh == null)
            {
                var textGo = new GameObject("InfoTextMesh");
                textGo.transform.SetParent(this.transform);
                textGo.transform.localPosition = new Vector3(0, 2.6f, 0); // 在 Slider 稍微往上一点
                textGo.transform.localScale = new Vector3(0.12f, 0.12f, 0.12f);
                InfoTextMesh = textGo.AddComponent<TextMesh>();
                InfoTextMesh.fontSize = 30;
                InfoTextMesh.anchor = TextAnchor.MiddleCenter;
                InfoTextMesh.alignment = TextAlignment.Center;
                InfoTextMesh.color = Color.white;
            }
        }

        private static GameObject CreateUiObject(string name, Transform parent)
        {
            // UI 子节点必须带 RectTransform；普通 new GameObject 只有 Transform → Fill Area 会 MissingComponentException
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private void CreateDynamicBillboardUI()
        {
            var canvasGo = CreateUiObject("BillboardCanvas", this.transform);
            canvasGo.transform.localPosition = new Vector3(0, 2.2f, 0); // 头顶高处
            canvasGo.transform.localScale = new Vector3(0.015f, 0.015f, 0.015f);

            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;

            // 1. 创建 HP Slider (红色)
            var hpGo = CreateUiObject("HPSlider", canvasGo.transform);
            hpGo.transform.localPosition = new Vector3(0, 6, 0);
            HPSlider = hpGo.AddComponent<Slider>();

            var bgGo = CreateUiObject("Background", hpGo.transform);
            var bgImage = bgGo.AddComponent<Image>();
            bgImage.color = new Color(0.1f, 0.1f, 0.1f, 0.6f);
            var bgRect = bgGo.GetComponent<RectTransform>();
            bgRect.sizeDelta = new Vector2(80, 8);

            var fillAreaGo = CreateUiObject("Fill Area", hpGo.transform);
            var fillAreaRect = fillAreaGo.GetComponent<RectTransform>();
            fillAreaRect.sizeDelta = new Vector2(80, 8);

            var fillGo = CreateUiObject("Fill", fillAreaGo.transform);
            var fillImage = fillGo.AddComponent<Image>();
            fillImage.color = new Color(0.85f, 0.15f, 0.15f, 0.9f); // 鲜红色
            var fillRect = fillGo.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;

            HPSlider.fillRect = fillRect;
            HPSlider.targetGraphic = fillImage;
            HPSlider.value = 1f;

            // 2. 创建 Stamina Slider (绿色)
            var staminaGo = CreateUiObject("StaminaSlider", canvasGo.transform);
            staminaGo.transform.localPosition = new Vector3(0, -6, 0);
            StaminaSlider = staminaGo.AddComponent<Slider>();

            var bgGo2 = CreateUiObject("Background", staminaGo.transform);
            var bgImage2 = bgGo2.AddComponent<Image>();
            bgImage2.color = new Color(0.1f, 0.1f, 0.1f, 0.6f);
            var bgRect2 = bgGo2.GetComponent<RectTransform>();
            bgRect2.sizeDelta = new Vector2(80, 8);

            var fillAreaGo2 = CreateUiObject("Fill Area", staminaGo.transform);
            var fillAreaRect2 = fillAreaGo2.GetComponent<RectTransform>();
            fillAreaRect2.sizeDelta = new Vector2(80, 8);

            var fillGo2 = CreateUiObject("Fill", fillAreaGo2.transform);
            var fillImage2 = fillGo2.AddComponent<Image>();
            fillImage2.color = new Color(0.15f, 0.85f, 0.15f, 0.9f); // 鲜绿色
            var fillRect2 = fillGo2.GetComponent<RectTransform>();
            fillRect2.anchorMin = Vector2.zero;
            fillRect2.anchorMax = Vector2.one;
            fillRect2.offsetMin = Vector2.zero;
            fillRect2.offsetMax = Vector2.zero;

            StaminaSlider.fillRect = fillRect2;
            StaminaSlider.targetGraphic = fillImage2;
            StaminaSlider.value = 1f;
        }

        private void Start()
        {
            if (LastSyncedVersion == 0)
            {
                TargetPosition = transform.position;
            }
        }

        private void Update()
        {
            float dist = Vector3.Distance(transform.position, TargetPosition);
            if (dist > TeleportThreshold)
            {
                transform.position = TargetPosition;
                moveVelocity = Vector3.zero;
            }
            else
            {
                // 使用 SmoothDamp 对坐标进行视觉平滑过渡
                transform.position = Vector3.SmoothDamp(transform.position, TargetPosition, ref moveVelocity, SmoothTime);
            }

            // 视觉效果更新 (使用 MaterialPropertyBlock 以免内存泄漏)
            if (propBlock == null) propBlock = new MaterialPropertyBlock();
            var renderers = GetComponentsInChildren<Renderer>();
            Color targetColor = Color.white;
            if (isVisualBurning)
            {
                targetColor = Color.Lerp(Color.white, Color.red, Mathf.PingPong(Time.time * 3f, 1f));
            }
            else if (isVisualBroken)
            {
                targetColor = Color.gray; // 灰化
            }

            foreach (var rend in renderers)
            {
                if (rend != null)
                {
                    rend.GetPropertyBlock(propBlock);
                    propBlock.SetColor("_Color", targetColor);
                    rend.SetPropertyBlock(propBlock);
                }
            }
        }

        private void LateUpdate()
        {
            // 实时将头顶 BillboardCanvas 面向主摄像机，防止三维旋转倾斜
            var canvas = transform.Find("BillboardCanvas");
            if (canvas != null && Camera.main != null)
            {
                canvas.LookAt(canvas.position + Camera.main.transform.rotation * Vector3.forward,
                              Camera.main.transform.rotation * Vector3.up);
            }
        }

        /// <summary>
        /// 接收脏实体数据快照，原子刷新属性（版本低则废弃）
        /// </summary>
        public void ApplySnapshot(DirtyEntitySnapshot snap)
        {
            if (snap.Version < LastSyncedVersion)
            {
                return; // 防乱序：丢弃过期版本快照
            }

            bool isFirstSync = (LastSyncedVersion == 0);
            LastSyncedVersion = snap.Version;
            TargetPosition = snap.Position;

            if (isFirstSync)
            {
                transform.position = snap.Position;
                moveVelocity = Vector3.zero;
            }

            // 缓存当前最新的快照（深拷贝）
            CachedSnapshot.EntityId = snap.EntityId;
            CachedSnapshot.Position = snap.Position;
            CachedSnapshot.HP = snap.HP;
            CachedSnapshot.Stamina = snap.Stamina;
            CachedSnapshot.Version = snap.Version;
            CachedSnapshot.PositionOnly = snap.PositionOnly;
            CachedSnapshot.State = snap.State;
            CachedSnapshot.Name = snap.Name;
            CachedSnapshot.PrefabId = snap.PrefabId;
            CachedSnapshot.PrefabPath = snap.PrefabPath;
            CachedSnapshot.NodeType = snap.NodeType;
            CachedSnapshot.HasHP = snap.HasHP;
            CachedSnapshot.HasStamina = snap.HasStamina;
            CachedSnapshot.Tags.Clear();
            if (snap.Tags != null)
            {
                CachedSnapshot.Tags.AddRange(snap.Tags);
            }

            // 如果是销毁包，直接进行回收 (契约：HP < 0f 代表销毁)
            if (snap.HP < 0f)
            {
                Recycle();
                return;
            }

            // 若不是仅同步坐标，则更新状态特效与 UI
            if (!snap.PositionOnly)
            {
                // 1. 视觉状态匹配 (P0 state 权威，fallback 到 tags)
                bool isBurning = false;
                bool isBroken = false;

                if (!string.IsNullOrEmpty(snap.State))
                {
                    if (snap.State == "burning")
                    {
                        isBurning = true;
                    }
                    else if (snap.State == "broken")
                    {
                        isBroken = true;
                    }
                    // state == "normal" 时，不亮火，不破碎 (压过 tag)
                }
                else
                {
                    // state 为空或未知值，fallback tags
                    if (snap.Tags.Contains("burning") || snap.Tags.Contains("fire"))
                    {
                        isBurning = true;
                    }
                    else if (snap.Tags.Contains("broken"))
                    {
                        isBroken = true;
                    }
                }

                isVisualBurning = isBurning;
                isVisualBroken = isBroken;

                if (FireVFX != null)
                {
                    FireVFX.SetActive(isVisualBurning);
                }

                // 2. 体力状态同步 (Stamina 归一化为 0-1)
                if (StaminaSlider != null)
                {
                    if (snap.HasStamina)
                    {
                        StaminaSlider.gameObject.SetActive(true);
                        StaminaSlider.value = Mathf.Clamp01(snap.Stamina / 100f);
                    }
                    else
                    {
                        StaminaSlider.gameObject.SetActive(false);
                    }
                }

                // 3. 生命状态同步 (HP 归一化为 0-1，且当无 HP 时隐藏)
                if (HPSlider != null)
                {
                    if (snap.HasHP)
                    {
                        HPSlider.gameObject.SetActive(true);
                        HPSlider.value = Mathf.Clamp01(snap.HP / 100f);
                    }
                    else
                    {
                        HPSlider.gameObject.SetActive(false);
                    }
                }

                // 4. 动态更新头顶 Name 和 State 文字
                if (InfoTextMesh != null)
                {
                    string displayName = !string.IsNullOrEmpty(snap.Name) ? snap.Name : snap.EntityId;
                    string stateStr = !string.IsNullOrEmpty(snap.State) ? snap.State : "unknown";
                    InfoTextMesh.text = $"{displayName}\n[{stateStr}]";
                }
            }
        }

        /// <summary>
        /// 实体被移出或销毁时的对象池回收处理
        /// </summary>
        public void Recycle()
        {
            // 重置状态
            LastSyncedVersion = 0;
            TargetPosition = Vector3.zero;
            moveVelocity = Vector3.zero;
            if (FireVFX != null) FireVFX.SetActive(false);

            isVisualBurning = false;
            isVisualBroken = false;

            // 恢复 PropertyBlock 颜色
            var renderers = GetComponentsInChildren<Renderer>();
            if (propBlock != null)
            {
                propBlock.Clear();
                foreach (var rend in renderers)
                {
                    if (rend != null)
                    {
                        rend.SetPropertyBlock(propBlock);
                    }
                }
            }

            CachedSnapshot.Reset();
            gameObject.SetActive(false);
        }
    }
}
