---
tags: [project, framework, ui, uisystem]
created: 2026-10-14
updated: 2026-12-13
---

# UI 框架（UISystem）

代码位置：`Assets/Scripts/CSharp/Core/Base/UISystem/`——`PanelManager.cs` / `PanelBase.cs` / `UILayer.cs`。业务面板的 MVC 写法见 [[06-模板/模板-UI-MVC三件套]] 与 [[02-流程SOP/SOP-新加UI面板]]；现有面板清单见 [[04-模块/UI-面板总览]]。

首次访问 `PanelManager.Instance` 前，启动入口要调用 `PanelManager.ConfigureCanvas(address)`。本项目通过 `GameStartup` 注入 `Canvas` 地址。启用旧输入管理器时由框架监听 ESC，仅启用新输入系统的工程由宿主把返回操作接到 `PanelManager.Instance.RebackTopPanel()`。

## UILayer 层级

`UILayer` 枚举（`UILayer.cs`）：

| 层级 | 基值 | 用途 |
|---|---:|---|
| `Bot` | 0 | 背景与主场景 UI |
| `Mid` | 1000 | 常规功能面板 |
| `Top` | 2000 | 弹出层与浮层 |
| `System` | 3000 | 系统提示与全局覆盖 |

面板直接挂在共享 Canvas 下，没有四层物体挂点。面板根节点带 `Canvas`、`CanvasScaler`、`GraphicRaycaster`，根 Canvas 统一负责相机和屏幕适配；无交互面板可禁用自己的 Raycaster。
打开时显式传大层级和 `0–999` 的索引；`sortingOrder = 层级基值 + 索引`，例如 `Mid, 1` 是 `1001`。可能同时打开且需要明确前后关系的面板使用不同索引。

## PanelBase（面板基类）

面板 Control 层继承 `PanelBase`。`Awake` 调 `EventInit` 注册事件与按钮，`Start` 调 `ComponentInit` 初始化组件。调用方可以在打开回调中先 `Bind` 数据。

关键行为与坑：

- `HidePanel` 在关闭流程开头调用，先归还依赖面板资源的 Item。面板销毁时，`OnDestroy` 负责事件注销与兜底，并调用基类清理作用域。
- **`OpenPanel` 的 callback 在 `DisplayPanel()` 后同帧触发**——不能当"动画播完"用；等动画用 `AddDisplayFinishedListener` 模式（PreloadPanel 先例）
- **`OpenPanel` 重名去重会吞回调**——面板可能已开，回调不执行。已开时先 `PanelManager.GetPanel<T>()` 探测、直接 `Bind(...)` 补挂，未开才 `OpenPanel`（CharacterListPanel→CultivatePanel 先例）

## PanelManager 常用 API

首次在主线程访问 `PanelManager.Instance` 时预加载共享 Canvas，并通过 `PublicMono` 注册 ESC 检查。单独计算层级排序值不会创建管理器或场景对象。

项目统一从 `Preload` 启动，由启动场景提供 UI 相机和相机管理器，再进入大厅或战斗流程。

| API | 说明 |
|---|---|
| `OpenPanel<T>(UIPath.XXX, UILayer.XXX, index, callback, rebackPanel)` | 加载并打开，设置 Canvas 排序；可选返回目标传已打开的面板实例 |
| `await OpenPanelAsync<T>(name, layer, index, callback, rebackPanel, cancellation)` | 只等本次打开，完成注册、显示和同步回调后返回实例。重名、已取消、指定返回目标已关闭或加载失败时返回空。 |
| `GetPanel<T>(panelName)` | 探测已开面板 |
| `PanelBase.DisplayPanel()` | 面板打开时由管理器调用，子类可播放入场动画 |
| `ClosePanel` | 播放退出动画，按非缩放时间执行 CloseDelay 延迟销毁 |

## 返回与关闭

- 打开下一级时传 `rebackPanel: this`。若目标在加载期间已关闭，则放弃本次打开。已打开面板执行 `Reback()` 时优先返回原实例，目标缺失时找已打开的 `HomePanel`。没有目标或目标是自身时保持原状。
- 通过 `GearBar.RegisterReback(Reback)` 绑定按钮。`CombatSelectPanel` 覆写 `Reback()`，先从关卡列表退到出击菜单。`FormationPanel` 打开 `TeamEditPanel` 时保持可见，编辑结束回到原编队和页码。
- ESC 按 Canvas 的实际排序选择最前方可接收 ESC 的面板，不依赖层级挂点或打开历史。`Reback` 不调整 Canvas 排序。被动 HUD 通过 `ReceivesEscape` 退出 ESC 路由；加载遮罩以空操作的 `Reback()` 消费 ESC。
- 业务流程只关闭自己拥有的面板，逐个调用 `ClosePanel`。按实例关闭仅针对该实例，按名字关闭还会撤销同名在途请求。每次打开独占一个资源作用域，关后立即重开时，旧请求不会清除新请求。
- `ClosePanel` 不负责导航。关闭流程先执行回调，此时已打开的面板仍在注册表中，资源组仍可用。随后按名称撤销在途请求，并在关闭已打开的实例时移出注册表、调用 `HidePanel`。销毁前等待 `CloseDelay` 指定的非缩放时长，业务 `OnDestroy` 最后调用基类释放资源。打开任务不等待 `Start`、入场动画或异步业务初始化。

## 按钮与开关反馈

- `ButtonExpand` 和 `ToggleExpand` 挂在对应的原生控件上。拖入非 Legacy 的 `.anim`：按钮为 `Normal / Hover / Pressed`，开关为 `Selected / Unselected / Pressed`。`Pressed` 在鼠标左键按下时立即播放，松开确认点击不重播；键盘或手柄提交也会触发。旧 `Press` 引用兼容保留。按下动画播完恢复当前状态；若对应常态未配置，按下动画应自行收尾。
- `ToggleGroup` 让旧项取消选中时，旧项立即播放 `Unselected`，不等待未结束的 `Pressed`。`Unselected` 片段应显式还原 `Selected` 改动的底图、颜色等属性；未写入的属性不会由该片段还原。
- 扩展在 `Start` 自动取得同物体的控件，将原生 `Transition` 设为 `None`，并补齐缺失的 Animator，不需要 Animator Controller。`ToggleExpand` 配齐选中与未选中片段时接管勾选图；未配齐则保留原生勾选图的状态显示。
- `Audio Clip` 配在扩展本身。`ToggleExpand` 只在有效点击或键盘、手柄提交时播放音效。预制体的 `onValueChanged` 不绑定 `PlayAudio`，避免组内另一项取消选中也响一次。状态动画和业务回调仍随状态变化。按钮沿用已有的点击事件，角色列表排序下拉框由 `CharacterListPanel` 自己播放音效。
- 控件的运行时监听在 `Start` 中注册一次。未配持久化回调的按钮用 `onClick` 运行时监听；复用控件只用 `RemoveListener` 移除自己的业务回调。`Toggle.SetIsOnWithoutNotify` 后需要同步动画时，调用 `ToggleExpand.RefreshState()`。

## 游戏内加载过渡

- 需要遮挡画面的游戏内加载统一复用系统层 `LoadingPanel`；开机引导仍用 `PreloadPanel`。
- 调用入口是 `LoadingPanel.TrySubmitAsync(new LoadingPanel.Request(load, recover, onRevealed))`。返回值只表示**请求是否被接收**。它等待本次 `OpenPanelAsync<LoadingPanel>`，把请求直接交给返回的面板实例。同一时间只受理一次过渡，不依赖全局事件或其他面板的加载状态。
- `load` 是尚未执行的 `Func<Task<bool>>`，可包含切场景、加载资源或其他需要在遮挡下执行的业务步骤。开场播完才执行，执行期间循环播放 `Loading_Loop`；最终以任务的 `bool` 决定成败，不为各步骤发完成事件。
- 成功时播放 `Loading_Exit`，播完才执行可选的 `onRevealed`。失败或抛异常时，先在遮挡下等待可选的 `recover`，再收场，不执行成功回调。目标场景和失败退路由调用方负责，不写进面板。

## 生命周期要点

- `PanelManager` 加载面板时创建并注入 `PanelBase.ResourceScope`。面板预制体与常用子资源的原生句柄归该组持有，销毁面板时一起归还。在途请求完成时发现原组已关闭会自行归还。
- 动态列表使用独立 Item 预制体，Content 保留容器和布局。关闭时先解绑并回池，面板销毁时主动清池，再释放作用域。见 [[_规范/项目规范#动态列表接入细则]] 和 [[03-框架/对象池-ObjectsPool]]。
- 事件注册/反注册必须成对：`EventInit` 注册 ↔ `OnDestroy` 反注册

## 关联

- [[04-模块/UI-面板总览]] —— 现有面板与共性运作流程
- [[02-流程SOP/SOP-新加UI面板]] —— 新面板七步流程
- [[08-踩坑与排查/池化与UI]] —— Canvas renderMode 解码异常等 UI 坑
