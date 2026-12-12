---
tags: [project, framework, ui, uisystem]
created: 2026-10-14
updated: 2026-12-05
---

# UI 框架（UISystem）

代码位置：`Assets/Scripts/CSharp/Core/Gear/UISystem/`——`PanelManager.cs` / `PanelBase.cs` / `UILayer.cs`。业务面板的 MVC 写法见 [[06-模板/模板-UI-MVC三件套]] 与 [[02-流程SOP/SOP-新加UI面板]]；现有面板清单见 [[04-模块/UI-面板总览]]。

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

面板 Control 层继承 `PanelBase`。子类惯用初始化三件：`ComponentInit`（缓存组件）/ `EventInit`（注册事件与按钮）/ `Bind`（接数据）。

关键行为与坑：

- **PanelBase 无 onClose 钩子**——反注册事件/释放资源用 `OnDestroy` + base 释放 ResourceScope（HomePanel/CombatReadinessPanel 先例）
- **`OpenPanel` 的 callback 在 `DisplayPanel()` 后同帧触发**——不能当"动画播完"用；等动画用 `AddDisplayFinishedListener` 模式（PreloadPanel 先例）
- **`OpenPanel` 重名去重会吞回调**——面板可能已开，回调不执行。已开时先 `PanelManager.GetPanel<T>()` 探测、直接 `Bind(...)` 补挂，未开才 `OpenPanel`（CharacterListPanel→CultivatePanel 先例）

## PanelManager 常用 API

| API | 说明 |
|---|---|
| `OpenPanel<T>(UIPath.XXX, UILayer.XXX, index, callback, rebackPanel)` | 加载并打开，设置 Canvas 排序；可选返回目标传已打开的面板实例 |
| `GetPanel<T>()` | 探测已开面板 |
| `PanelDisplay<T>()` | 显示面板 |
| `ClosePanel` | 关闭（退出动画 + CloseDelay 延迟销毁） |

## Panel Navigation

- Pass `rebackPanel: this` when opening a child panel. `PanelBase.Reback()` returns to the existing instance without recreating it or resetting its state. When the target is omitted or has closed, it uses the currently open `HomePanel`. A self-target or missing fallback does nothing.
- Bind return buttons with `GearBar.RegisterReback(Reback)`. Override `Reback()` for internal navigation: `CombatSelectPanel` returns from the stage list to its combat menu before returning to the lobby. `FormationPanel` returns directly to the original stage list.
- ESC 按 Canvas 的实际排序选择最前方可接收 ESC 的面板，不依赖层级挂点或打开历史。`Reback` 不调整 Canvas 排序。被动 HUD 通过 `ReceivesEscape` 退出 ESC 路由；加载遮罩以空操作的 `Reback()` 消费 ESC。
- `ClosePanel` and `CloseAllPanels` never navigate. Bulk close skips resident panels and pending opens.

## 按钮与开关反馈

- `ButtonExpand` 和 `ToggleExpand` 挂在对应的原生控件上。拖入非 Legacy 的 `.anim`：按钮为 `Normal / Hover / Pressed`，开关为 `Selected / Unselected / Pressed`。`Pressed` 在鼠标左键按下时立即播放，松开确认点击不重播；键盘或手柄提交也会触发。旧 `Press` 引用兼容保留。按下动画播完恢复当前状态；若对应常态未配置，按下动画应自行收尾。
- `ToggleGroup` 让旧项取消选中时，旧项立即播放 `Unselected`，不等待未结束的 `Pressed`。`Unselected` 片段应显式还原 `Selected` 改动的底图、颜色等属性；未写入的属性不会由该片段还原。
- 扩展在 `Start` 自动取得同物体的控件，将原生 `Transition` 设为 `None`，并补齐缺失的 Animator，不需要 Animator Controller。`ToggleExpand` 配齐选中与未选中片段时接管勾选图；未配齐则保留原生勾选图的状态显示。
- `Audio Clip` 配在扩展本身，默认使用既有点击音效。已有预制体的持久化回调迁到了扩展，运行时不重复播放；角色列表排序下拉框的音效由 `CharacterListPanel` 自己播放，不新增下拉框扩展。
- 控件的运行时监听在 `Start` 中注册一次。未配持久化回调的按钮用 `onClick` 运行时监听；复用控件只用 `RemoveListener` 移除自己的业务回调。`Toggle.SetIsOnWithoutNotify` 后需要同步动画时，调用 `ToggleExpand.RefreshState()`。

## 游戏内加载过渡

- 需要遮挡画面的游戏内加载统一复用系统层 `LoadingPanel`；开机引导仍用 `PreloadPanel`。
- 调用入口是 `LoadingPanel.TrySubmitAsync(new LoadingPanel.Request(load, recover, onRevealed))`。返回值只表示**请求是否被接收**。入口通过 `PanelManager` 打开面板，再在打开回调中把请求直接交给实例；不经过 `EventCenter`，同时只受理一次过渡。
- `load` 是尚未执行的 `Func<Task<bool>>`，可包含切场景、加载资源或其他需要在遮挡下执行的业务步骤。开场播完才执行，执行期间循环播放 `Loading_Loop`；最终以任务的 `bool` 决定成败，不为各步骤发完成事件。
- 成功时播放 `Loading_Exit`，播完才执行可选的 `onRevealed`。失败或抛异常时，先在遮挡下等待可选的 `recover`，再收场，不执行成功回调。目标场景和失败退路由调用方负责，不写进面板。

## 生命周期要点

- 面板经 Addressables 加载预制体实例化，**资源作用域随面板关闭整批释放**（scope 一律调用方自备，面板传自己的 scope）
- 池化单元格的面板：关闭时格子回池而不是随面板销毁（见 [[03-框架/对象池-ObjectsPool]]）
- 事件注册/反注册必须成对：`EventInit` 注册 ↔ `OnDestroy` 反注册

## 关联

- [[04-模块/UI-面板总览]] —— 现有面板与共性运作流程
- [[02-流程SOP/SOP-新加UI面板]] —— 新面板七步流程
- [[08-踩坑与排查/池化与UI]] —— Canvas renderMode 解码异常等 UI 坑
