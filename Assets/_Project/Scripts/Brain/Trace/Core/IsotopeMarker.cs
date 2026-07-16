using System;

namespace Guishan.Brain.Trace.Core
{
    /// <summary>
    /// 同位素追踪标记结构体 (值类型，完全规避运行期因字符串拼接产生的 GC 开销)
    /// </summary>
    [Serializable]
    public struct IsotopeMarker
    {
        public ulong MarkerId;            // 全局自增唯一念头 ID
        public ulong ParentMarkerId;      // 父意图 ID (0 代表根意图)
        public int BranchIndex;           // GOAP 级联后缀分支索引 (如 0, 1, 2 代表各执行步骤)

        public float OriginTime;
        public string IntentType;         // "combat", "gather", "social", "injected"
        public string SourceExplanation;  // 念头触发的根源解释

        // 🌟 反馈层正反分裂 (客观物理事实与主观认知体验的比对)
        public bool IsContaminated;       // 是否被心魔扭曲污染
        public string ObjectiveDetail;    // 物理实际结果 ("成功")
        public string SubjectiveDetail;   // 心智体验结果 ("失败")

        public IsotopeMarker(
            ulong markerId,
            ulong parentMarkerId,
            int branchIndex,
            float originTime,
            string intentType,
            string explanation)
        {
            this.MarkerId = markerId;
            this.ParentMarkerId = parentMarkerId;
            this.BranchIndex = branchIndex;
            this.OriginTime = originTime;
            this.IntentType = intentType;
            this.SourceExplanation = explanation;

            this.IsContaminated = false;
            this.ObjectiveDetail = "unknown";
            this.SubjectiveDetail = "unknown";
        }
    }
}
