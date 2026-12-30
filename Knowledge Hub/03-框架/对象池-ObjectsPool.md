---
tags: [project, framework, objectpool]
created: 2026-10-14
updated: 2026-12-13
---

# 对象池（ObjectsPool）

代码位置为 `Assets/Scripts/CSharp/Core/Gear/ObjectPool/ObjectsPool.cs`。动态 UI 列表的适用范围见 [[_规范/项目规范#动态列表接入细则]]。

## 池名与资源归属

同一个预制体可以出现在多个面板中。以 `TagItem` 为例，培养面板使用 `CultivatePanel_TagItem`，战斗详情使用 `UnitStatPanel_TagItem`。两个池各有空闲队列，关闭培养面板不会清掉战斗详情的队列。

| 参数 | 由谁提供 | 用途 |
|---|---|---|
| `poolName` | C# 或 Lua 业务模块就近声明 | `Get`、`Put`、`TimerPut`、`Prewarm`、`Clear` 的第一参。新实例以此命名，回收时显式传回原池名。 |
| `prefab` 或 `addressableKey` | 创建实例的业务方 | 指定模板。按地址取用时，由该池自己的资源组保活模板。业务结束时调用 `Clear(poolName)`。 |
| `dependencyKey` | 使用已加载模板的业务方 | `Get`、`Prewarm` 或 `Put` 时可绑定。传 `PanelName` 时按 `GameObject` 地址匹配，也可传完整事件键的资源部分。每个池只登记首次声明的依赖。 |

同一池名只对应一种模板和一个资源归属。池名冲突由业务方解决。Lua 可以直接新增名字，见 [[_规范/项目规范#Lua 热更新与业务 key]]。

## 定时回收

`TimerPut(poolName, instance, delayTime)` 由对象池持有该次借用的到期时刻。使用缩放时间，暂停时倒计时停止。提前 `Put` 后旧计划失效，再次借用同一个实例从本次登记开始。清池同时取消该池的待回收项。池化子弹和命中特效走这个入口。独立音源池和特效池也在各自的活跃登记中计时，`GOTimer` 提供普通物体回调。

## 动态 UI 列表用法

- 从独立预制体取用 `ObjectsPool.Instance.Get(poolName, itemPrefab, PanelName, content, worldPositionStays: false)`。保持局部空间一致，由预制体与布局决定尺度和位置。
- 刷新前从尾向头遍历，或使用实际借出的条目集合。先用 `RemoveListener` 拆本次业务回调，清绑定 ID 和动态图片，再调用 `ObjectsPool.Instance.Put(poolName, item, worldPositionStays: false)`。关闭时先归还，再由 `PanelBase.OnDestroy` 释放作用域。
- 需要开局预热时，由 Item 组件实现 `IPoolPrewarm.PrewarmPoolName`，与正式取用时的池名一致。模板和数量配置在 `PoolPrewarm.asset`，由 `PreloaderService` 在开板前执行。首次领取时绑定所属面板依赖。
- `Clear(poolName)` 清理空闲队列和该池的延迟回收项，再关闭模板资源组。在途加载完成后看到原组已关闭，会归还自己的句柄。借用方负责在所属资源释放前归还活跃实例。
- 绑定依赖的池订阅 `完整资源键_ResReleased`。Unity 确认关联操作的引用归零并销毁后，匹配的池通过现有 `Clear` 兜底清理。手动清池和自动清池都会退订本池回调。
- 异步回包检查实例、绑定 ID 或代数和所属面板的状态。重复绑定同一 ID 时需要能区分绑定批次或作用域。回包失效直接丢弃，旧任务不能再归还新绑定的条目。

交互选项也使用 `ObjectsPool`。每个 `InteractSearcher` 用自己的池名借出选项，归还前清除图标、文字和交互事件。搜索器销毁时归还仍在显示的选项，再清掉自己的池。

> 详见 [[08-踩坑与排查/池化与UI]]。

## 关联

- 实战先例：[[04-模块/UI-面板总览]]（CharacterListPanel 池化刷新节）
- [[03-框架/UI框架-UISystem]] —— 面板关闭与格子回池
