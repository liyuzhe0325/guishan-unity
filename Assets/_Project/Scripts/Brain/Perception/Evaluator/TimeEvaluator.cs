using Guishan.Box;
using Guishan.Shared;

namespace Guishan.Brain.Perception
{
    /// <summary>
    /// 时间条件评估器：判断当前时辰是否在指定的时间区间内
    /// </summary>
    public class TimeEvaluator : IConditionEvaluator
    {
        public string ConditionType => "time";

        public bool Evaluate(IReadOnlyWorldGraph graph, GraphNode conditionNode, PerceptionSnapshot perceiverSnapshot, GraphNode targetNode)
        {
            if (TimeManager.Instance == null) return true;

            int currentShichen = TimeManager.Instance.CurrentTime.Shichen;
            int startShichen = (int)conditionNode.GetNumericProp("start_shichen", 0f);
            int endShichen = (int)conditionNode.GetNumericProp("end_shichen", 11f); // 清河村12时辰

            if (startShichen <= endShichen)
            {
                return currentShichen >= startShichen && currentShichen <= endShichen;
            }
            else
            {
                // 跨天情况 (例如：从 10 戌时 到 2 丑时)
                return currentShichen >= startShichen || currentShichen <= endShichen;
            }
        }
    }
}
