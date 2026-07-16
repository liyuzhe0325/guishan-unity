using System;
using System.Collections.Generic;
using UnityEngine;
using Guishan.Shared;

namespace Guishan.Brain.Causality
{
    public class CausalEventListener
    {
        private static CausalEventListener _instance;
        public static CausalEventListener Instance => _instance ?? (_instance = new CausalEventListener());

        private List<SubscriptionConfig> _subscriptions = new List<SubscriptionConfig>();

        // 优化：双层哈希索引，加快过滤速度
        private Dictionary<string, List<SubscriptionConfig>> _typeIndex = new Dictionary<string, List<SubscriptionConfig>>(StringComparer.OrdinalIgnoreCase);
        private Dictionary<string, List<SubscriptionConfig>> _tagIndex = new Dictionary<string, List<SubscriptionConfig>>(StringComparer.OrdinalIgnoreCase);

        private bool _isSubscribed = false;

        public void Initialize(List<SubscriptionConfig> configs)
        {
            _subscriptions = configs ?? new List<SubscriptionConfig>();
            RebuildIndexes();
            StartListening();
        }

        private void RebuildIndexes()
        {
            _typeIndex.Clear();
            _tagIndex.Clear();

            foreach (var sub in _subscriptions)
            {
                if (string.IsNullOrEmpty(sub.event_type)) continue;

                // 1. 注册 EventType 索引
                if (!_typeIndex.ContainsKey(sub.event_type))
                {
                    _typeIndex[sub.event_type] = new List<SubscriptionConfig>();
                }
                _typeIndex[sub.event_type].Add(sub);

                // 2. 注册 Tag 反向索引
                if (sub.target_tag_filter != null)
                {
                    foreach (var tag in sub.target_tag_filter)
                    {
                        if (string.IsNullOrEmpty(tag)) continue;
                        if (!_tagIndex.ContainsKey(tag))
                        {
                            _tagIndex[tag] = new List<SubscriptionConfig>();
                        }
                        _tagIndex[tag].Add(sub);
                    }
                }
            }
        }

        public void StartListening()
        {
            if (_isSubscribed) return;
            EventHub.Instance.Subscribe("*", OnEventDispatched);
            _isSubscribed = true;
        }

        public void StopListening()
        {
            if (!_isSubscribed) return;
            // 理论上 EventHub 如果有 Unsubscribe 可以注销，由于 EventHub 极简，只供生命周期挂载
            _isSubscribed = false;
        }

        private void OnEventDispatched(GameEvent evt)
        {
            if (evt == null) return;

            // 1. 获取匹配事件类型的订阅
            List<SubscriptionConfig> candidates = new List<SubscriptionConfig>();
            if (_typeIndex.TryGetValue(evt.EventType, out var matchedTypes))
            {
                candidates.AddRange(matchedTypes);
            }

            // 支持通配符 "*" 类型的监听
            if (_typeIndex.TryGetValue("*", out var wildcardMatched))
            {
                candidates.AddRange(wildcardMatched);
            }

            if (candidates.Count == 0) return;

            // 2. 按优先级排序评估
            candidates.Sort((a, b) => b.priority.CompareTo(a.priority));

            List<string> chainsToTrigger = new List<string>();

            foreach (var sub in candidates)
            {
                // 3. 来源过滤校验 (source_filter)
                if (!string.IsNullOrEmpty(sub.source_filter))
                {
                    string source = evt.GetParam("source", "");
                    if (!string.Equals(source, sub.source_filter, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                }

                // 4. 目标类型过滤校验 (target_type_filter)
                if (!string.IsNullOrEmpty(sub.target_type_filter))
                {
                    string targetType = evt.GetParam("target_type", "");
                    if (!string.Equals(targetType, sub.target_type_filter, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                }

                // 5. 目标标签过滤校验 (target_tag_filter)
                if (sub.target_tag_filter != null && sub.target_tag_filter.Count > 0)
                {
                    string tagsStr = evt.GetParam("target_tags", ""); // 预设格式 "cat,black,interactable"
                    bool tagMatched = false;
                    foreach (var tag in sub.target_tag_filter)
                    {
                        if (tagsStr.Contains(tag))
                        {
                            tagMatched = true;
                            break;
                        }
                    }
                    if (!tagMatched) continue;
                }

                // 通过所有前置粗滤，提取关联的因果链 ID
                if (sub.chain_ids != null)
                {
                    foreach (var chainId in sub.chain_ids)
                    {
                        if (!chainsToTrigger.Contains(chainId))
                        {
                            chainsToTrigger.Add(chainId);
                        }
                    }
                }
            }

            // 6. 将候选链提交给条件匹配器进行细筛
            foreach (var chainId in chainsToTrigger)
            {
                CausalitySystemManager.Instance.ProcessCausalChain(chainId, evt);
            }
        }
    }
}
