namespace Guishan.Box
{
    // =============================================================================
    // 模块定位：箱 / 权威 WorldGraph 定位器（CR-045）
    // 职责：Bind/Active/HasActive — 心智与系统取图唯一推荐入口。
    // 关联：GameBootstrap.InitializeBox / RebindRuntimeChannels 绑定；RuleEngine.WorldGraph 委托至此。
    // 扩展：勿再经 RuleEngine.Instance.WorldGraph 取图（试卷除外 · BL-011）。
    // 红线：不发明第二套图；不替代 ApplyChange 正门（EL-008）。
    // LOCK: EL-011 · 生产取图必须经 Locator · 开锁级 contract/DEC（换标准时同轮改 BL-011）
    // 账本: docs/how-to/workflow/engineering-locks-ledger.md#el-011
    // 试卷：临时 Bind 后必须还原 Play 图（save/restore 或 Bootstrap.Rebind）；禁止 Unbind 后留下 null（SEC-08）。
    // 文档：docs/how-to/plans/cr045-worldgraph-locator-blueprint.md
    // =============================================================================

    /// <summary>
    /// Runtime active <see cref="WorldGraph"/> locator. Prefer this over
    /// <c>RuleEngine.Instance.WorldGraph</c> for production graph access.
    /// </summary>
    public static class WorldGraphLocator
    {
        private static WorldGraph active;

        public static WorldGraph Active => active;

        public static bool HasActive => active != null;

        public static void Bind(WorldGraph graph)
        {
            active = graph;
        }

        public static void Unbind(WorldGraph graph)
        {
            if (active == graph)
            {
                active = null;
            }
        }

        public static void Clear()
        {
            active = null;
        }
    }
}
