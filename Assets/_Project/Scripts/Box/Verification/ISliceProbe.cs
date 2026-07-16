namespace Guishan.Box.Verification
{
    /// <summary>
    /// GSHC Phase 3 — narrow runtime probe contract. Host runners invoke explicitly; not default Play.
    /// </summary>
    public interface ISliceProbe
    {
        string ProbeId { get; }

        ProbeResult Run(SliceProbeContext context);
    }
}
