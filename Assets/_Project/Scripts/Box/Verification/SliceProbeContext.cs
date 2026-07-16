namespace Guishan.Box.Verification
{
    /// <summary>
    /// Per-probe execution context (isolated graphs, optional hosts). Expanded in 3.2+.
    /// </summary>
    public class SliceProbeContext
    {
        public Guishan.Box.WorldGraph CreateIsolatedGraph()
        {
            return new Guishan.Box.WorldGraph();
        }
    }
}
