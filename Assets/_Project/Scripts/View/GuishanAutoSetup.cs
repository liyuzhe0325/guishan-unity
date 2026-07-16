using UnityEngine;
using System.Reflection;
using Guishan.Box;
using Guishan.Brain;

namespace Guishan.View
{
    // =============================================================================
    // 模块定位：窗 / 场景搭台（沙盒用，非正式关卡编排器）
    // 职责：Play 时确保 WorldViewSync 先于 Bootstrap；再动态创建 Bootstrap、Sandbox、SliceProbeRunner 并反射注入箱引用。
    // 关联：本类 → GameBootstrap.Awake →（点击铃由 Bootstrap 挂）PlayerCommandRouter。
    // 扩展：正式关卡应把物体放进场景/Prefab，少靠反射；GSHC 默认通道是 SliceProbeRunner，不是 BoxVerification。
    // 红线：不得在本类二次覆盖 OnInputSignalCaptured（点击正门归 Bootstrap）；反射注入仅限搭台过渡。
    // 文档：docs/how-to/plans/module-header-backlog.md · docs/reference/Runtime_Wiring_Map.md
    // =============================================================================
    public class GuishanAutoSetup : MonoBehaviour
    {
        private void Awake()
        {
            Debug.Log("[AutoSetup] 🚀 正在启动一键大世界沙盒场景动态装配...");

            // 1. 先创建 WorldViewSync，确保 Bootstrap 激活时能完成正式输入接线
            var viewSyncGo = GameObject.Find("WorldViewSync");
            if (viewSyncGo == null)
            {
                viewSyncGo = new GameObject("WorldViewSync");
                viewSyncGo.AddComponent<WorldViewSync>();
            }

            // 2. 创建 Bootstrap 物体与组件
            var bootstrapGo = GameObject.Find("Bootstrap");
            if (bootstrapGo == null)
            {
                bootstrapGo = new GameObject("Bootstrap");
                bootstrapGo.SetActive(false); // 设为 inactive 以防 AddComponent 时立即触发 Awake
                var bootstrap = bootstrapGo.AddComponent<GameBootstrap>();

                // 动态构建图数据库并通过反射安全注入，确保运行无空值报错
                var graph = new WorldGraph();
                var wgField = typeof(GameBootstrap).GetField("worldGraph", BindingFlags.NonPublic | BindingFlags.Instance);
                if (wgField != null)
                {
                    wgField.SetValue(bootstrap, graph);
                }

                // 寻找或创建分相拓扑规则引擎 PhaseRuleEngine 并注入
                var ruleEngine = FindObjectOfType<PhaseRuleEngine>();
                if (ruleEngine == null)
                {
                    var ruleGo = new GameObject("PhaseRuleEngine");
                    ruleEngine = ruleGo.AddComponent<PhaseRuleEngine>();
                }
                var reField = typeof(GameBootstrap).GetField("phaseRuleEngine", BindingFlags.NonPublic | BindingFlags.Instance);
                if (reField != null)
                {
                    reField.SetValue(bootstrap, ruleEngine);
                }

                bootstrapGo.SetActive(true); // 注入完毕，设为 active 触发 Awake
            }

            // 3. 创建 SandboxDemo 物体与组件
            var sandboxGo = GameObject.Find("SandboxDemo");
            if (sandboxGo == null)
            {
                sandboxGo = new GameObject("SandboxDemo");
                sandboxGo.AddComponent<GuishanSandboxDemo>();
            }

            // 5. GSHC EXIT：默认 Play 挂载 SliceProbeRunner（seed + exec 窄探针；不挂 BoxVerification / food-slice）
            var runnerGo = GameObject.Find("SliceProbeRunner");
            if (runnerGo == null)
            {
                runnerGo = new GameObject("SliceProbeRunner");
                runnerGo.AddComponent<Guishan.Box.Verification.SliceProbeRunner>();
            }

            // 6. 清河村 Showcase v0：五幕系统标签叠层（只读 HUD）
            var showcaseGo = GameObject.Find("QingheShowcaseOverlay");
            if (showcaseGo == null)
            {
                showcaseGo = new GameObject("QingheShowcaseOverlay");
                showcaseGo.AddComponent<QingheShowcaseOverlay>();
                Debug.Log("[AutoSetup] QingheShowcaseOverlay mounted — Game 视图左上角应有蓝条");
            }

            if (GameObject.Find("BoxVerification") != null)
            {
                Debug.LogWarning("[AutoSetup] Legacy BoxVerification present in scene — prefer removing it; SliceProbeRunner is the default GSHC channel.");
            }

            Debug.Log("[AutoSetup] 🎉 一键动态装配与反射粘合完成！");
        }
    }
}
