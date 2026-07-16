using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

namespace Guishan.Execution
{
    [Serializable]
    public class ActionStats
    {
        public int SuccessCount;
        public int FailCount;
        public float Confidence = 1.0f;
    }

    [Serializable]
    public class NpcConfidenceData
    {
        // 由于 Dict 不能直接 Json 序列化，我们用辅助结构
        public string NpcId;
        public List<string> ActionKeys = new List<string>();
        public List<ActionStats> ActionValues = new List<ActionStats>();
    }

    [Serializable]
    public class GlobalConfidenceWrapper
    {
        public List<NpcConfidenceData> NpcList = new List<NpcConfidenceData>();
    }

    /// <summary>
    /// NPC 动作执行信心值管理器 (经验学习器)
    /// 跨轮回持久化信心状态数据以支持经验遗存
    /// </summary>
    public class ActionConfidence
    {
        private static string SavePath => Path.Combine(Application.dataPath, "_Project/Data/ActionConfidence.json");

        // npcId -> actionId -> stats
        private readonly Dictionary<string, Dictionary<string, ActionStats>> data = new Dictionary<string, Dictionary<string, ActionStats>>();

        public ActionConfidence()
        {
            LoadFromJson();
        }

        public float GetConfidence(string npcId, string actionId)
        {
            if (data.TryGetValue(npcId, out var npcData))
            {
                if (npcData.TryGetValue(actionId, out var stats))
                {
                    return stats.Confidence;
                }
            }
            return 1.0f; // 默认信心值
        }

        public void RecordOutcome(string npcId, string actionId, bool success)
        {
            if (!data.TryGetValue(npcId, out var npcData))
            {
                npcData = new Dictionary<string, ActionStats>();
                data[npcId] = npcData;
            }

            if (!npcData.TryGetValue(actionId, out var stats))
            {
                stats = new ActionStats();
                npcData[actionId] = stats;
            }

            if (success)
            {
                stats.SuccessCount++;
                stats.Confidence = Mathf.Min(1.50f, stats.Confidence * 1.05f); // 成功信心强化 1.05 倍，最高 1.5
            }
            else
            {
                stats.FailCount++;
                stats.Confidence = Mathf.Max(0.50f, stats.Confidence * 0.92f); // 失败信心折损 0.92 倍，最低 0.5
            }

            SaveToJson();
        }

        public void Clear()
        {
            data.Clear();
            SaveToJson();
        }

        private void SaveToJson()
        {
            try
            {
                var wrapper = new GlobalConfidenceWrapper();
                foreach (var npcKvp in data)
                {
                    var npcData = new NpcConfidenceData { NpcId = npcKvp.Key };
                    foreach (var actionKvp in npcKvp.Value)
                    {
                        npcData.ActionKeys.Add(actionKvp.Key);
                        npcData.ActionValues.Add(actionKvp.Value);
                    }
                    wrapper.NpcList.Add(npcData);
                }

                string dir = Path.GetDirectoryName(SavePath);
                if (!Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                string json = JsonUtility.ToJson(wrapper, true);
                File.WriteAllText(SavePath, json);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[ActionConfidence] 序列化失败: {ex.Message}");
            }
        }

        private void LoadFromJson()
        {
            try
            {
                if (!File.Exists(SavePath)) return;

                string json = File.ReadAllText(SavePath);
                var wrapper = JsonUtility.FromJson<GlobalConfidenceWrapper>(json);
                if (wrapper == null) return;

                data.Clear();
                foreach (var npcData in wrapper.NpcList)
                {
                    var npcDict = new Dictionary<string, ActionStats>();
                    for (int i = 0; i < npcData.ActionKeys.Count; i++)
                    {
                        npcDict[npcData.ActionKeys[i]] = npcData.ActionValues[i];
                    }
                    data[npcData.NpcId] = npcDict;
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[ActionConfidence] 反序列化失败: {ex.Message}");
            }
        }
    }
}
