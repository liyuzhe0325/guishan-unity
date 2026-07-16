using System;
using System.Collections.Generic;
using UnityEngine;
using Guishan.Brain;
using Guishan.Execution;
using Guishan.Brain.SceneSeed;

namespace Guishan.Box.Verification
{
    // =============================================================================
    // 模块定位：箱 / GSHC 窄探针批（Play 与 Unattended 共用）
    // 职责：单表跑齐 SliceProbe 窄批并打 [SUMMARY]；供 SliceProbeRunner 与 UnattendedSliceProbeHost。
    // 关联：TC-ug-2-unattended-command-exit · docs/how-to/plans/ug-1-exit-audit-annex.md
    // 扩展：新窄探针只加本表，禁止在 Runner/Host 各抄一份。
    // 红线：不默认 RunTests / BoxVerification；不冒充 milestone L2。
    // =============================================================================

    public sealed class GshcNarrowProbeBatchResult
    {
        public int TotalProbes;
        public List<string> FailedProbeIds = new List<string>();
        public bool Passed => FailedProbeIds.Count == 0;
    }

    public static class GshcNarrowProbeBatch
    {
        public const string SummaryPassPrefix = "[SliceProbeRunner][SUMMARY] PASS";
        public const string SummaryFailPrefix = "[SliceProbeRunner][SUMMARY] FAIL";

        /// <summary>
        /// Runs the GSHC narrow probe profile. When <paramref name="rebindPlayRuntime"/> is true,
        /// restores Bootstrap / Locator after probes (Play channel · SEC-08). Unattended exit may pass false.
        /// </summary>
        public static GshcNarrowProbeBatchResult RunAll(bool rebindPlayRuntime)
        {
            Debug.Log("[SliceProbeRunner] GSHC narrow profile: seed_load + m2 + exec + c3 + hybrid_c4 + hybrid_c8 + hybrid_c9 + hybrid_c10 + m5_f1 + m5_f2 + m5_f3 (no food-slice).");

            if (GameObject.Find("BoxVerification") != null)
            {
                Debug.LogWarning("[SliceProbeRunner] Scene still has BoxVerification — remove from scene to avoid duplicate exams / singleton pollution.");
            }

            var result = new GshcNarrowProbeBatchResult();
            int totalProbes = 0;
            var failedProbeIds = result.FailedProbeIds;

            RunProbe("seed_load.validator_tests_mounted", RunSeedLoadProbe, failedProbeIds, ref totalProbes);
            RunProbe("seed_load.m2_slice_a_customs", RunM2SliceAProbe, failedProbeIds, ref totalProbes);
            RunProbe("m2_slice_b.recipe_registry_runtime", RunM2SliceBProbe, failedProbeIds, ref totalProbes);
            RunProbe("exec_process.exec_tests_mounted", RunExecProcessProbe, failedProbeIds, ref totalProbes);
            RunProbe("template_authority.c3_probe", RunTemplateAuthorityProbe, failedProbeIds, ref totalProbes);
            RunProbe("hybrid_c4.lifecycle_heartbeat", RunHybridC4LifecycleProbe, failedProbeIds, ref totalProbes);
            bool c8Ok = RunProbe("hybrid_c8.template_merge", RunHybridC8TemplateMergeProbe, failedProbeIds, ref totalProbes);
            bool c9Ok = RunProbe("hybrid_c9.spawn_loot", RunHybridC9SpawnLootProbe, failedProbeIds, ref totalProbes);
            bool c10Ok = RunProbe("hybrid_c10.bypass_audit", RunHybridC10BypassAuditProbe, failedProbeIds, ref totalProbes);
            RunProbe("m5_f1.inventory_held", RunM5F1InventoryProbe, failedProbeIds, ref totalProbes);
            bool m5f2Ok = RunProbe("m5_f2.baseline_data", RunM5F2BaselineDataProbe, failedProbeIds, ref totalProbes);
            RunProbe("m5_f2.equipment", RunM5F2EquipmentProbe, failedProbeIds, ref totalProbes);
            RunProbe("m5_f3.containers", RunM5F3ContainersProbe, failedProbeIds, ref totalProbes);

            result.TotalProbes = totalProbes;

            if (rebindPlayRuntime)
            {
                RebindPlayRuntimeChannel();
            }

            LogPlayGates(c8Ok, c9Ok, c10Ok, m5f2Ok);
            LogSummary(result.TotalProbes, failedProbeIds);
            return result;
        }

        private static void LogPlayGates(bool c8Ok, bool c9Ok, bool c10Ok, bool m5f2Ok)
        {
            string c8 = c8Ok ? "SUCCESS" : "FAIL";
            string c9 = c9Ok ? "SUCCESS" : "FAIL";
            string m5 = m5f2Ok ? "SUCCESS" : "FAIL";
            if (c8Ok && m5f2Ok)
                Debug.Log($"[SliceProbeRunner] C8_PLAY_GATE hybrid_c8={c8} m5_f2.baseline_data={m5}");
            else
                Debug.LogError($"[SliceProbeRunner] C8_PLAY_GATE hybrid_c8={c8} m5_f2.baseline_data={m5}");

            if (c9Ok)
                Debug.Log($"[SliceProbeRunner] C9_PLAY_GATE hybrid_c9.spawn_loot={c9}");
            else
                Debug.LogError($"[SliceProbeRunner] C9_PLAY_GATE hybrid_c9.spawn_loot={c9}");

            string c10 = c10Ok ? "SUCCESS" : "FAIL";
            if (c10Ok)
                Debug.Log($"[SliceProbeRunner] C10_PLAY_GATE hybrid_c10.bypass_audit={c10}");
            else
                Debug.LogError($"[SliceProbeRunner] C10_PLAY_GATE hybrid_c10.bypass_audit={c10}");
        }

        private static bool RunProbe(string id, Action probe, List<string> failedProbeIds, ref int totalProbes)
        {
            totalProbes++;
            try
            {
                probe();
                return true;
            }
            catch (Exception ex)
            {
                failedProbeIds.Add(id);
                Debug.LogError($"[{id}] FAIL: {ex.Message}\n{ex.StackTrace}");
                return false;
            }
        }

        private static void LogSummary(int totalProbes, List<string> failedProbeIds)
        {
            if (failedProbeIds.Count == 0)
            {
                Debug.Log($"{SummaryPassPrefix} total={totalProbes} failed=0");
                return;
            }

            Debug.LogError($"{SummaryFailPrefix} total={totalProbes} failed={failedProbeIds.Count} failed_ids={string.Join(",", failedProbeIds)}");
        }

        private static void RunSeedLoadProbe()
        {
            Debug.Log("[seed_load.validator_tests_mounted] START");
            SceneSeedValidatorTests.RunGshcProbe();
            Debug.Log("[seed_load.validator_tests_mounted] SUCCESS");
        }

        private static void RunM2SliceAProbe()
        {
            Debug.Log("[seed_load.m2_slice_a_customs] START");
            SceneSeedValidatorTests.RunM2SliceAProbe();
            Debug.Log("[seed_load.m2_slice_a_customs] SUCCESS");
        }

        private static void RunM2SliceBProbe()
        {
            Debug.Log("[m2_slice_b.recipe_registry_runtime] START");
            ExecutionEngineTests.RunRecipeRegistryRuntimeProbe();
            Debug.Log("[m2_slice_b.recipe_registry_runtime] SUCCESS");
        }

        private static void RunExecProcessProbe()
        {
            Debug.Log("[exec_process.exec_tests_mounted] START");
            ExecutionEngineTests.RunGshcProbe();
            Debug.Log("[exec_process.exec_tests_mounted] SUCCESS");
        }

        private static void RunTemplateAuthorityProbe()
        {
            Debug.Log("[template_authority.c3_probe] START");
            ExecutionEngineTests.RunTemplateAuthorityProbe();
            Debug.Log("[template_authority.c3_probe] SUCCESS");
        }

        private static void RunHybridC4LifecycleProbe()
        {
            Debug.Log("[hybrid_c4.lifecycle_heartbeat] START");
            ExecutionEngineTests.RunHybridC4LifecycleProbe();
            Debug.Log("[hybrid_c4.lifecycle_heartbeat] SUCCESS");
        }

        private static void RunHybridC8TemplateMergeProbe()
        {
            Debug.Log("[hybrid_c8.template_merge] START");
            ExecutionEngineTests.RunHybridC8TemplateMergeProbe();
            Debug.Log("[hybrid_c8.template_merge] SUCCESS");
        }

        private static void RunHybridC9SpawnLootProbe()
        {
            Debug.Log("[hybrid_c9.spawn_loot] START");
            ExecutionEngineTests.RunHybridC9SpawnLootProbe();
            Debug.Log("[hybrid_c9.spawn_loot] SUCCESS");
        }

        private static void RunHybridC10BypassAuditProbe()
        {
            Debug.Log("[hybrid_c10.bypass_audit] START");
            ExecutionEngineTests.RunHybridC10BypassAuditProbe();
            Debug.Log("[hybrid_c10.bypass_audit] SUCCESS");
        }

        private static void RunM5F1InventoryProbe()
        {
            Debug.Log("[m5_f1.inventory_held] START");
            ExecutionEngineTests.RunM5F1InventoryProbe();
            Debug.Log("[m5_f1.inventory_held] SUCCESS");
        }

        private static void RunM5F2EquipmentProbe()
        {
            Debug.Log("[m5_f2.equipment] START");
            ExecutionEngineTests.RunM5F2EquipmentProbe();
            Debug.Log("[m5_f2.equipment] SUCCESS");
        }

        private static void RunM5F3ContainersProbe()
        {
            Debug.Log("[m5_f3.containers] START");
            ExecutionEngineTests.RunM5F3ContainersProbe();
            Debug.Log("[m5_f3.containers] SUCCESS");
        }

        private static void RunM5F2BaselineDataProbe()
        {
            Debug.Log("[m5_f2.baseline_data] START");
            SceneSeedValidatorTests.RunM5F2BaselineDataProbe();
            Debug.Log("[m5_f2.baseline_data] SUCCESS");
        }

        private static void RebindPlayRuntimeChannel()
        {
            var bootstrap = UnityEngine.Object.FindObjectOfType<GameBootstrap>();
            if (bootstrap == null)
            {
                Debug.LogWarning("[SliceProbeRunner] GameBootstrap not found — skip play graph rebind.");
                return;
            }

            if (!bootstrap.RebindRuntimeChannels("SliceProbeRunner"))
            {
                Debug.LogWarning("[SliceProbeRunner] Bootstrap runtime rebind failed.");
                return;
            }

            Debug.Log("[SliceProbeRunner] Play runtime re-bound to Bootstrap WorldGraph after GSHC probes.");
        }
    }
}
