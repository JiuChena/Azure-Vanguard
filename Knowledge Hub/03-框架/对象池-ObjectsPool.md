---
tags: [project, framework, objectpool]
created: 2026-10-14
updated: 2026-12-19
---

# 对象池（IPoolable）

代码位于 `Assets/Scripts/CSharp/Core/Gear/ObjectPool/Poolable.cs`。每个面板、交互搜索器和战斗会话持有自己的池。同一个模板可以由多个使用方分别持有，例如培养面板和战斗详情各自持有 `Pool<CHTagView>`。

## 取还与资源归属

1. 业务组件可继承 `Poolable<T>`，或直接实现 `IPoolable`。池激活实例后执行 `OnRent`，在回收前执行 `OnReturn`。仅负责表现的 Unity 组件也可直接放入池。
2. 使用方通过 `pool.Rent(template, parent)` 借出，刷新时解绑后调用 `pool.Return(item)`。按实例核对归属，同一实例重复归还或归还到其他池时直接忽略。
3. 通过 `pool.LoadAsync(address)` 获取的模板句柄由池的资源组持有。同池的并发准备共享一次申请。直接引用的模板随面板或战斗配置保活。
4. 使用方结束生命周期时调用 `pool.Dispose()`，停用并销毁活跃和空闲实例，清除定时回收，然后归还池自己申请的句柄。面板应在 `base.OnDestroy()` 前清池。在途请求完成时若池的资源组已关闭，`AssetGroupService` 会归还该次申请。
5. `ReturnAfter` 按缩放时间登记回收，由使用方调用 `Tick` 推进。手动归还会取消当前借用的倒计时。子弹与命中特效在所属战斗结束时清理。

启动预热由 `PoolPrewarm.asset` 声明，`IPoolPrewarm` 创建可跨启动场景的空闲实例。面板通过条目类型的 `CreatePool(template)` 领取匹配的预热池，随后自行销毁。

动态列表的容器、预制体和异步回包约定见 [[_规范/项目规范#动态列表接入细则]]。

> 详见 [[08-踩坑与排查/池化与UI]]。

## 关联

- 实战先例：[[04-模块/UI-面板总览]]（CharacterListPanel 池化刷新节）
- [[03-框架/UI框架-UISystem]] —— 面板关闭与格子回池
