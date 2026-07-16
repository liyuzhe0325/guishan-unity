using System;
using System.IO;
using UnityEngine;

namespace Guishan.Execution.StateSync
{
    [Serializable]
    public class StateSyncConfig
    {
        public float DesyncThreshold = 1.0f;          // 距离偏差阈值
        public float DesyncDurationThreshold = 0.5f;  // 偏差持续秒数阈值
        public float CorrectionSmoothTime = 0.4f;     // 平滑校正时间
    }

    /// <summary>
    /// 失步检测器
    /// 每帧比对投影 Cache 位置与实际 Unity 物理位置，偏差超阈值并超时后指示失步
    /// </summary>
    public class DesyncDetector
    {
        private readonly string configPath = Path.Combine(Application.dataPath, "Configs/StateSyncConfig.json");

        public StateSyncConfig Config { get; private set; } = new StateSyncConfig();

        // 记录偏差持续时间
        private float desyncTimer = 0f;

        public DesyncDetector()
        {
            LoadConfig();
        }

        public bool DetectDesync(Vector2 cachePos, Vector2 unityPos, float deltaTime)
        {
            float dist = Vector2.Distance(cachePos, unityPos);

            if (dist > Config.DesyncThreshold)
            {
                desyncTimer += deltaTime;
                if (desyncTimer >= Config.DesyncDurationThreshold)
                {
                    return true; // 判定失步
                }
            }
            else
            {
                desyncTimer = 0f; // 重置
            }

            return false;
        }

        public void ResetTimer()
        {
            desyncTimer = 0f;
        }

        private void LoadConfig()
        {
            try
            {
                if (File.Exists(configPath))
                {
                    string json = File.ReadAllText(configPath);
                    var loaded = JsonUtility.FromJson<StateSyncConfig>(json);
                    if (loaded != null)
                    {
                        Config = loaded;
                    }
                }
            }
            catch
            {
                // 若读取失败使用代码默认参数
                Config = new StateSyncConfig();
            }
        }
    }
}
