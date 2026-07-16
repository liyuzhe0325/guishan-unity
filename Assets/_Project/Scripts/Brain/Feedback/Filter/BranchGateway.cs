using Guishan.Brain.Feedback.Core;

namespace Guishan.Brain.Feedback.Filter
{
    /// <summary>
    /// 分支入口：心魔资质路由器 (无状态逻辑服务)
    /// 依据 NPCMindData 中的资质状态，分发路由到完整链路 (含有第3层扭曲) 或简化链路 (跳过第3层)
    /// </summary>
    public static class BranchGateway
    {
        public static bool RoutePipeline(NPCMindData mind)
        {
            if (mind == null)
            {
                return false; // 默认走简化链路
            }
            return mind.HasDemonQualification;
        }
    }
}
