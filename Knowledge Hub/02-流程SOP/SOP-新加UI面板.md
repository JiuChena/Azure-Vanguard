---
tags: [project, sop, ui, panel]
created: 2026-10-14
updated: 2026-12-19
---

# SOP-新加UI面板

> 从零接入一个新 UI 面板。开工、验收与提交走 [[02-流程SOP/SOP-功能开发与交付]]。
> 机制背景：[[03-框架/UI框架-UISystem]]；现有面板清单：[[04-模块/UI-面板总览]]；代码模板：[[06-模板/模板-UI-MVC三件套]]；接线脚本模板：[[06-模板/模板-AgentScripts]]。
> 样板先例：CharacterListPanel（最完整的"从预制体到面板"案例）、CultivatePanel（最复杂，七页）。

## 前置知识

1. [[06-模板/模板-UI-MVC三件套]] —— View/Model/Control 代码骨架与检查单
2. [[04-模块/UI-面板总览]] §面板共性运作流程
3. [[_规范/项目规范#动态列表接入细则]]、[[03-框架/对象池-ObjectsPool]]

## 流程总览

| # | 步骤 | 分工 | 产出 |
|---|---|---|---|
| 1 | 前置拍板 | 📐 | 面板定位单（层级/入口/数据源） |
| 2 | 预制体结构探查 | 🤖 | 节点路径表（交用户核对口径） |
| 3 | 写 View | 🤖 | View 分区脚本 ×N |
| 4 | 写 Model + Control | 🤖 | Model + Control（PanelBase 子类） |
| 5 | 预制体接线与回读 | 🤖 | 面板与独立 Item 的序列化引用 |
| 6 | 注册 | 🤖（预制体出图 🖐） | Addressables 条目 + UIPath + 入口按钮 |
| 7 | 验收与交付 | 🤖 | 逐项证据及远端提交 |

## 步骤 1：前置拍板（📐）

开工前从需求、现有入口和框架确认四项内容，结果写进面板文档。涉及未定设计时单独确认。

| 项 | 问题 | 参考 |
|---|---|---|
| UILayer | Bot/Mid/Top/System 哪层？ | [[03-框架/UI框架-UISystem]] |
| 入口 | 谁打开它？（按钮在哪个面板/场景常驻？） | UIPath 常量表 |
| 数据源 | 读哪个管理器/表？订阅哪些事件刷新？ | [[01-项目总览/快捷查询地图]] |
| 刷新时机 | 打开时拉一次 or 事件跟随 or 每帧？ | 共性流程第 2 条 |

## 步骤 2：预制体结构探查（🤖）

**Agent 自己递归查预制体，不问用户要结构**。两种手段：

1. **直接读 .prefab YAML**（首选，零 Unity 依赖）：
   - 预制体在 `Assets/Prefabs/UI/`（或用户指定路径）
   - `grep -n "m_Name:" <prefab>.yaml` 列节点名；Transform 的 `m_Father`/`m_Children` fileID 链重建层级
   - 组件类型：`m_Script: {guid: ...}` 反查——用 `grep -rn <guid> Assets/ --include="*.meta"` 找到脚本名；UGUI 内置组件（Image/Button/TMP_Text…）按 class id 识别（114=MonoBehaviour，另见 YAML 头部 `!u!` 标记）
   - 产出**节点路径表**：`节点全路径 → 组件 → 用途推测`（如 `Root/Bot/MenuBar/students → Button + Image → 菜单入口`）
2. **UnityCLI 探针脚本**（结构复杂/YAML 拿不准时）：AgentScripts 写 `Probe<面板名>.cs`，递归 `transform` 树 dump 路径+组件清单（先例：`AgentScripts/ProbeCultivateItemPrefab.cs`、`ProbeDisplayViewWiring.cs`）

以预制体层级和组件引用确认接线。新增 ScrollView 或调整已有面板时，逐个检查内容区的 Item 数量来源，按步骤 5 拆分动态条目。

## 步骤 3：写 View（🤖）

照 [[06-模板/模板-UI-MVC三件套]] View 骨架：

- 按功能分区拆 View（每区一个类），不把整个面板塞一个 View
- 字段 = `[SerializeField]` 节点引用（Text/TMP/Button/Image/Transform…），**public 只读属性暴露**
- **View 不含逻辑**；Set 方法只写文本/显隐/填充
- 挂点：View 组件挂在对应分区根节点（先例：`HomePanel_MenuBar` 挂 Bot/MenuBar 节点）
- **using 清单按命名空间全量过**（UnityEngine.UI / TMPro / UnityEngine.U2D…漏一个 CS0246 泵一轮编译）

## 步骤 4：写 Model + Control（🤖）

- **Model**（`Module/<面板名>Model.cs`）：持有展示数据，由对应管理器或正式配置表供数。
- **Control**（`Control/<面板名>.cs`）：继承 `PanelBase`，声明各 View 字段 + 需要的资源引用（avatarAtlas 等）
- `Awake` 调 `EventInit`，`Start` 调 `ComponentInit`。`Bind` 可能由 `OpenPanel` 回调在 `Start` 前调用，先记录参数并在初始化后消费。
- 对照 [[04-模块/UI-面板总览]] 核对事件、异步、动态列表、作用域、Bind 和文案。

## 步骤 5：预制体接线与回读（🤖）

1. 在预制体上接好 View、Control 和组件引用。Codex 修改以原生补丁记录为准，UnityCLI 用于查看、导入和验证。
2. 把数量随数据变化、可复用的重复条目单独存为 Item 预制体，引用填到面板相应字段。从面板预制体删除占位实例，内容区保留原有布局与 ScrollRect 引用。
3. 由面板或 Lua 模块声明独立池名，用 `ObjectsPool.Instance.Get(poolName, prefab, content, worldPositionStays: false)` 挂到目标容器。刷新、删除和关闭时清绑定，按同一池名 `Put`。面板销毁时调用 `Clear(poolName)`。共用预制体的面板分别命名，预热按 [[03-框架/对象池-ObjectsPool]] 接入。已有 `TMP_Dropdown` 的内部模板按控件要求保留。
4. 导入后回读 Prefab，逐项核对字段和子节点。确认动态内容区为空、独立模板可解析，打开时能从正常入口生成列表。使用 `GearBar.RegisterReback` 接入返回行为。

## 步骤 6：注册（🤖 + 🖐 出图）

- **Addressables**：预制体入组 `Prefab-UI-Panels-Normal`（或面板图集所在组），地址 = 面板名（`AgentScripts` 建 AddressableAssetEntry，先例 SetupConfigTablesAddressables 的组操作模式）
- **UIPath**：`Business/UI/UIPath/UIPath.cs` 加常量
- **入口按钮**：上游面板 `EventInit` 绑 `OpenPanel<T>(UIPath.X, layer, index, callback)`，显式声明大层级和层内索引（0–999）。
- **根组件**：面板预制体根节点带 `Canvas`（开启 `Override Sorting`）、`CanvasScaler` 和 `GraphicRaycaster`，无交互面板可禁用 Raycaster。
- **Prewarm**（如需常驻）：在 `Assets/Configurations/Preload/PoolPrewarm.asset` 中添加条目。
- 图标/美术：**一律 🖐 用户操作**，🤖 出需求表（命名/规格/组），见 [[02-流程SOP/SOP-新加角色]] 步骤 5 模式

## 步骤 7：验收与交付（🤖）

1. 验证编译与 Prefab 导入。Play Mode 从实际入口验证打开、显示、返回、动态列表和资源释放。
2. 更新 [[04-模块/UI-面板总览]]、受影响的面板文档和日志。玩家可见变化的证据放 `production/qa/evidence/`。
3. 从头核对 [[_规范/项目规范]]、[[_规范/项目检验清单]]，留逐项结果。通过后走 [[02-流程SOP/SOP-功能开发与交付]] 的提交、推送与远端确认。

## 常见坑（动工前扫一眼）

| 坑 | 出处 |
|---|---|
| 漏 using（UI/U2D/Addressables 父命名空间） | [[08-踩坑与排查/UnityCLI工作流]] |
| 池化 Get 后 scale 108 倍放大 | [[08-踩坑与排查/池化与UI]] |
| 串图/串数据（异步回包竞态） | 同上 |
| Canvas renderMode 序列化值不可信（代码强设） | 同上 |
| SerializedProperty arraySize 扩容复制尾元素 | [[08-踩坑与排查/序列化与存档]] |
| OpenPanel 重名吞回调 / callback 同帧触发 | [[03-框架/UI框架-UISystem]] |
| 下拉模板项接音效同帧双响 | [[08-踩坑与排查/池化与UI]] |

## 版本记录

- **v1（2026-10-14）**：首版，自 CharacterListPanel/CultivatePanel/HomePanel 接入全过程提炼。
