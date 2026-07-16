using System;
using System.IO;
using UnityEngine;

namespace Guishan.Brain.Translation
{
    // =============================================================================
    // 模块定位：脑 / 规则④ 语义转译桥（正身）
    // 职责：加载上下行映射配置；Upward 把 InputSignal→GameEvent，Downward 把意图→动作语义。
    // 关联：Bootstrap.InitializeTranslation → SemanticTranslationManager → Upward/Downward；点击链旁路经 EventDispatcher。
    // 扩展：新输入/事件类型加映射 JSON，不直写箱；玩家点击写图仍走 PlayerCommandRouter，不经本桥下行。
    // 红线：④是桥不是执行机；禁止把 Execution/Scheduler 当④全文；禁止 View 经本模块 ApplyChange。
    // 文档：ARCHITECTURE_MAP §3 · brain-rule-entry-directory §1 ④
    // =============================================================================
    public class SemanticTranslationManager : MonoBehaviour
    {
        private static SemanticTranslationManager instance;
        public static SemanticTranslationManager Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = FindFirstObjectByType<SemanticTranslationManager>();
                    if (instance == null)
                    {
                        GameObject go = new GameObject("SemanticTranslationManager");
                        instance = go.AddComponent<SemanticTranslationManager>();
                        DontDestroyOnLoad(go);
                    }
                }
                return instance;
            }
        }

        public UpwardTranslator Upward { get; } = new UpwardTranslator();
        public DownwardTranslator Downward { get; } = new DownwardTranslator();

        private string semanticMappingsPath;
        private string actionMappingsPath;

        private void Awake()
        {
            if (instance == null)
            {
                instance = this;
                DontDestroyOnLoad(gameObject);
                InitializePaths();
                LoadAllConfigurations();
            }
            else if (instance != this)
            {
                Destroy(gameObject);
            }
        }

        private void InitializePaths()
        {
            // 支持 Unity StreamingAssets 目录
            semanticMappingsPath = Path.Combine(Application.streamingAssetsPath, "Configs/SemanticMappings.json");
            actionMappingsPath = Path.Combine(Application.streamingAssetsPath, "Configs/ActionMappings.json");
        }

        public void LoadAllConfigurations()
        {
            // 1. 加载上行语义映射
            string semanticJson = GetDefaultSemanticMappingsJson();
            if (File.Exists(semanticMappingsPath))
            {
                try
                {
                    semanticJson = File.ReadAllText(semanticMappingsPath);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[SemanticTranslationManager] Failed to read semantic mappings file: {ex.Message}. Fallback to default.");
                }
            }

            try
            {
                var semanticWrapper = JsonUtility.FromJson<SemanticMappingsWrapper>(semanticJson);
                Upward.LoadMappings(semanticWrapper.mappings);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SemanticTranslationManager] Failed to parse Semantic Mappings: {ex.Message}");
            }

            // 2. 加载下行指令映射
            string actionJson = GetDefaultActionMappingsJson();
            if (File.Exists(actionMappingsPath))
            {
                try
                {
                    actionJson = File.ReadAllText(actionMappingsPath);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[SemanticTranslationManager] Failed to read action mappings file: {ex.Message}. Fallback to default.");
                }
            }

            try
            {
                var actionWrapper = JsonUtility.FromJson<ActionMappingsWrapper>(actionJson);
                Downward.LoadMappings(actionWrapper.commands);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SemanticTranslationManager] Failed to parse Action Mappings: {ex.Message}");
            }
        }

        public void ResetAll()
        {
            ContextPool.Instance.Reset();
            Upward.LoadMappings(null);

            if (EventDispatcher.Instance != null)
            {
                EventDispatcher.Instance.Reset();
            }

            LoadAllConfigurations();
        }

        private string GetDefaultSemanticMappingsJson()
        {
            return @"{
              ""mappings"": [
                {
                  ""mapping_id"": ""map_attack_basic"",
                  ""signal_type"": ""key_press"",
                  ""signal_key"": ""J"",
                  ""context_filter"": """",
                  ""event_type"": ""Attack"",
                  ""target_template"": ""current_focus"",
                  ""default_confidence"": 1.0
                },
                {
                  ""mapping_id"": ""map_interact_well"",
                  ""signal_type"": ""key_press"",
                  ""signal_key"": ""E"",
                  ""context_filter"": ""player.region == 'village_well' && nearest_entity.tags.contains('well')"",
                  ""event_type"": ""Interact"",
                  ""target_template"": ""nearest_entity"",
                  ""default_confidence"": 0.9
                }
              ]
            }";
        }

        private string GetDefaultActionMappingsJson()
        {
            return @"{
              ""commands"": [
                {
                  ""command_type"": ""SitDown"",
                  ""strategies"": [
                    {
                      ""condition"": ""target.tags.contains('chair')"",
                      ""actions"": [
                        { ""type"": ""Move"", ""min_distance"": 0.2 },
                        { ""type"": ""Interact"", ""paramsList"": [{ ""key"": ""anim_trigger"", ""strValue"": ""sit_on_chair"" }] }
                      ]
                    },
                    {
                      ""condition"": ""target.tags.contains('stone')"",
                      ""actions"": [
                        { ""type"": ""Move"", ""min_distance"": 0.5 },
                        { ""type"": ""Interact"", ""paramsList"": [{ ""key"": ""anim_trigger"", ""strValue"": ""sit_on_ground"" }] }
                      ]
                    }
                  ],
                  ""default_actions"": [
                    { ""type"": ""Interact"", ""paramsList"": [{ ""key"": ""anim_trigger"", ""strValue"": ""sit_default"" }] }
                  ]
                }
              ]
            }";
        }
    }
}
