namespace Guishan.Box.Verification
{
    public enum ProbeStatus
    {
        Pass,
        Fail,
        Pending
    }

    public struct ProbeResult
    {
        public string ProbeId;
        public ProbeStatus Status;
        public string Message;

        public static ProbeResult Pass(string probeId)
        {
            return new ProbeResult
            {
                ProbeId = probeId,
                Status = ProbeStatus.Pass,
                Message = null
            };
        }

        public static ProbeResult Fail(string probeId, string message)
        {
            return new ProbeResult
            {
                ProbeId = probeId,
                Status = ProbeStatus.Fail,
                Message = message
            };
        }

        public static ProbeResult Pending(string probeId, string message = null)
        {
            return new ProbeResult
            {
                ProbeId = probeId,
                Status = ProbeStatus.Pending,
                Message = message
            };
        }
    }
}
