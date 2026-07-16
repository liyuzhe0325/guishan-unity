using UnityEngine;

namespace Guishan.Brain.HybridEngine.Lifecycle
{
    /// <summary>
    /// C4：Hybrid Spawner/Reclaimer 生命周期运行模式。
    /// 默认 LegacyManualOnly —— 不进 TimeManager 产品心跳；手动 OnTick 仍可用。
    /// 本类型属权威策略，不是第二户口。
    /// </summary>
    public enum HybridLifecycleMode
    {
        LegacyManualOnly = 0,
        LegacyHeartbeatEnabled = 1
    }

    public static class HybridLifecyclePolicy
    {
        public static HybridLifecycleMode DefaultMode => HybridLifecycleMode.LegacyManualOnly;

        private static HybridLifecycleMode _mode = HybridLifecycleMode.LegacyManualOnly;

        public static HybridLifecycleMode CurrentMode => _mode;

        /// <summary>显式 opt-in；默认路径不得调用。启动后切换会打日志。</summary>
        public static void SetMode(HybridLifecycleMode mode)
        {
            if (_mode == mode) return;
            _mode = mode;
            Debug.Log($"[hybrid.lifecycle] mode set to {mode}");
        }

        public static void ResetToDefault()
        {
            _mode = DefaultMode;
        }

        public static bool ShouldRegisterLifecycleHeartbeats()
        {
            return _mode == HybridLifecycleMode.LegacyHeartbeatEnabled;
        }

        /// <summary>
        /// 按当前模式决定是否把 Spawner/Reclaimer 挂到 TimeManager。
        /// GameBootstrap.RegisterHeartbeats 与 C4 探针共用此入口。
        /// </summary>
        public static void ApplyLifecycleHeartbeats(TimeManager ticker)
        {
            if (ticker == null) return;

            if (!ShouldRegisterLifecycleHeartbeats())
            {
                Debug.Log("[hybrid.lifecycle] skip Spawner/Reclaimer heartbeat (LegacyManualOnly)");
                return;
            }

            ticker.RegisterHeartbeat(Spawner.Instance);
            ticker.RegisterHeartbeat(Reclaimer.Instance);
            Debug.Log("[hybrid.lifecycle] registered Spawner/Reclaimer heartbeat (LegacyHeartbeatEnabled)");
        }
    }
}
