# ☯️ 《归山：清河村》天道五行物理设计与自监督调优法典

欢迎来到清河村。本文件是项目级 AI 行为与设计规范（Workspace Customizations）。任何在本窗口或新窗口启动的 Antigravity AI 助手，均必须严格遵守以下法则。

---

## 🎯 1. 核心因果与物理计算规范
本项目的物理交互引擎必须严格遵守 **接收端与发射器解耦规范 (DEC-020 / DEC-019)**：
1. **实体即发射器**：雷击、火源、金属等节点只广播自身属性（如 `heat_source=25f`、`conductive_factor`），禁止遍历其他实体进行伤害结算。
2. **规则即接收端**：地温传导规则（`Rule_EnvironmentPhysics`）被动接收地块内的火源温度；NPC 生理代谢规则（`Rule_NPCMetabolism`）被动捕获地温并结算受冻、雨淋 HP 扣减；NPC 心智决策层根据体感温度主动寻找火源或房屋避寒。

---

## ⚙️ 2. 本地大模型沙盒自监督调优系统
清河村引入了**“防主观臆断”的双盲对照蒙特卡洛测试机制**。

*   **隔离仿真沙盒**：大模型的一切场景构造和物理调优，必须先在隔离沙盒内运行，不得直接污染 C# 游戏源码。
*   **工具链运行指令**：
    *   **DSL 场景仿真与 50 轮对照组编译器**：
        `python C:\Users\34663\.gemini\antigravity\brain\5a80af18-f5f1-4aba-98bc-e069c3bda6ae\scratch\meta_command_runner.py`
    *   **大模型自监督调优与纠错飞轮**：
        `python C:\Users\34663\.gemini\antigravity\brain\5a80af18-f5f1-4aba-98bc-e069c3bda6ae\scratch\meta_llm_bridge.py`

---

## 🧠 3. 本地大模型持久化技能与教训库 (llm_memories.json)
大模型在仿真过程中获得的经验会被持久化积累，防止在同一个坑里摔倒两次。
*   **记忆库路径**：
    [llm_memories.json](file:///C:/Users/34663/.gemini/antigravity/brain/5a80af18-f5f1-4aba-98bc-e069c3bda6ae/scratch/llm_memories.json)
*   **核心法则**：
    *   JSON 语法安全：禁止在场景 JSON 中使用 `//` 或 `#` 行内注释。
    *   人物地脉对齐：每一个 character (村民) 必须有 `loc_id` 属性，且必须关联 locations 列表中定义过的地块 id。
    *   大模型在每次调用前，都会自动读取并合并该文件中的 rules 和 lessons，作为前置记忆。
