---
tags: [project, framework, event]
created: 2026-10-14
updated: 2026-12-19
---

# 事件系统（EventCenter）

代码位置为 `Assets/Scripts/CSharp/Core/Base/EventSystem/EventCenter.cs`。`Business/Dependencies/EventNames.cs` 保留现有的跨模块公共协议。新增业务事件由所属 C# 或 Lua 模块就近声明名字，并与订阅方约定参数。见 [[_规范/项目规范#Lua 热更新与业务 key]]。

## API 与用法

| API | 说明 |
|---|---|
| `Register<T>(事件名, 回调)` | 订阅 |
| `SetEventTrigger<T>(事件名, 参数)` | 发布 |
| `Unregister<T>(事件名, 回调)` | 退订，最后一个监听移除后清除该键 |

C# 支持无参、一参和二参。发布、订阅和退订的参数类型必须一致。Lua 的无参订阅可以直接使用已生成的委托桥，保存同一个函数引用用于退订。

发布时，如果事件名存在但参数数量或类型不匹配，记录事件名、期望签名和实际签名，结束本次派发。没有监听者时直接返回。

同一次广播按注册顺序同步执行监听快照。监听者报错时记录事件名、回调和异常堆栈，并继续通知其他监听者。派发时的注册和退订从下一次发布起生效。快照在监听变更时更新，发布时直接复用。

```lua
local events = CS.Core.Base.EventCenter.Instance
local key = "Activity.Shop.Refresh"
local function refresh() redrawShop() end
events:Register(key, refresh)
events:SetEventTrigger(key)
-- 所属页面退出时退订
events:Unregister(key, refresh)
```

新事件名可随 Lua 更新。若增加新的跨语言委托签名，需要核对 xLua 生成范围和目标平台。不要为单个业务退出调用 `EventDicClear()`，它会清空其他模块的监听。

## 项目惯例与坑

- **注册/退订必须成对**。面板在 `EventInit` 注册，在 `OnDestroy` 反注册。按激活期监听的组件在 `OnEnable` 注册，在 `OnDisable` 反注册。
- 面板刷新链：数据管理器变更即广播（如 `BagUpdated` / `CharacterDataUpdated` / `TrinketUpdated`）→ 面板订阅刷新，**不走轮询**
- 全局广播使用 `EventCenter`。实例内通知可沿用模块已有事件，单次加载任务由 `LoadingPanel.Request` 直接接收。
- 任务条件追踪（未开工）也设计为事件驱动：EventCenter 广播 → 条件计数器

## 关联

- [[04-模块/玩家数据中心]] —— 各存档域的事件名清单
- [[03-框架/UI框架-UISystem]] —— 面板生命周期与反注册时机
