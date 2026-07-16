using UnityEditor;
using UnityEngine;
using Guishan.Execution;

namespace Guishan.EditorTools
{
    // =============================================================================
    // 模块定位：Editor / P3 弱自适应验收菜单
    // 职责：一键跑 AdaptiveTunableGate Acceptance SelfCheck（不进 Play、不写种子）
    // 关联：TC-enveloped-evolution-p3-runtime-adaptive · ExecutionEngineTests.RunAdaptiveTunableGateP3Probe
    // 红线：本菜单 ≠ L2 Play；≠ 开放进化；≠ 写 live 种子
    // =============================================================================
    public static class AdaptiveTunableGateP3Menu
    {
        [MenuItem("Guishan/Enveloped/P3 Run AdaptiveTunableGate Probe")]
        public static void RunP3Probe()
        {
            try
            {
                ExecutionEngineTests.RunAdaptiveTunableGateP3Probe();
                Debug.Log("[AdaptiveTunableGateP3Menu] RESULT PASS · 见 Console 绿色 [AdaptiveTunableGate][P3] PASS");
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[AdaptiveTunableGateP3Menu] RESULT FAIL · {ex.Message}");
                throw;
            }
        }
    }
}
