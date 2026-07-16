using System;
using System.IO;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using Guishan.Box;
using Guishan.Shared;

namespace Guishan.Brain
{
    /// <summary>
    /// [天道元脑自检与因果追踪器]
    /// 职责：在开发/测试阶段监控全局图变更，追踪多规则交织的因果树，执行天理一致性审计，并导出可视化报告。
    /// 仅在 UNITY_EDITOR 或测试运行时生效，发布包自动剥离 (DEC-020 遥测层)。
    /// </summary>
    public class MetaBrain : MonoBehaviour
    {
        private static MetaBrain instance;
        public static MetaBrain Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = FindFirstObjectByType<MetaBrain>();
                    if (instance == null)
                    {
                        GameObject go = new GameObject("MetaBrain");
                        instance = go.AddComponent<MetaBrain>();
                        DontDestroyOnLoad(go);
                    }
                }
                return instance;
            }
        }

        private bool isTracking = false;
        private string activeRuleId = null;
        private GameEvent activeEvent = null;

        // 存放每个活跃规则在其执行周期内产生的所有图变更可读日志
        private Dictionary<string, List<string>> shichenRuleChanges = new Dictionary<string, List<string>>();

        // 全局因果故事流水账
        private List<string> timelineLogs = new List<string>();
        // 审计警告记录
        private List<string> auditWarnings = new List<string>();

        private void Awake()
        {
            if (instance == null)
            {
                instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else if (instance != this)
            {
                Destroy(gameObject);
            }
        }

        /// <summary>
        /// 开启遥测追踪
        /// </summary>
        public void BeginTracking()
        {
            isTracking = true;
            activeRuleId = null;
            activeEvent = null;
            shichenRuleChanges.Clear();
            timelineLogs.Clear();
            auditWarnings.Clear();
            timelineLogs.Add("# 🧠 清河村天道物理因果运行审计报告 (开发调试期)\n");
            timelineLogs.Add("> [!IMPORTANT]\n> 本报告由元脑自检系统在测试运行期实时自动生成。用于大模型或策划解读多规则交织效果并进行设计调优。\n");
            Debug.Log("[MetaBrain] 开启因果遥测跟踪管道。");
        }

        /// <summary>
        /// 规则执行上下文入口 (由 RuleEngine 在调用 Execute 前进入)
        /// </summary>
        public void BeginRuleContext(string ruleId, GameEvent triggerEvt)
        {
            if (!isTracking) return;
            activeRuleId = ruleId;
            activeEvent = triggerEvt;
            if (!shichenRuleChanges.ContainsKey(ruleId))
            {
                shichenRuleChanges[ruleId] = new List<string>();
            }
        }

        /// <summary>
        /// 规则执行上下文出口
        /// </summary>
        public void EndRuleContext()
        {
            activeRuleId = null;
            activeEvent = null;
        }

        /// <summary>
        /// 捕获并记录图变更 (由 WorldGraph.ApplyChange 内部被动触发)
        /// </summary>
        public void RecordChange(WorldChange change)
        {
            if (!isTracking || string.IsNullOrEmpty(activeRuleId)) return;

            string readableLog = TranslateChangeToHumanReadable(change);
            if (!string.IsNullOrEmpty(readableLog))
            {
                shichenRuleChanges[activeRuleId].Add(readableLog);
            }
        }

        /// <summary>
        /// 时辰更替结算收尾：将本时辰收集到的规则行为组装并写入时间线大树
        /// </summary>
        public void FinalizeShichenSteps(IReadOnlyWorldGraph graph, GameTime time)
        {
            if (!isTracking) return;

            string weather = graph.NodeExists("world_state") ? graph.GetNode("world_state").GetStringProp("weather", "clear") : "clear";

            StringBuilder sb = new StringBuilder();
            sb.AppendLine($"## ⏱ 时辰流转: {time} (当前天气: 【{weather}】)");

            bool hasAnyChange = false;
            foreach (var kvp in shichenRuleChanges)
            {
                string ruleId = kvp.Key;
                List<string> logs = kvp.Value;

                if (logs.Count > 0)
                {
                    hasAnyChange = true;
                    sb.AppendLine($"*   **[{ruleId}]** 执行结算并引发物理因果链：");
                    foreach (var log in logs)
                    {
                        sb.AppendLine($"    *   {log}");
                    }
                }
            }

            if (!hasAnyChange)
            {
                sb.AppendLine("*   *(此时间段内未发生明显的自然地质物理变化)*");
            }
            sb.AppendLine();

            timelineLogs.Add(sb.ToString());
            shichenRuleChanges.Clear();

            // 顺手执行天理一致性审计
            AuditGraph(graph);
        }

        /// <summary>
        /// 停止遥测并保存报告
        /// </summary>
        public void EndTrackingAndSaveReport(string absolutePath)
        {
            if (!isTracking) return;
            isTracking = false;

            // 注入异常审计汇总
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("## ⚠️ 天理一致性状态审计报告 (Sanity Warnings)");
            if (auditWarnings.Count == 0)
            {
                sb.AppendLine("> [!NOTE]\n> 本次测试未检测到物理数值越界或法则互斥冲突。天理完全一致。");
            }
            else
            {
                sb.AppendLine("> [!WARNING]\n> 检测到天道物理状态异常，请数值/程序策划注意！");
                foreach (var warn in auditWarnings)
                {
                    sb.AppendLine($"*   {warn}");
                }
            }

            timelineLogs.Add(sb.ToString());

            try
            {
                string dir = Path.GetDirectoryName(absolutePath);
                if (!Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                File.WriteAllText(absolutePath, string.Join("\n", timelineLogs), Encoding.UTF8);
                Debug.Log($"[MetaBrain] 天道因果审计报告成功保存至: {absolutePath}");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[MetaBrain] 保存审计报告失败: {ex.Message}");
            }
        }

        // ==========================================
        // 图变更翻译引擎（翻译为大模型/人类极易理解的话）
        // ==========================================
        private string TranslateChangeToHumanReadable(WorldChange change)
        {
            switch (change.Type)
            {
                case ChangeType.ModifyNumericProp:
                    return $"修改了节点 **{change.NodeId}** 的属性 **{change.Key}** = `{change.FloatValue}`";
                case ChangeType.ModifyStringProp:
                    return $"修改了节点 **{change.NodeId}** 的状态/天候 **{change.Key}** = `\"{change.StringValue}\"`";
                case ChangeType.AddTag:
                    return $"为节点 **{change.NodeId}** 挂载了状态/属性标签 `[{change.Tag}]`";
                case ChangeType.RemoveTag:
                    return $"剥离了节点 **{change.NodeId}** 的状态/属性标签 `[{change.Tag}]`";
                case ChangeType.AddNode:
                    return $"在世界图中动态生成了新实体节点 **{change.NodeId}** (类型: {change.NodeType})";
                case ChangeType.RemoveNode:
                    return $"摧毁并删除了世界图中的节点 **{change.NodeId}**";
                case ChangeType.AddEdge:
                    return $"连接了图边 **{change.SourceId}** ──({change.EdgeCategory})──> **{change.TargetId}**";
                case ChangeType.RemoveEdge:
                    return $"断开了图边 **{change.SourceId}** ──({change.EdgeCategory})──> **{change.TargetId}**";
            }
            return null;
        }

        // ==========================================
        // 天理一致性审计器 (防越界/防互斥冲突)
        // ==========================================
        private void AuditGraph(IReadOnlyWorldGraph graph)
        {
            // 1. 冰火共存互斥审计
            List<GraphNode> fireNodes = graph.QueryNodesByTag("fire");
            foreach (var fNode in fireNodes)
            {
                if (fNode.HasTag("frozen"))
                {
                    auditWarnings.Add($"[冰火互斥冲突] 实体 **{fNode.Id}** 同时挂载了 [fire] 和 [frozen] 标签！这在自然物理上不可能，必定是计算发生了 Bug！");
                }
            }

            // 2. 湿度与温度越界审计
            List<GraphNode> locations = graph.QueryNodesByTag("location");
            foreach (var loc in locations)
            {
                float moisture = loc.GetNumericProp("moisture", 50f);
                if (moisture < 0f || moisture > 100f)
                {
                    auditWarnings.Add($"[水力越界警告] 地块 **{loc.Id}** 的土壤湿度处于非法值: `{moisture}` (期望区间为 [0, 100])。");
                }

                float temp = loc.GetNumericProp("temperature", 15f);
                if (temp < -273.15f || temp > 2000f)
                {
                    auditWarnings.Add($"[热力异常警告] 地块 **{loc.Id}** 的温度发生极度异常: `{temp}℃` (已超出正常物理限度)。");
                }
            }

            // 3. 生死状态审计
            List<GraphNode> characters = graph.QueryNodesByTag("character");
            foreach (var ch in characters)
            {
                bool isDead = ch.HasTag("dead");
                float hp = ch.GetNumericProp("hp", 100f);
                if (isDead && hp > 0f)
                {
                    auditWarnings.Add($"[生死逻辑冲突] 角色 **{ch.Id}** 挂载了 [dead] 死亡标签，但其生命值却依然为 `{hp}`！");
                }
            }
        }
    }
}
