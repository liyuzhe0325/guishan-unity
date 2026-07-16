using UnityEngine;
using Guishan.Box;
using Guishan.Brain.Planning;

namespace Guishan.View
{
    // =============================================================================
    // 模块定位：窗 / 清河村 Showcase 调试叠层（v0/v1）
    // 职责：六幕系统标签 HUD + Console 旁证；不替代 Play 卡手摸关门。
    // 关联：GuishanAutoSetup 搭台挂载；读 WorldGraphLocator.Active 推断当前幕。
    // 扩展：S4 展台上帝键可挂本组件或姊妹类。
    // 红线：只读图；禁止 ApplyChange / 抢正式 Input 根。
    // 文档：docs/how-to/cards/play-qinghe-village-showcase.md
    // =============================================================================
    public class QingheShowcaseOverlay : MonoBehaviour
    {
        private static readonly string[] ActSystemTags =
        {
            "[Showcase · M1 SceneSeed] 幕1 进村",
            "[Showcase · ②自然运转 · ③NPC] 幕2 村庄活着",
            "[Showcase · M4 Player Command] 幕3 玩家能动",
            "[Showcase · M5 Held + Equipment] 幕4 物品",
            "[Showcase · M2 Config + M4 consume] 幕5 一次交互",
            "[Showcase · M5 F3 Containers] 幕6 箱与容器"
        };

        private int currentAct = 0;
        private float playStartTime;
        private float startPlayerX;
        private float startPlayerZ;
        private bool initialized;
        private GUIStyle bannerBoxStyle;
        private GUIStyle bannerLabelStyle;

        private void Awake()
        {
            Debug.Log("[QingheShowcase] Overlay ACTIVE — 看 Game 视图左上角蓝条；Console 搜 QingheShowcase");
        }

        private void Start()
        {
            playStartTime = Time.time;
            SetAct(1);
        }

        private void LateUpdate()
        {
            if (!WorldGraphLocator.HasActive)
            {
                return;
            }

            var graph = WorldGraphLocator.Active;
            var player = graph.GetNode("player");
            if (player == null)
            {
                return;
            }

            if (!initialized)
            {
                startPlayerX = player.GetNumericProp("x", player.Position.x);
                startPlayerZ = player.GetNumericProp("z", player.Position.z);
                initialized = true;
            }

            if (currentAct < 2 && Time.time - playStartTime >= 8f)
            {
                SetAct(2);
            }

            if (currentAct < 3 && HasPlayerMoved(player))
            {
                SetAct(3);
            }

            if (currentAct < 4 && HasHeldItem(graph))
            {
                SetAct(4);
            }

            if (currentAct < 5 && IsConsumeDemonstrated(graph))
            {
                SetAct(5);
            }

            if (currentAct < 6 && IsContainerDemonstrated(graph))
            {
                SetAct(6);
            }
        }

        private void OnGUI()
        {
            if (currentAct < 1 || currentAct > ActSystemTags.Length)
            {
                return;
            }

            EnsureBannerStyles();

            const float width = 520f;
            const float height = 36f;
            var rect = new Rect(12f, 12f, width, height);

            GUI.Box(rect, GUIContent.none, bannerBoxStyle);
            var labelRect = new Rect(rect.x + 10f, rect.y + 8f, rect.width - 20f, rect.height - 10f);
            GUI.Label(labelRect, ActSystemTags[currentAct - 1], bannerLabelStyle);

            var hintRect = new Rect(12f, rect.yMax + 4f, width, 22f);
            GUI.Label(hintRect, BuildAwangStatusLine(), bannerLabelStyle);

            var clockRect = new Rect(12f, hintRect.yMax + 2f, width, 22f);
            GUI.Label(clockRect, BuildClockAndPlayerLine(), bannerLabelStyle);
        }

        private static string BuildClockAndPlayerLine()
        {
            if (!WorldGraphLocator.HasActive)
            {
                return "时间：图未就绪";
            }

            var graph = WorldGraphLocator.Active;
            var t = graph.GetCurrentTime();
            string clock = t != null
                ? $"日{t.Day} · 时辰{t.Shichen} · 刻{t.Ke}"
                : "时间：—";

            var player = graph.GetNode("player");
            if (player == null)
            {
                return $"{clock} · 玩家：缺失";
            }

            float hunger = player.GetNumericProp("hunger", 0f);
            float stamina = player.HasNumericProp("stamina")
                ? player.GetNumericProp("stamina", 0f)
                : player.GetNumericProp("fatigue", 0f);
            return $"{clock} · 玩家 hunger={hunger:F0} stamina={stamina:F0}（约20秒/时辰）";
        }

        private static string BuildAwangStatusLine()
        {
            if (!WorldGraphLocator.HasActive)
            {
                return "阿旺：图未就绪";
            }

            var graph = WorldGraphLocator.Active;
            var awang = graph.GetNode("npc_awang");
            if (awang == null)
            {
                return "阿旺：节点缺失";
            }

            float hunger = awang.GetNumericProp("hunger", 0f);
            string goal = "none";
            var memory = PlanningManager.Instance.GetPlanMemory("npc_awang");
            if (memory?.CurrentGoal != null)
            {
                goal = memory.CurrentGoal.GoalId;
            }

            string action = "-";
            var next = PlanningManager.Instance.GetNextAction("npc_awang");
            if (next != null && !string.IsNullOrEmpty(next.ActionId))
            {
                action = next.ActionId;
            }

            return $"阿旺 · hunger={hunger:F0} · goal={goal} · next={action}";
        }

        private void EnsureBannerStyles()
        {
            if (bannerBoxStyle != null)
            {
                return;
            }

            bannerBoxStyle = new GUIStyle(GUI.skin.box);
            var tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, new Color(0.05f, 0.12f, 0.22f, 0.92f));
            tex.Apply();
            bannerBoxStyle.normal.background = tex;

            bannerLabelStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleLeft,
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                wordWrap = false
            };
            bannerLabelStyle.normal.textColor = new Color(0.55f, 0.95f, 1f, 1f);
        }

        private void SetAct(int act)
        {
            if (act < 1 || act > ActSystemTags.Length || act == currentAct)
            {
                return;
            }

            currentAct = act;
            Debug.Log($"[QingheShowcase] {ActSystemTags[act - 1]}");
        }

        private bool HasPlayerMoved(GraphNode player)
        {
            float x = player.GetNumericProp("x", player.Position.x);
            float z = player.GetNumericProp("z", player.Position.z);
            float dx = x - startPlayerX;
            float dz = z - startPlayerZ;
            return (dx * dx + dz * dz) > 4f;
        }

        private static bool HasHeldItem(WorldGraph graph)
        {
            var held = graph.GetInEdges("player", "held_by");
            return held != null && held.Count > 0;
        }

        private static bool IsConsumeDemonstrated(WorldGraph graph)
        {
            var bread = graph.GetNode("bread");
            if (bread != null && bread.HasTag("consumed"))
            {
                return true;
            }

            var player = graph.GetNode("player");
            if (player != null)
            {
                float hunger = player.GetNumericProp("hunger", 30f);
                if (hunger < 29.5f)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsContainerDemonstrated(WorldGraph graph)
        {
            var contents = graph.GetInEdges("chest", "located_in");
            return contents != null && contents.Count > 0;
        }
    }
}
