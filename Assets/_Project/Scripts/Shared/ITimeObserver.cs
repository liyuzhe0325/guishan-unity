using System;

namespace Guishan.Shared
{
    public interface ITimeObserver
    {
        // 刻度走动脉冲（高频，如旋转太阳、微调时钟）
        void OnKeTick(GameTime currentTime);

        // 时辰走动脉冲（中频，如NPC切换日程、好感衰减）
        void OnShichenTick(GameTime currentTime);

        // 时间因果回溯（时间倒流，瞬间同步所有系统）
        void OnTimeRollback(GameTime targetTime);

        // 玩家睡觉/过场时的大幅时间跳跃（快速批量结算，避免鬼畜和卡顿）
        void OnTimeSkipped(GameTime oldTime, GameTime newTime);
    }
}
