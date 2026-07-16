using Guishan.Box;

namespace Guishan.Execution
{
    /// <summary>
    /// 物理执行层上下文环境感知器
    /// 探测当前地块材质属性（如湿泥地）、地形坡度并向运动控制器输出环境速度修正因子
    /// </summary>
    public class ContextAwareness
    {
        public float EvaluateSpeedMultiplier(WorldGraph graph, string locId)
        {
            if (graph == null || !graph.NodeExists(locId)) return 1.0f;

            GraphNode locNode = graph.GetNode(locId);
            float multiplier = 1.0f;

            // 1. 地面材质感知
            if (locNode.HasTag("wet_mud"))
            {
                multiplier *= 0.5f; // 湿泥地减速 50%
            }
            else if (locNode.HasTag("road"))
            {
                multiplier *= 1.1f; // 干燥道路加速 10%
            }

            // 2. 地形坡度感知
            float slope = locNode.GetNumericProp("slope", 0f);
            if (slope > 15f) // 大于 15 度斜坡
            {
                multiplier *= 0.6f; // 爬坡减速 40%
            }

            return multiplier;
        }

        public string GetSlopeClimbState(WorldGraph graph, string locId)
        {
            if (graph == null || !graph.NodeExists(locId)) return "normal";

            GraphNode locNode = graph.GetNode(locId);
            float slope = locNode.GetNumericProp("slope", 0f);
            return slope > 15f ? "climbing" : "normal";
        }
    }
}
