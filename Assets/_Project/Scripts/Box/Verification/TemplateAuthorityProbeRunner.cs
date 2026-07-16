using System;
using UnityEngine;
using Guishan.Execution;

namespace Guishan.Box.Verification
{
    /// <summary>
    /// Manual TC-hybrid-c3 probe. Attach to an empty scene GameObject only while verifying C3.
    /// </summary>
    public class TemplateAuthorityProbeRunner : MonoBehaviour
    {
        private void Start()
        {
            Debug.Log("[template_authority.c3_probe] START");

            try
            {
                ExecutionEngineTests.RunTemplateAuthorityProbe();
                Debug.Log("[template_authority.c3_probe] SUCCESS");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[template_authority.c3_probe] FAIL: {ex.Message}\n{ex.StackTrace}");
                throw;
            }
        }
    }
}
