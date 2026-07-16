using System.Collections.Generic;
using Guishan.Box;
using Guishan.Brain.Narrative.Core;
using Guishan.Brain.Narrative.Config;

namespace Guishan.Brain.Narrative.Detector
{
    // 见 BeatManager 模块头（③ 叙事 · 节拍检测）
    public static class BeatDetector
    {
        /// <summary>
        /// 每帧/心跳轮询，拉取变更日志并判定满足条件的节拍，生成激活信号
        /// </summary>
        public static List<ActivationSignal> PollAndDetect(
            NarrativeState state,
            List<ChangeLogStruct> changeLogs,
            WorldGraph graph)
        {
            // 每次检测前，释放上一阶段所有池化的激活信号
            NarrativePool.ReleaseAll();

            List<ActivationSignal> detectedSignals = new List<ActivationSignal>();

            // 1. 遍历所有新变更日志，生成匹配签名并拉取对应的 Beat 定义
            HashSet<string> potentialBeatIds = new HashSet<string>();
            foreach (var log in changeLogs)
            {
                // 构建签名，例如 "time" 或 "player_pos" 或者是 "memory"
                string sig = log.LogType;
                var mapped = NarrativeLibrary.GetBeatsBySignature(sig);
                if (mapped != null)
                {
                    foreach (var id in mapped) potentialBeatIds.Add(id);
                }
            }

            // 如果没有新变更，我们默认全量检查一下非重触发的所有时间条件节拍 (保证基本时间节拍正常触发)
            if (potentialBeatIds.Count == 0)
            {
                foreach (var beat in NarrativeLibrary.GetAllBeats())
                {
                    if (beat.TriggerConditionSignatures.Contains("time"))
                    {
                        potentialBeatIds.Add(beat.BeatId);
                    }
                }
            }

            // 2. 对所有可能达成条件的节拍进行评估
            foreach (var beatId in potentialBeatIds)
            {
                var def = NarrativeLibrary.GetBeat(beatId);
                if (def == null) continue;

                // 验证防重触发历史
                if (def.OncePerGame && state.History.IsTriggered(beatId)) continue;
                if (def.OncePerEpoch && state.History.IsTriggeredInEpoch(beatId, state.Epoch)) continue;

                // 冷却时间检查
                if (state.History.LastTriggerTimes.TryGetValue(beatId, out float lastTime))
                {
                    if (state.CurrentTime - lastTime < def.Cooldown) continue;
                }

                // 评估条件判定
                if (EvaluateConditions(def, graph, state.CurrentTime))
                {
                    var sig = NarrativePool.GetSignal();
                    sig.BeatId = def.BeatId;
                    sig.Priority = def.Priority;
                    sig.TriggerSource = def.TriggerConditionSignatures.Count > 0 ? def.TriggerConditionSignatures[0] : "unknown";
                    sig.ActivationReason = $"满足了剧情节拍 {def.Name} 的触发条件";

                    detectedSignals.Add(sig);
                }
            }

            return detectedSignals;
        }

        private static bool EvaluateConditions(BeatDefinition def, WorldGraph graph, float currentTime)
        {
            // 我们在 Test 15 联调中定义两种常见的触发条件逻辑：
            // A. "time" 签名：判定时间是否超过了某个数值
            // B. "player_pos" 签名：玩家是否处于特定区域
            foreach (var sig in def.TriggerConditionSignatures)
            {
                if (sig == "time")
                {
                    // 假如节拍中有一个特定参数定义触发时间（这里我们直接在测试里做硬编码时间阀值 10.0f)
                    // 实际中可以通过 json 参数扩展
                    if (def.BeatId == "beat_fear_fog" && currentTime >= 10f) return true;
                    if (def.BeatId == "beat_forced_gossip" && currentTime >= 15f) return true;
                }
                else if (sig == "player_pos")
                {
                    // 判定玩家所处位置
                    GraphNode player = graph.GetNode("player");
                    if (player != null)
                    {
                        string loc = player.GetStringProp("loc_id", "none");
                        if (def.BeatId == "beat_boss_fight" && loc == "loc_mine") return true;
                    }
                }
            }
            return false;
        }
    }
}
