using UnityEngine;

namespace Guishan.Box.Verification
{
    /// <summary>
    /// GSHC default Play runtime channel (TC-gshc-slice-probe-runner).
    /// Delegates the narrow probe table to <see cref="GshcNarrowProbeBatch"/> (shared with Unattended Host).
    /// </summary>
    public class SliceProbeRunner : MonoBehaviour
    {
        private void Start()
        {
            GshcNarrowProbeBatch.RunAll(rebindPlayRuntime: true);
        }
    }
}
