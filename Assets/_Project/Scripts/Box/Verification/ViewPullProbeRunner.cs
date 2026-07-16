using System;
using UnityEngine;
using Guishan.Box.Verification.Probes.ViewPull;

namespace Guishan.Box.Verification
{
    /// <summary>
    /// GSHC Phase 3.3 — manual Dev scene host for view_pull.dirty_field_binding (TC-gshc-phase3-islice-probe).
    /// runtime_channel: ViewPullProbeRunner. Do not attach to GuishanAutoSetup or SliceProbeRunner chain.
    /// </summary>
    public class ViewPullProbeRunner : MonoBehaviour
    {
        private void Start()
        {
            Debug.Log("[view_pull.dirty_field_binding] START");

            try
            {
                var probe = new DirtyFieldBindingProbe();
                var context = new SliceProbeContext();
                ProbeResult result = probe.Run(context);

                if (result.Status != ProbeStatus.Pass)
                {
                    throw new Exception(result.Message ?? $"Probe {result.ProbeId} returned {result.Status}");
                }

                Debug.Log("[view_pull.dirty_field_binding] SUCCESS");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[view_pull.dirty_field_binding] FAIL: {ex.Message}\n{ex.StackTrace}");
            }
        }
    }
}
