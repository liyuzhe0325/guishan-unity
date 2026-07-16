using System.Collections.Generic;
using Guishan.Brain.Narrative.Core;

namespace Guishan.Brain.Narrative.Config
{
    // 见 BeatManager 模块头（③ 叙事 · 节拍配置库）
    public static class NarrativeLibrary
    {
        private static readonly Dictionary<string, BeatDefinition> beatMap = new Dictionary<string, BeatDefinition>();

        // 🌟 倒排索引：时间/位置条件签名到 Beat ID 映射，实现 O(1) 匹配过滤
        private static readonly Dictionary<string, List<string>> signatureIndex = new Dictionary<string, List<string>>();

        public static void Initialize(List<BeatDefinition> definitions)
        {
            beatMap.Clear();
            signatureIndex.Clear();

            foreach (var def in definitions)
            {
                beatMap[def.BeatId] = def;

                // 注册条件签名索引
                if (def.TriggerConditionSignatures != null)
                {
                    foreach (var sig in def.TriggerConditionSignatures)
                    {
                        if (!signatureIndex.ContainsKey(sig))
                        {
                            signatureIndex[sig] = new List<string>();
                        }
                        signatureIndex[sig].Add(def.BeatId);
                    }
                }
            }
        }

        public static BeatDefinition GetBeat(string beatId)
        {
            return beatMap.TryGetValue(beatId, out var def) ? def : null;
        }

        public static List<string> GetBeatsBySignature(string signature)
        {
            return signatureIndex.TryGetValue(signature, out var list) ? list : new List<string>();
        }

        public static IEnumerable<BeatDefinition> GetAllBeats()
        {
            return beatMap.Values;
        }
    }
}
