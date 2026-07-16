namespace Guishan.Box
{
    /// <summary>
    /// 世界状态快照拉取提供者接口
    /// </summary>
    public interface IWorldSnapshotProvider
    {
        /// <summary>
        /// 帧末主动获取最新的脏实体状态同步包（视图层调用）
        /// </summary>
        SyncPackage GetLatestPackage();

        /// <summary>
        /// 提供完全一致的快照读取接口
        /// </summary>
        SyncPackage GetSnapshot();
    }
}
