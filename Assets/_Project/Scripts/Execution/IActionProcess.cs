using System;

namespace Guishan.Execution
{
    public interface IActionProcess
    {
        string ActionId { get; }
        string ActorId { get; }
        string TargetId { get; }
        string TraceId { get; }
        bool IsComplete { get; }
        bool IsSuccess { get; }
        bool IsLongRunning { get; }
        bool IsTimeSensitive { get; }
        int TotalTickCount { get; }
        float AccumulatedTime { get; }
        ExecutionTrace Trace { get; }

        void OnStart();
        void Tick(float deltaTime);
        void Interrupt(InterruptReason reason);
        void OnComplete(bool success, string reason);
    }
}
