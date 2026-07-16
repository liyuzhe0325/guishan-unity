using System;
using System.Reflection;
using UnityEngine;
using Guishan.Brain;
using Guishan.Execution;
using Guishan.Brain.SceneSeed;
using Guishan.Brain.Translation;
using Guishan.Box;

namespace Guishan.Box.Verification
{
    /// <summary>
    /// GSHC Phase 2 — 点名负例/深度剖面（TC-gshc-phase2-scenario-profiles）。
    /// 不挂 GuishanAutoSetup；手动拖入场景或 Dev 场景专用。
    /// profile: seed_load_negative | exec_process_negative
    /// </summary>
    public class GshcScenarioProfileRunner : MonoBehaviour
    {
        [Tooltip("seed_load_negative | exec_process_negative")]
        public string profile = "seed_load_negative";

        private void Start()
        {
            Debug.Log($"[GshcScenarioProfileRunner] profile={profile} (not default Play)");

            try
            {
                switch (profile)
                {
                    case "seed_load_negative":
                        Debug.Log("[seed_load.negative_profile] START");
                        SceneSeedValidatorTests.RunSeedNegativeProbe();
                        Debug.Log("[seed_load.negative_profile] SUCCESS");
                        break;
                    case "exec_process_negative":
                        Debug.Log("[exec_process.negative_profile] START");
                        ExecutionEngineTests.RunExecNegativeProbe();
                        Debug.Log("[exec_process.negative_profile] SUCCESS");
                        break;
                    default:
                        throw new Exception($"Unknown GSHC profile '{profile}'. Use seed_load_negative or exec_process_negative.");
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[GshcScenarioProfileRunner] FAIL profile={profile}: {ex.Message}\n{ex.StackTrace}");
            }

            RebindPlayRuntimeChannel();
        }

        private static void RebindPlayRuntimeChannel()
        {
            var bootstrap = UnityEngine.Object.FindObjectOfType<GameBootstrap>();
            if (bootstrap == null) return;

            var graphField = typeof(GameBootstrap).GetField("worldGraph", BindingFlags.NonPublic | BindingFlags.Instance);
            var graph = graphField?.GetValue(bootstrap) as WorldGraph;
            if (graph == null) return;

            BrainGate.Clear();
            ActionScheduler.Instance.CancelAllActiveProcesses(
                new InterruptReason("gshc_profile_cleanup", "GshcScenarioProfileRunner", InterruptReason.L3));
            ActionScheduler.Instance.Clear();
            ActionScheduler.Instance.Initialize(graph);
            PlayerOrderBoard.Instance.Initialize(graph);
            PlayerOrderBoard.Instance.Clear();
            PlayerCommandRouter.Instance.Initialize(graph);
        }
    }
}
