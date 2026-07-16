using System;
using System.Collections.Generic;
using UnityEngine;
using Guishan.Shared;

namespace Guishan.Brain.Causality
{
    public class CausalChainExecutor : MonoBehaviour
    {
        private static CausalChainExecutor _instance;
        public static CausalChainExecutor Instance
        {
            get
            {
                if (_instance == null)
                {
                    var go = new GameObject("CausalChainExecutor");
                    _instance = go.AddComponent<CausalChainExecutor>();
                    DontDestroyOnLoad(go);
                }
                return _instance;
            }
        }

        // 延迟执行任务的数据节点
        public class DelayedAction : IComparable<DelayedAction>
        {
            public string ChainId;
            public string MarkerId;
            public int ResponseOrder;
            public float ScheduledTime;
            public CausalResponse ResponseData;
            public ExecutionContext Context;

            public int CompareTo(DelayedAction other)
            {
                if (other == null) return 1;
                return ScheduledTime.CompareTo(other.ScheduledTime);
            }
        }

        // 极简高性能最小二叉堆
        private class MinHeap
        {
            private List<DelayedAction> _elements = new List<DelayedAction>();

            public int Count => _elements.Count;

            public void Push(DelayedAction item)
            {
                _elements.Add(item);
                SiftUp(_elements.Count - 1);
            }

            public DelayedAction Pop()
            {
                if (_elements.Count == 0) return null;
                DelayedAction root = _elements[0];
                int lastIdx = _elements.Count - 1;
                _elements[0] = _elements[lastIdx];
                _elements.RemoveAt(lastIdx);
                if (_elements.Count > 0)
                {
                    SiftDown(0);
                }
                return root;
            }

            public DelayedAction Peek()
            {
                if (_elements.Count == 0) return null;
                return _elements[0];
            }

            public void Clear()
            {
                _elements.Clear();
            }

            private void SiftUp(int index)
            {
                while (index > 0)
                {
                    int parentIdx = (index - 1) / 2;
                    if (_elements[index].CompareTo(_elements[parentIdx]) >= 0) break;
                    Swap(index, parentIdx);
                    index = parentIdx;
                }
            }

            private void SiftDown(int index)
            {
                int lastIdx = _elements.Count - 1;
                while (true)
                {
                    int leftChild = index * 2 + 1;
                    int rightChild = index * 2 + 2;
                    int smallest = index;

                    if (leftChild <= lastIdx && _elements[leftChild].CompareTo(_elements[smallest]) < 0)
                    {
                        smallest = leftChild;
                    }
                    if (rightChild <= lastIdx && _elements[rightChild].CompareTo(_elements[smallest]) < 0)
                    {
                        smallest = rightChild;
                    }

                    if (smallest == index) break;

                    Swap(index, smallest);
                    index = smallest;
                }
            }

            private void Swap(int i, int j)
            {
                var temp = _elements[i];
                _elements[i] = _elements[j];
                _elements[j] = temp;
            }
        }

        private MinHeap _delayedQueue = new MinHeap();

        // 对象池：复用上下文与变量，零 GC 开销
        private Stack<ExecutionContext> _contextPool = new Stack<ExecutionContext>();

        public ExecutionContext GetContext(string chainId, string markerId)
        {
            ExecutionContext ctx = _contextPool.Count > 0 ? _contextPool.Pop() : new ExecutionContext();
            ctx.ChainId = chainId;
            ctx.MarkerId = markerId;
            ctx.Variables.Clear();
            return ctx;
        }

        public void ReleaseContext(ExecutionContext ctx)
        {
            if (ctx == null) return;
            _contextPool.Push(ctx);
        }

        public void ExecuteChain(CausalChainConfig chain, GameEvent triggerEvent)
        {
            if (chain == null || chain.responses == null) return;

            string markerId = triggerEvent != null && triggerEvent.Parameters.ContainsKey("marker_id")
                ? triggerEvent.Parameters["marker_id"].ToString()
                : "M-SYSTEM-" + Guid.NewGuid().ToString().Substring(0, 8);

            // 1. 创建池化上下文
            ExecutionContext ctx = GetContext(chain.chain_id, markerId);

            // 2. 复制事件参数进入上下文变量中，便于响应解析
            if (triggerEvent != null)
            {
                ctx.Variables["trigger_target"] = triggerEvent.TargetId;
                ctx.Variables["trigger_source"] = triggerEvent.GetParam("source", "");
            }

            // 3. 排序所有响应动作并逐步投入执行
            var sortedResponses = new List<CausalResponse>(chain.responses);
            sortedResponses.Sort((a, b) => a.order.CompareTo(b.order));

            foreach (var resp in sortedResponses)
            {
                if (resp.delay > 0f)
                {
                    // 投入最小二叉堆延迟执行，零每帧轮询开销
                    _delayedQueue.Push(new DelayedAction
                    {
                        ChainId = chain.chain_id,
                        MarkerId = markerId,
                        ResponseOrder = resp.order,
                        ScheduledTime = Time.time + resp.delay,
                        ResponseData = resp,
                        Context = ctx
                    });
                }
                else
                {
                    // 立即执行
                    bool cont = ExecuteResponseImmediate(resp, ctx, triggerEvent);
                    if (!cont)
                    {
                        break; // 触发了终止连
                    }
                }
            }
        }

        private bool ExecuteResponseImmediate(CausalResponse resp, ExecutionContext ctx, GameEvent triggerEvent)
        {
            // 1. 前置条件匹配评估 (pre_condition)
            if (!string.IsNullOrEmpty(resp.pre_condition))
            {
                string rejectReason;
                // 利用替换逻辑将 pre_condition 注入上下文变量值
                string expr = resp.pre_condition;
                if (expr.Contains("{trigger_target}") && ctx.Variables.TryGetValue("trigger_target", out var targetVal))
                {
                    expr = expr.Replace("{trigger_target}", targetVal);
                }

                bool conditionPassed = CausalConditionMatcher.Instance.EvaluateExpression(expr, out rejectReason);
                if (!conditionPassed)
                {
                    if (resp.on_pre_condition_fail == "abort_chain")
                    {
                        CausalTraceTracker.Instance.RecordTrace(ctx.ChainId, ctx.MarkerId, resp.order, "Aborted", $"Precondition fail: {rejectReason}");
                        ReleaseContext(ctx);
                        return false; // 中断后续动作执行
                    }
                    else if (resp.on_pre_condition_fail == "skip")
                    {
                        CausalTraceTracker.Instance.RecordTrace(ctx.ChainId, ctx.MarkerId, resp.order, "Skipped", $"Precondition fail: {rejectReason}");
                        return true; // 跳过当前，继续执行下一个
                    }
                }
            }

            // 2. 效果动作分发应用
            var result = CausalEffectApplier.Instance.ApplyEffect(resp, ctx, triggerEvent);

            // 3. 写入追踪器记录
            string status = result.success ? "Success" : "Failed";
            string log = result.success ? "" : string.Join(";", result.errors);
            CausalTraceTracker.Instance.RecordTrace(ctx.ChainId, ctx.MarkerId, resp.order, status, log);

            return true;
        }

        private void Update()
        {
            float now = Time.time;

            // 每帧只需 O(1) 比对最小堆的堆顶元素即可！彻底避免线性轮询！
            while (_delayedQueue.Count > 0 && _delayedQueue.Peek().ScheduledTime <= now)
            {
                DelayedAction action = _delayedQueue.Pop();
                if (action != null)
                {
                    ExecuteResponseImmediate(action.ResponseData, action.Context, null);
                }
            }
        }

        public void ResetAll()
        {
            _delayedQueue.Clear();
            _contextPool.Clear();
        }
    }

    public class ExecutionContext
    {
        public string ChainId;
        public string MarkerId;
        public Dictionary<string, string> Variables = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    }
}
