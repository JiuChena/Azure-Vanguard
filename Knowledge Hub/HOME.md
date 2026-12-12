---
tags: [home, project]
created: 2026-06-20
updated: 2026-10-14
---

# HOME — Azure Vanguard 知识库

Unity 客户端开发知识库：**项目文档区（01~09）+ 学习区（10）**。维护规则见 [[_规范/知识库总规范]]。

## 🚀 接手 AI / 新会话入口路径

1. [[01-项目总览/快捷查询地图]] —— **"哪一大块功能在哪"**：功能 → 代码位置 → 文档 → SOP
2. 到 [[02-流程SOP/SOP-新加角色|02-流程SOP]] 找对应操作流程（新加角色/物品/UI/状态机、配表流水线）
3. 到 03/04 对应篇读系统细节；写代码前看 [[06-模板/模板-UI-MVC三件套|模板]]

## 📂 项目文档区

| 大类 | 内容 | 入口 |
|---|---|---|
| 01-项目总览 | 快捷查询地图、系统路线图、工具与环境（UnityCLI/编译验证/分工） | [[01-项目总览/快捷查询地图]] |
| 02-流程SOP | 新加角色 / 新加物品与配表 / 新加UI面板 / 新加状态机方案 / 数据表流水线 | [[02-流程SOP/SOP-新加角色]] |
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

- [[_规范/知识库总规范]] —— 目录归属、命名、写作标准（弱智 AI 标准）、更新规则
- [[_规范/日志规范]] —— 日志六字段格式、1000 行分卷、关键词索引强制

- [[03-框架/角色成长与效果配置]] — 正式表、当前等级基础快照、纯C#效果生命周期与BE效果ID链；Lua尚未接入。
