using UnityEngine;
using Guishan.Box;
using Guishan.Brain.Planning;
using Guishan.Brain.Planning.Core;

namespace Guishan.Execution
{
    // =============================================================================
    // 模块定位：脑 / CR-040 窄修复 — Planning → Scheduler 消费者
    // 职责：空闲 NPC（character 标签，非 player）从 GetNextAction 入队 ActionRequest。
    // 关联：ActionScheduler.Tick 末尾调用；PlanningManager 产出计划；Decision 心跳驱动目标。
    // 扩展：全量 CR-040 关账前保持窄域；勿与 PlayerOrderBoard 抢 player。
    // 红线：只 EnqueueRequest，禁止旁路 ApplyChange。
    // 文档：docs/how-to/cards/TC-qinghe-showcase-s3b-npc-wiring.md · code-read-findings CR-040
    // =============================================================================
    public static class NpcAutonomyDispatchBridge
    {
        public static void TryDispatchIdleNpcs(WorldGraph graph)
        {
            if (graph == null)
            {
                return;
            }

            var scheduler = ActionScheduler.Instance;
            var active = scheduler.ActiveProcesses;
            var pending = scheduler.PendingQueue;
            var characters = graph.QueryNodesByTag("character");

            for (int i = 0; i < characters.Count; i++)
            {
                var node = characters[i];
                string npcId = node.Id;
                if (string.IsNullOrEmpty(npcId) || npcId == "player")
                {
                    continue;
                }

                if (active.ContainsKey(npcId))
                {
                    continue;
                }

                bool hasPending = false;
                for (int p = 0; p < pending.Count; p++)
                {
                    if (pending[p].actor_id == npcId)
                    {
                        hasPending = true;
                        break;
                    }
                }

                if (hasPending)
                {
                    continue;
                }

                AtomicAction next = PlanningManager.Instance.GetNextAction(npcId);
                if (next == null || string.IsNullOrEmpty(next.ActionId))
                {
                    continue;
                }

                string targetId = !string.IsNullOrEmpty(next.TargetObjectId)
                    ? next.TargetObjectId
                    : (next.TargetRegion ?? string.Empty);

                var request = new ActionRequest(next.ActionId, npcId, targetId, "npc_autonomy", Time.time);
                scheduler.EnqueueRequest(request);
                Debug.Log($"[NpcAutonomyDispatch] {npcId} dispatched {next.ActionId} -> {targetId}");
            }
        }
    }
}
