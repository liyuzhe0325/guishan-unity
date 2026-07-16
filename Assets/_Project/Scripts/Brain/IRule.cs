using Guishan.Box;
using Guishan.Shared;

namespace Guishan.Brain
{
    /// <summary>
    /// 规则执行后的流控制指示
    /// </summary>
    public enum RuleFlowControl
    {
        Continue,   // 允许事件继续传导给更低优先级的规则
        Intercept   // 截断事件（吞掉），后续低优先级规则不再执行
    }

    public interface IRule
    {
        // 规则的唯一命名/实例ID
        string Id { get; }

        // 监听的事件类型
        string TriggerEventType { get; }

        // 优先级（数值越大越优先评估）
        int Priority { get; }

        // 只读条件判定，强制执行无副作用设计
        bool Evaluate(IReadOnlyWorldGraph graph, GameEvent evt);

        // 执行因果写入操作
        RuleFlowControl Execute(WorldGraph graph, GameEvent evt);
    }
}
