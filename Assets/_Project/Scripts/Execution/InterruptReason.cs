using System;

namespace Guishan.Execution
{
    public class InterruptReason
    {
        public string Code { get; set; }
        public string Source { get; set; }
        public int Priority { get; set; }
        public string Payload { get; set; }

        // 优先级常量 (Task 4)
        public const int L0 = 0; // epoch_reset / actor_destroyed
        public const int L1 = 1; // lethal_damage / hit / player_force
        public const int L2 = 2; // target_lost / reservation_failed / path_blocked
        public const int L3 = 3; // soft_cancel / low_priority_change

        public InterruptReason(string code, string source, int priority, string payload = null)
        {
            Code = code;
            Source = source;
            Priority = priority;
            Payload = payload;
        }
    }
}
