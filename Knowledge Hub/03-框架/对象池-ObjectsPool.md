---
tags: [project, framework, objectpool]
created: 2026-10-14
updated: 2026-12-13
---

# 对象池（ObjectsPool）

代码位置为 `Assets/Scripts/CSharp/Core/Base/ObjectPool/ObjectsPool.cs`。动态 UI 列表的适用范围见 [[_规范/项目规范#动态列表接入细则]]。

## 池名与资源归属

同一个预制体可以出现在多个面板中。以 `TagItem` 为例，培养面板使用 `CultivatePanel_TagItem`，战斗详情使用 `UnitStatPanel_TagItem`。两个池各有空闲队列，关闭培养面板不会清掉战斗详情的队列。

| 参数 | 由谁提供 | 用途 |
|---|---|---|
| `poolName` | C# 或 Lua 业务模块就近声明 | `Get`、`Put`、`TimerPut`、`Prewarm`、`Clear` 的第一参。新实例以此命名，回收时显式传回原池名。 |
| `prefab` | 创建实例的业务方 | 已加载的预制体。资源加载和释放由业务方管理。 |

同一池名对应一个空闲队列，由调用方约定使用同一种模板。业务方显式调用 `Clear(poolName)` 或 `ClearAll()`。Lua 可以直接新增池名，见 [[_规范/项目规范#Lua 热更新与业务 key]]。

## 定时回收

`TimerPut(poolName, instance, delayTime)` 由对象池持有该次借用的到期时刻。使用缩放时间，暂停时倒计时停止。提前 `Put` 后旧计划失效，再次借用同一个实例从本次登记开始。清池同时取消该池的待回收项。池化子弹和命中特效走这个入口。音源由 `AudioManager` 按实际播放状态回收。普通定时回调见 [[03-框架/其他基建#计时（Timer / TimerEvent）]]。

## 动态 UI 列表用法

- 从独立预制体取用 `ObjectsPool.Instance.Get(poolName, itemPrefab, content, worldPositionStays: false)`。保持局部空间一致，由预制体与布局决定尺度和位置。
- 刷新前从尾向头遍历，或使用实际借出的条目集合。先移除本次业务回调、清绑定 ID 和动态图片，再调用 `ObjectsPool.Instance.Put(poolName, item, worldPositionStays: false)`。
- 需要开局预热时，由 Item 组件实现 `IPoolPrewarm.PrewarmPoolName`，与正式取用时的池名一致。模板和数量配置在 `PoolPrewarm.asset`，由 `PreloaderService` 在开板前执行。
- `Clear(poolName)` 销毁空闲实例和该池等待定时回收的实例。持有普通活跃实例的业务方先归还，再清池，最后释放自己的资源作用域。
- 异步回包检查实例、绑定 ID 或代数和所属面板的状态。重复绑定同一 ID 时需要能区分绑定批次或作用域。回包失效直接丢弃，旧任务不能再归还新绑定的条目。

交互选项也使用 `ObjectsPool`。每个 `InteractSearcher` 用自己的池名借出选项，归还前清除图标、文字和交互事件。搜索器销毁时归还仍在显示的选项，再清掉自己的池。

> 详见 [[08-踩坑与排查/池化与UI]]。

## 关联

- 实战先例：[[04-模块/UI-面板总览]]（CharacterListPanel 池化刷新节）
- [[03-框架/UI框架-UISystem]] —— 面板关闭与格子回池
