using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Guishan.Box.Verification;

namespace Guishan.EditorTools
{
    // =============================================================================
    // 模块定位：Editor / 无人看守 Host（UG-2）
    // 职责：batchmode 进 Play Mode → 窄批 + SUMMARY + Exit；SessionState 抗域重载。
    // executeMethod: Guishan.EditorTools.UnattendedSliceProbeHost.RunAndExit
    // =============================================================================

    public static class UnattendedSliceProbeHost
    {
        public const string ExecuteMethodName = "Guishan.EditorTools.UnattendedSliceProbeHost.RunAndExit";
        private const string PendingKey = "Guishan.Unattended.PendingRun";

        [InitializeOnLoadMethod]
        private static void ResumeAfterDomainReload()
        {
            if (!SessionState.GetBool(PendingKey, false))
            {
                return;
            }

            EditorApplication.delayCall += ContinuePendingRun;
        }

        [MenuItem("Guishan/Unattended/Run GSHC Narrow Probes And Exit")]
        public static void RunAndExit()
        {
            Debug.Log($"[UnattendedSliceProbeHost] START executeMethod={ExecuteMethodName}");
            SessionState.SetBool(PendingKey, true);
            ContinuePendingRun();
        }

        private static void ContinuePendingRun()
        {
            if (!SessionState.GetBool(PendingKey, false))
            {
                return;
            }

            if (EditorApplication.isPlaying)
            {
                EditorApplication.delayCall += RunBatchThenExit;
                return;
            }

            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            Debug.Log("[UnattendedSliceProbeHost] Entering Play Mode for narrow probes...");
            EditorApplication.isPlaying = true;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode)
            {
                return;
            }

            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            if (!SessionState.GetBool(PendingKey, false))
            {
                return;
            }

            EditorApplication.delayCall += RunBatchThenExit;
        }

        private static void RunBatchThenExit()
        {
            if (!SessionState.GetBool(PendingKey, false))
            {
                return;
            }

            SessionState.EraseBool(PendingKey);

            int exitCode = 2;
            string stampPath = Path.Combine(Application.dataPath, "..", "unattended_slice_last.json");
            try
            {
                GshcNarrowProbeBatchResult result = GshcNarrowProbeBatch.RunAll(rebindPlayRuntime: false);
                exitCode = result.Passed ? 0 : 1;
                WriteStamp(stampPath, exitCode, result);
                Debug.Log($"[UnattendedSliceProbeHost] DONE exit={exitCode} total={result.TotalProbes} failed={result.FailedProbeIds.Count}");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[UnattendedSliceProbeHost] EXCEPTION: {ex}");
                try
                {
                    File.WriteAllText(
                        stampPath,
                        "{\n  \"exit\": 2,\n  \"error\": " + JsonString(ex.Message) + "\n}\n");
                }
                catch
                {
                    // ignore
                }

                exitCode = 2;
            }

            EditorApplication.Exit(exitCode);
        }

        private static void WriteStamp(string path, int exitCode, GshcNarrowProbeBatchResult result)
        {
            string failed = result.FailedProbeIds.Count == 0
                ? ""
                : string.Join(",", result.FailedProbeIds);
            string json =
                "{\n" +
                $"  \"exit\": {exitCode},\n" +
                $"  \"passed\": {(result.Passed ? "true" : "false")},\n" +
                $"  \"total\": {result.TotalProbes},\n" +
                $"  \"failed\": {result.FailedProbeIds.Count},\n" +
                $"  \"failed_ids\": {JsonString(failed)}\n" +
                "}\n";
            File.WriteAllText(path, json);
        }

        private static string JsonString(string s)
        {
            if (s == null) return "null";
            return "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
        }
    }
}
