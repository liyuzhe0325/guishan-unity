# 《归山：清河村》· Unity 工程

中式修仙 + 克苏鲁异化的村庄模拟。本仓库是**正式 Unity C# 运行时**（窗 / 脑 / 箱）。

设计文档、任务板与飞轮验证：[`guishan-docs`](https://github.com/liyuzhe0325/guishan-docs)

---

## 运行时结构

```text
Assets/_Project/Scripts/
  View/        窗 — 输入、GameObject、UI、Dirty Pull 表现
  Brain/       脑 — 天道规则 ①–⑪（含规划、因果、配置、SceneSeed）
  Box/         箱 — WorldGraph、WorldChange、校验探针
  Execution/   执行层 — BrainGate、原子动作进程、配方
  Shared/      共享 DTO（GameEvent、GameTime 等）
  Editor/      编辑器工具
```

主链路（简化）：

```text
InputSignal → UpwardTranslator → GameEvent
  → RuleEngine → WorldChange → WorldGraph.ApplyChange
  → Dirty Pull → WorldViewSync / EntityView
```

---

## 环境

| 项 | 版本 / 说明 |
| --- | --- |
| Unity | **6000.5.2f1**（Unity 6） |
| 渲染 | URP 17 |
| 主要代码 | `Assets/_Project/Scripts/` |
| 种子 / 基线 | `Assets/_Project/Seeds/` |

克隆后用 Unity Hub 打开本目录；首次导入会生成本地 `Library/`（已 gitignore，约数 GB）。

```bash
git clone https://github.com/liyuzhe0325/guishan-unity.git
```

---

## 硬红线

- **勿改**未批准的公共 DTO：`GraphNode` / `GraphEdge` / `WorldChange` / `GameEvent` / `GameTime` / Goal / `GameSignal` 等
- **禁止**发明 `WorldChange.Payload`、`ChangeType.RelationMutation`、`can_*`
- 能力标签用 `tag_*`；世界写入走 `WorldGraph.ApplyChange` 或已批准事务路径
- View **不写**箱；表现只读图 + Dirty Pull

契约与架构权威在文档仓：[`ARCHITECTURE_MAP.md`](https://github.com/liyuzhe0325/guishan-docs/blob/master/ARCHITECTURE_MAP.md) · [`CONTRACT_SHORT.md`](https://github.com/liyuzhe0325/guishan-docs/blob/master/CONTRACT_SHORT.md)

---

## 仓库边界

| 仓库 | 内容 |
| --- | --- |
| **本仓 `guishan-unity`** | Unity 工程、运行时 C#、场景与种子 |
| [`guishan-docs`](https://github.com/liyuzhe0325/guishan-docs) | 设计文档、任务卡、ADR、飞轮脚本 |

已忽略：`Library/`、`Temp/`、`Logs/`、`UserSettings/` 等本地缓存。勿把它们提交上来。

---

## 开发提示

- 进度与当前任务以文档仓 [`CURRENT_TASK.md`](https://github.com/liyuzhe0325/guishan-docs/blob/master/CURRENT_TASK.md) 为准
- 新域玩法须先有 Domain Manifest，再开实现卡
- Play 验收与编译绿不是一回事；关门规则见文档仓 `PROGRESS_SYSTEM.md` / `VERIFY_SYSTEM.md`
