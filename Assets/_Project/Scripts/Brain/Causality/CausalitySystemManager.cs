using System;
using System.Collections.Generic;
using UnityEngine;
using Guishan.Shared;

namespace Guishan.Brain.Causality
{
    // =============================================================================
    // 模块定位：脑 / 规则⑤ 因果导演
    // 职责：挂载因果链配置与监听；Initialize 只装配置就绪，≠每帧都在触发剧情。
    // 关联：GameBootstrap.InitializeCausality → CausalitySystemManager → CausalEventListener / 链执行。
    // 扩展：新蝴蝶效应用 Subscription/Chain 配置登记，勿在 View 里硬编码剧情跳转。
    // 红线：Initialize≠日常必触发；正式世界后果仍须经批准写箱路径，禁止 View 直改图。
    // 文档：ARCHITECTURE_MAP.md（规则⑤）
    // =============================================================================
    public class CausalitySystemManager : MonoBehaviour
    {
        private static CausalitySystemManager _instance;
        public static CausalitySystemManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    var go = new GameObject("CausalitySystemManager");
                    _instance = go.AddComponent<CausalitySystemManager>();
                    DontDestroyOnLoad(go);
                }
                return _instance;
            }
        }

        private Dictionary<string, CausalChainConfig> _chains = new Dictionary<string, CausalChainConfig>(StringComparer.OrdinalIgnoreCase);

        public void Initialize()
        {
            LoadDefaultConfigs();
            Debug.Log("[因果导演系统] 规则⑤因果蝴蝶效应管理器挂载并运行就绪。");
        }

        private void LoadDefaultConfigs()
        {
            _chains.Clear();

            // 1. 初始化预设的 Subscription 订阅规则
            var defaultSubs = new List<SubscriptionConfig>
            {
                new SubscriptionConfig
                {
                    subscription_id = "sub_kill_cat",
                    event_type = "Kill",
                    target_tag_filter = new List<string> { "cat", "black" },
                    source_filter = "player",
                    priority = 5,
                    chain_ids = new List<string> { "cat_death_chain" }
                }
            };
            CausalEventListener.Instance.Initialize(defaultSubs);

            // 2. 初始化预设的因果链模板：猫之死
            // 条件: world.seal_strength < 50
            // 动作 1: 扣减封印强度-10 (立即，前提是当前强度 > 10)
            // 动作 2: 5秒后生成 shadow_boss，并抛出衍生事件
            var catDeathChain = new CausalChainConfig
            {
                chain_id = "cat_death_chain",
                name = "猫之死",
                description = "当玩家击杀黑猫且封印强度低于50时触发封印削弱和影怪入侵",
                priority = 5,
                cooldown = 0f,
                trigger_conditions = "world.seal_strength < 50",
                responses = new List<CausalResponse>
                {
                    new CausalResponse
                    {
                        order = 1,
                        action = "update_entity_property",
                        target = "world_state",
                        paramsList = new List<CausalParamPair>
                        {
                            new CausalParamPair { key = "property", strValue = "seal_strength" },
                            new CausalParamPair { key = "change", numValue = -10f }
                        },
                        delay = 0f,
                        pre_condition = "world.seal_strength > 10",
                        on_pre_condition_fail = "skip",
                        description = "封印强度-10"
                    },
                    new CausalResponse
                    {
                        order = 2,
                        action = "spawn_entity",
                        target = "boss_shadow",
                        paramsList = new List<CausalParamPair>
                        {
                            new CausalParamPair { key = "template_id", strValue = "template_boss" }
                        },
                        delay = 5f,
                        description = "生成影子怪物"
                    },
                    new CausalResponse
                    {
                        order = 3,
                        action = "trigger_event",
                        target = "boss_shadow",
                        paramsList = new List<CausalParamPair>
                        {
                            new CausalParamPair { key = "event_type", strValue = "ShadowInvasion" }
                        },
                        delay = 5f,
                        description = "触发衍生入侵事件"
                    }
                }
            };

            RegisterCausalChain(catDeathChain);
        }

        public void RegisterCausalChain(CausalChainConfig chain)
        {
            if (chain == null || string.IsNullOrEmpty(chain.chain_id)) return;
            _chains[chain.chain_id] = chain;
        }

        public CausalChainConfig GetCausalChain(string chainId)
        {
            _chains.TryGetValue(chainId, out var chain);
            return chain;
        }

        public void ProcessCausalChain(string chainId, GameEvent triggerEvent)
        {
            var chain = GetCausalChain(chainId);
            if (chain == null) return;

            // 1. 进行只读条件评估判定
            string rejectReason;
            bool matched = CausalConditionMatcher.Instance.EvaluateChainConditions(chain, triggerEvent, out rejectReason);

            if (matched)
            {
                // 2. 通过匹配，正式调用执行器驱动响应链
                CausalChainExecutor.Instance.ExecuteChain(chain, triggerEvent);
            }
            else
            {
                // 3. 拒绝评估，交由追踪器记入拒绝报告
                string markerId = triggerEvent != null && triggerEvent.Parameters.ContainsKey("marker_id")
                    ? triggerEvent.Parameters["marker_id"].ToString()
                    : "M-SYSTEM";
                CausalTraceTracker.Instance.RecordTrace(chainId, markerId, 0, "Aborted", rejectReason);
            }
        }

        public void ResetAll()
        {
            CausalEventListener.Instance.StopListening();
            CausalChainExecutor.Instance.ResetAll();
            CausalTraceTracker.Instance.ClearHistory();
            LoadDefaultConfigs();
        }
    }
}
