---
tags: [home, project]
created: 2026-06-20
updated: 2026-12-12
---

# HOME — Azure Vanguard 知识库

Unity 客户端开发知识库：**项目文档区（01~09）+ 学习区（10）**。维护规则见 [[_规范/知识库总规范]]。

## 开工与交付入口

1. 先读 [[_规范/项目规范]] 和 [[_规范/项目检验清单]]，确认框架用法及验收口径。
2. 走 [[02-流程SOP/SOP-功能开发与交付]]。按 [[01-项目总览/快捷查询地图]] 定位功能代码，再查对应的模块、专项 SOP 和模板。
3. 每块功能完工，按两份清单从头到尾逐条审查。验收通过后按功能提交、推送并确认远端。

## 📂 项目文档区

| 大类 | 内容 | 入口 |
|---|---|---|
| 01-项目总览 | 快捷查询地图、系统路线图、工具与环境（UnityCLI/编译验证/分工） | [[01-项目总览/快捷查询地图]] |
| 02-流程SOP | 功能开发与交付；角色、物品、UI、状态机、配置表专项流程 | [[02-流程SOP/SOP-功能开发与交付]] |
| 03-框架 | CoreFramework 基建：UISystem、AddressableManager、ObjectsPool、EventCenter、BinaryDataManager、DataTable、BehaviorEditor、其他基建 | [[03-框架/框架总览]] |
| 04-模块 | UI 面板（总览+CultivatePanel+HomePanel）、玩家数据中心、物品背包货币、角色养成、饰品、GAS-能力与状态机 + 战斗/任务/活动/SDK/服务端骨架 | [[04-模块/UI-面板总览]] |
| 05-玩法设计 | 玩法规则、设计挂账 | [[05-玩法设计/玩法规则]] |
| 06-模板 | UI-MVC三件套、配置表行类、GAS能力、BHSM状态、AgentScripts、存档POCO | [[06-模板/模板-UI-MVC三件套]] |
| 07-更新日志 | 日志索引（关键词检索）、按月分卷、归档（2026-06~10 旧 journal） | [[07-更新日志/日志索引]] |
| 08-踩坑与排查 | SpriteAtlas、Addressables、池化与UI、序列化与存档、UnityCLI | [[08-踩坑与排查/UnityCLI工作流]] |
| 09-决策记录 | 技术选型与结构决策 | [[09-决策记录/决策记录]] |

## 📚 学习区（10-学习区）

面试学习笔记，英文命名沿用。结构模板与标签系统见 [[_规范/知识库总规范]]。

| 子目录 | 笔记 |
|---|---|
| 语言与基础 | csharp-fundamentals、cpp-comparison、lua-hotfix、operating-systems |
| Unity专题 | unity-core、unity-rendering、unity-physics、unity-animation、performance-optimization、common-issues |
| 计算机基础 | memory-gc、data-structures-algorithms、networking、databases、computer-graphics |
| 架构与算法 | design-patterns |
| 项目面经 | project-miniature-garden、interview-behavioral、language-interview-summary、unity-interview-summary、external-resources |
| 面试冲刺 | quiz-answers、quiz-review-tracker、module-template、interview-question-template |

## 📐 规范

- [[_规范/项目规范]] —— 开发边界、已有框架用法、动态 Item、资源生命周期和提交规则。
- [[_规范/项目检验清单]] —— 完工后的逐项审查、实际验证、证据及不通过的处理。
- [[_规范/知识库总规范]] —— 目录归属、命名、写作标准（弱智 AI 标准）、更新规则
- [[_规范/日志规范]] —— 日志六字段格式、1000 行分卷、关键词索引强制

## 知识库外的项目资料

| 位置 | 用途 |
|---|---|
| [仓库入口](<../AGENTS.md>) | 本项目的开工与验收入口。Claude 和 Gemini 配置指向同一套规范。 |
| `docs/engine-reference/` | 本地工作区的 Unity 版本、API 差异及插件参考。项目实际调用方式见 03/04。 |
| `production/session-state/` | 会话进度与接续线索。验收结果以当次证据为准。 |
| `production/qa/evidence/` | 测试报告和截图。相关批次从 [[07-更新日志/日志索引]] 定位。 |
