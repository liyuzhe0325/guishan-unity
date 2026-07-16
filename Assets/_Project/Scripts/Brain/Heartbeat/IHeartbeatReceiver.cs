namespace Guishan.Brain.Heartbeat
{
    /// <summary>
    /// 时序节拍等级（按物理现实秒为基准间隔）
    /// </summary>
    public enum TickLevel
    {
        /// <summary>L0: 0.1秒（玩家输入消抖、平滑表现，不受暂停和时间缩放影响）</summary>
        Realtime = 0,

        /// <summary>L1: 1.0秒（动作进度更新、动画状态检测）</summary>
        Fast = 1,

        /// <summary>L2: 5.0秒（客观大物理规则Tick、GOAP心智决策重规划）</summary>
        Standard = 2,

        /// <summary>L3: 30.0秒（因果链剧情扫描、谣言在社交网中扩散传播）</summary>
        Slow = 3,

        /// <summary>L4: 游戏内1小时（轮回天道业力宏观结算、全局快照备份）</summary>
        Epoch = 4
    }

    /// <summary>
    /// 本项目所有规则与脑层子系统统一继承的心跳接收契约
    /// </summary>
    public interface IHeartbeatReceiver
    {
        /// <summary>
        /// 获取该模块希望订阅的心跳层级
        /// </summary>
        TickLevel GetDesiredLevel();

        /// <summary>
        /// 该模块是否已经初始化并准备好接收心跳（防止未就绪时触发空引用）
        /// </summary>
        bool IsReady { get; }

        /// <summary>
        /// 节拍触发回调
        /// </summary>
        /// <param name="currentLevel">当前触发的心跳层级</param>
        /// <param name="gameTimeSeconds">当前的绝对游戏时间（秒）</param>
        void OnPulse(TickLevel currentLevel, long gameTimeSeconds);
    }
}
