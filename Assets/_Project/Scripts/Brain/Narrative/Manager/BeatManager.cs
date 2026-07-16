using System;
using System.Collections.Generic;
using Guishan.Box;
using Guishan.Brain.Narrative.Core;
using Guishan.Brain.Narrative.Config;
using Guishan.Brain.Narrative.Executor;

namespace Guishan.Brain.Narrative.Manager
{
    // =============================================================================
    // 模块定位：脑 / 规则③ 叙事层（七层栈 · 节拍编排）
    // 职责：NarrativeState 生命周期；激活信号仲裁、双队列、分阶段推进 Beat。
    // 关联：BeatDetector → BeatManager → BeatExecutor；配置来自 NarrativeLibrary。
    // 扩展：新剧情节拍加 BeatDefinition + Library 注册；引导/强制包走 Executor，勿 View 直改图。
    // 红线：叙事注入动机/计划须可还原；写箱仍经批准路径；≠ 因果链导演（⑤ Causality）。
    // 文档：brain-rule-entry-directory §1 ③ · deepseek_evolution_context（叙事栈）
    // =============================================================================
    public static class BeatManager
    {
        public static void UpdateManager(
            NarrativeState state,
            WorldGraph graph,
            float deltaTime,
            List<ActivationSignal> signals)
        {
            state.CurrentTime += deltaTime;

            // 1. 处理最新触发的激活信号
            foreach (var signal in signals)
            {
                ArbitrateAndQueue(state, signal);
            }

            // 2. 推进所有当前活跃的节拍生命周期 (分阶段推进)
            for (int i = state.ActiveBeats.Count - 1; i >= 0; i--)
            {
                var active = state.ActiveBeats[i];
                var def = NarrativeLibrary.GetBeat(active.BeatId);

                if (def == null || active.Status == "paused") continue;

                active.ElapsedInPhase += deltaTime;

                // 检查阶段推进
                if (def.Phases.Count > 0 && active.CurrentPhaseIndex < def.Phases.Count)
                {
                    var phase = def.Phases[active.CurrentPhaseIndex];
                    if (active.ElapsedInPhase >= phase.Duration)
                    {
                        // 晋级到下一阶段
                        active.CurrentPhaseIndex++;
                        active.ElapsedInPhase = 0f;

                        if (active.CurrentPhaseIndex >= def.Phases.Count)
                        {
                            // 全部阶段完成，执行结束清理
                            BeatExecutor.ExecuteEndCleanup(active.BeatId, def, graph);
                            state.ActiveBeats.RemoveAt(i);
                            UnityEngine.Debug.Log($"[BeatManager] 剧情节拍 {active.BeatId} 正常执行完毕，退出并完成清理。");
                        }
                        else
                        {
                            // 执行下一阶段的原子操作
                            var nextPhase = def.Phases[active.CurrentPhaseIndex];
                            BeatExecutor.ExecutePhaseOperation(active.BeatId, nextPhase, graph);
                        }
                    }
                }
            }

            // 3. 从就绪队列 ReadyQueue 自动推进下一个节拍进入执行
            TryPromoteReadyBeats(state, graph);
        }

        public static void ArbitrateAndQueue(NarrativeState state, ActivationSignal signal)
        {
            if (state.History.IsTriggered(signal.BeatId))
            {
                var defTemp = NarrativeLibrary.GetBeat(signal.BeatId);
                if (defTemp != null && (defTemp.OncePerGame || (defTemp.OncePerEpoch && state.History.IsTriggeredInEpoch(signal.BeatId, state.Epoch))))
                {
                    return; // 严格防重触发
                }
            }

            var def = NarrativeLibrary.GetBeat(signal.BeatId);
            if (def == null) return;

            // 记录触发历史
            state.History.RecordTrigger(signal.BeatId, state.CurrentTime, state.Epoch);

            if (def.ExecutionMode == BeatExecutionMode.Forced)
            {
                // 🌟 强制层节拍：全大世界同时最多只允许有 1 个处于活跃执行中！
                ActiveBeatState currentActiveForced = null;
                foreach (var act in state.ActiveBeats)
                {
                    var actDef = NarrativeLibrary.GetBeat(act.BeatId);
                    if (actDef != null && actDef.ExecutionMode == BeatExecutionMode.Forced)
                    {
                        currentActiveForced = act;
                        break;
                    }
                }

                if (currentActiveForced != null)
                {
                    if (def.Priority > currentActiveForced.Priority)
                    {
                        // 🌟 优先级抢占：挂起/暂停当前的 Forced 节拍，将旧的扔回 ReadyQueue，激活高优节拍
                        UnityEngine.Debug.LogWarning($"[BeatManager] 高优强制节拍 {def.BeatId} (P:{def.Priority}) 强行打断挂起当前强制节拍 {currentActiveForced.BeatId} (P:{currentActiveForced.Priority})");

                        // 挂起原执行器，并将其状态记为 paused
                        var curDef = NarrativeLibrary.GetBeat(currentActiveForced.BeatId);
                        BeatExecutor.PauseBeat(currentActiveForced.BeatId, curDef);
                        currentActiveForced.Status = "paused";

                        // 激活新节拍
                        var newState = new ActiveBeatState
                        {
                            BeatId = def.BeatId,
                            Priority = def.Priority,
                            StartTime = state.CurrentTime,
                            Status = "executing"
                        };
                        state.ActiveBeats.Add(newState);
                        BeatExecutor.ExecuteStart(def);
                    }
                    else
                    {
                        // 优先级低，直接进入 ready_queue 排队
                        EnqueueReady(state, signal.BeatId, def.Priority, "已有更高优先级的强制节拍正在执行");
                    }
                }
                else
                {
                    // 当前无强制节拍活跃，直接执行
                    var newState = new ActiveBeatState
                    {
                        BeatId = def.BeatId,
                        Priority = def.Priority,
                        StartTime = state.CurrentTime,
                        Status = "executing"
                    };
                    state.ActiveBeats.Add(newState);
                    BeatExecutor.ExecuteStart(def);
                }
            }
            else
            {
                // 🌟 引导层节拍：允许叠加，但设上限 5 个同时活跃
                int guidedCount = 0;
                foreach (var act in state.ActiveBeats)
                {
                    var actDef = NarrativeLibrary.GetBeat(act.BeatId);
                    if (actDef != null && actDef.ExecutionMode == BeatExecutionMode.Guided) guidedCount++;
                }

                if (guidedCount < 5)
                {
                    var newState = new ActiveBeatState
                    {
                        BeatId = def.BeatId,
                        Priority = def.Priority,
                        StartTime = state.CurrentTime,
                        Status = "executing"
                    };
                    state.ActiveBeats.Add(newState);
                    BeatExecutor.ExecuteStart(def);
                }
                else
                {
                    EnqueueReady(state, signal.BeatId, def.Priority, "引导层节拍活跃数达到上限 5 个");
                }
            }
        }

        private static void EnqueueReady(NarrativeState state, string beatId, int priority, string reason)
        {
            // 查重，防止重复进入 ready 队列
            foreach (var q in state.ReadyQueue)
            {
                if (q.BeatId == beatId) return;
            }

            state.ReadyQueue.Add(new QueueEntry(beatId, priority, state.CurrentTime, reason));
            // 按优先级降序排序 (高优先级在前)
            state.ReadyQueue.Sort((a, b) => b.Priority.CompareTo(a.Priority));
        }

        private static void TryPromoteReadyBeats(NarrativeState state, WorldGraph graph)
        {
            if (state.ReadyQueue.Count == 0) return;

            // 检查是否有空间容纳新的强制/引导节拍
            bool hasActiveForced = false;
            int guidedCount = 0;
            foreach (var act in state.ActiveBeats)
            {
                var actDef = NarrativeLibrary.GetBeat(act.BeatId);
                if (actDef != null)
                {
                    if (actDef.ExecutionMode == BeatExecutionMode.Forced && act.Status == "executing")
                        hasActiveForced = true;
                    else if (actDef.ExecutionMode == BeatExecutionMode.Guided)
                        guidedCount++;
                }
            }

            for (int i = 0; i < state.ReadyQueue.Count; i++)
            {
                var q = state.ReadyQueue[i];
                var def = NarrativeLibrary.GetBeat(q.BeatId);
                if (def == null) continue;

                if (def.ExecutionMode == BeatExecutionMode.Forced && !hasActiveForced)
                {
                    // 找到了之前暂停挂起的该节拍，如果它已经在 active 列表中，则恢复它
                    ActiveBeatState pausedBeat = state.ActiveBeats.Find(a => a.BeatId == q.BeatId && a.Status == "paused");
                    if (pausedBeat != null)
                    {
                        pausedBeat.Status = "executing";
                        BeatExecutor.ResumeBeat(q.BeatId, def);
                        UnityEngine.Debug.Log($"[BeatManager] 恢复执行被挂起的强制节拍: {q.BeatId}");
                    }
                    else
                    {
                        // 全新激活
                        var newState = new ActiveBeatState
                        {
                            BeatId = def.BeatId,
                            Priority = def.Priority,
                            StartTime = state.CurrentTime,
                            Status = "executing"
                        };
                        state.ActiveBeats.Add(newState);
                        BeatExecutor.ExecuteStart(def);
                    }

                    state.ReadyQueue.RemoveAt(i);
                    break; // 一次只提拔一个 Forced
                }
                else if (def.ExecutionMode == BeatExecutionMode.Guided && guidedCount < 5)
                {
                    var newState = new ActiveBeatState
                    {
                        BeatId = def.BeatId,
                        Priority = def.Priority,
                        StartTime = state.CurrentTime,
                        Status = "executing"
                    };
                    state.ActiveBeats.Add(newState);
                    BeatExecutor.ExecuteStart(def);
                    state.ReadyQueue.RemoveAt(i);
                    guidedCount++;
                    i--; // 索引回退，继续推进下一个 guided
                }
            }
        }

        public static void OnEpochReset(NarrativeState state)
        {
            state.Epoch++;
            state.CurrentTime = 0f;

            // 清空活跃与双队列
            // 但保留 History 触发历史数据 (以继续提供 OncePerGame 的防重判断)
            state.ClearRuntimeQueues();
            GlobalTiltTable.Clear();
        }
    }
}
