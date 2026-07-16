using UnityEngine;
using Guishan.Box;
using Guishan.Brain.Feedback.Core;

namespace Guishan.Brain.Feedback.Updater
{
    /// <summary>
    /// 第5层：信号分发与跨层通知器 (无状态逻辑服务)
    /// 将第4层格式化好的信号路由到记忆层持久化写库、感知层幻觉标记、表现层表情码及叙事节拍器
    /// Hygiene B：受控玩家崩溃告警改天道旁白，见 FeedbackVoice。
    /// </summary>
    public static class OutputDistributor
    {
        public static void DistributeSignals(WorldGraph graph, FeedbackResult result, NPCMindData mind)
        {
            if (graph == null || result == null || mind == null) return;

            // 1. 记忆层持久化写入 (利用 ApplyChange 提交图修改事务)
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = mind.NpcId, Key = "combat_confidence", FloatValue = mind.CombatConfidence });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = mind.NpcId, Key = "gather_confidence", FloatValue = mind.GatherConfidence });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = mind.NpcId, Key = "social_confidence", FloatValue = mind.SocialConfidence });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = mind.NpcId, Key = "move_confidence", FloatValue = mind.MoveConfidence });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = mind.NpcId, Key = "craft_confidence", FloatValue = mind.CraftConfidence });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = mind.NpcId, Key = "world_trust", FloatValue = mind.WorldTrust });

            // 崩溃标记持久化写入图
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = mind.NpcId, Key = "is_cowering", FloatValue = mind.IsCowering ? 1f : 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = mind.NpcId, Key = "is_enemy_to_all", FloatValue = mind.IsEnemyToAll ? 1f : 0f });

            // 2. 只追加的扭曲替代叙事节点写入图 (作为历史叙事流归档)
            if (result.Distorted && !string.IsNullOrEmpty(result.AlternativeNarrative))
            {
                string eventNodeId = $"evt_narrative_{mind.NpcId}_{UnityEngine.Random.Range(100, 999)}";
                graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = eventNodeId, NodeType = "NarrativeEvent", Category = "event" });
                graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = eventNodeId, Key = "narrative", StringValue = result.AlternativeNarrative });

                // 挂载边连接
                graph.ApplyChange(new WorldChange
                {
                    Type = ChangeType.AddEdge,
                    SourceId = mind.NpcId,
                    TargetId = eventNodeId,
                    Relation = "narrated_by",
                    Category = "event"
                });
            }

            // 3. 感知层幻觉标记应用
            if (!string.IsNullOrEmpty(result.HallucinationTargetId) && !string.IsNullOrEmpty(result.HallucinationDescription))
            {
                // 在图数据库中生成 hallucination 错认边 (真实对象ID ──[hallucinated_as]──> 幻觉对象名称)
                string hallucinationNodeId = $"hallu_{mind.NpcId}_{result.HallucinationTargetId}";
                graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = hallucinationNodeId, NodeType = "Hallucination", Category = "perception" });
                graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = hallucinationNodeId, Key = "description", StringValue = result.HallucinationDescription });
                graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = hallucinationNodeId, Key = "duration", FloatValue = result.HallucinationDuration });

                // 挂载边，将 NPC 指向幻觉，幻觉再指向真实实体
                graph.ApplyChange(new WorldChange { Type = ChangeType.AddEdge, SourceId = mind.NpcId, TargetId = hallucinationNodeId, Relation = "has_hallucination", Category = "perception" });
                graph.ApplyChange(new WorldChange { Type = ChangeType.AddEdge, SourceId = hallucinationNodeId, TargetId = result.HallucinationTargetId, Relation = "targets_real", Category = "perception" });

                Debug.LogWarning($"[OutputDistributor] 成功向感知层应用幻觉边：NPC {mind.NpcId} 错认 {result.HallucinationTargetId} 描述为 {result.HallucinationDescription}");
            }

            // 4. 表现层表情情绪码驱动
            if (result.Distorted)
            {
                Debug.Log($"[表现层路由/表情码] NPC {mind.NpcId} 触发表情码: EMOTION_DISTORTED_MADNESS (疯狂扭曲眼神)");
            }
            else
            {
                if (mind.LastEmotionalValence > 0.5f)
                {
                    Debug.Log($"[表现层路由/表情码] NPC {mind.NpcId} 触发表情码: EMOTION_HAPPY_SMILE (欢愉微笑)");
                }
                else if (mind.LastEmotionalValence < -0.5f)
                {
                    Debug.Log($"[表现层路由/表情码] NPC {mind.NpcId} 触发表情码: EMOTION_DEPRESSED_SIGH (沮丧叹息)");
                }
            }

            // 5. 剧情/叙事节拍器特殊通知
            if (result.TriggeredCowering || result.TriggeredEnemyToAll)
            {
                string alertType = result.TriggeredCowering ? "COWERING" : "ENEMY_TO_ALL";
                if (FeedbackVoice.UseHeavenlyDaoNarration(mind.NpcId))
                {
                    // Hygiene B：玩家通道 = 天道旁白（Log），非匿名「心魔主线」LogError
                    Debug.Log($"[天道] 行人 {mind.NpcId} 心智换轨征兆已照见。征候: {alertType}。天道非唯一声部。");
                }
                else
                {
                    Debug.LogError($"[⚠️ 剧情叙事节拍器警报] NPC {mind.NpcId} 发生重大心智危机！状态: {alertType}。剧情节拍器已录入备忘，将触发后续心魔主线任务！");
                }
            }
        }
    }
}
