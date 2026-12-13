---
tags: [project, framework, addressables, resource]
created: 2026-10-14
updated: 2026-12-13
---

# 资源加载（AddressableManager）

代码位置：`Assets/Scripts/CSharp/Core/Gear/ResourceSystem/`——`AddressableManager.cs` / `ResourceScope.cs` / `IconLibrary.cs`。Addressables 1.22.3。

## 核心语义

- Lease/Scope 引用计数；resourceKey = `FullTypeName::key`（同 key 同类型共享缓存条目）
- **scope 一律调用方自备，内部不创建**：不传则 Lease 需手动 Dispose；面板场景传面板自己的 scope 随关闭整批释放；常驻走 `ResourceScope.Persistent`
- 只在当前作用域内使用资源时，调用 `scope.TryLoadAssetAsync<T>(key)` 取得对象。作用域关闭会静默返回空，其他加载失败会记录警告并返回空。更新 UI 前仍要核对条目绑定版本。
- 切换角色模型等需要提前归还资源的地方，直接用下表的 `Acquire` 方法保留租约，传入面板作用域。换下模型时销毁实例并释放该租约，剩余租约随面板销毁统一释放。

## 三类加载 API

| 类别 | API | 语义 |
|------|-----|------|
| 资源地址 | `AcquireAssetAsync<T>(key, scope)` / `AcquirePersistentAssetAsync<T>(key)` | 单 key 加载 |
| 按标签批量 | `AcquireAssetsByLabelsAsync<T>(labels, scope)`（并集）/ `AcquireAssetsByLabelsIntersectAsync<T>(labels, scope)`（交集） | 多标签解析命中地址后逐个走缓存加载，返回 `List<ResourceLease<T>>`，整批注册 scope、也可单个提前释放 |
| 地址+标签 | `AcquireAssetWithLabelsAsync<T>(key, requiredLabels, scope)` | 地址命中的资源必须带全部指定标签（解析用交集），否则抛异常；标签为空退化为按地址加载 |

批量加载先解析位置并释放位置查询句柄。每个位置优先按 `InternalId` 建键，缺失时才用 `PrimaryKey`。直接按地址请求与按标签请求仅在完整资源键相同时共享条目。整批成功后才发放租约，任一项失败则归还整批在途占用。

## 并发、取消与清理

- 每个申请在等待句柄前增加 `PendingAcquires`，在 `finally` 中归还。即使第一个调用方拿到数据后立即归还租约，其他等待者仍能取得有效资源。
- 作用域在等待中已关闭时，创建租约会抛出 `OperationCanceledException`。面板打开流程和图标库分别将本次取消处理为空结果。其他调用方应区分主动取消与真正的资源错误。
- `ReferenceCount` 和 `PendingAcquires` 都为零才释放条目。已加载资源释放时通过 `OnResourceReleased` 通知完整键，[[03-框架/对象池-ObjectsPool]] 据此清理依赖它的业务池。

## Addressables 1.22.3 API 坑

- `MergeMode` 交集成员叫 **`Intersection`**，没有 `Intersect`（编译期 CS0117）
- `LoadResourceLocationsAsync(IList<object>, MergeMode, Type)` 已 `[Obsolete]`；传 `List<object>` 会精确匹配到它，需 `(IEnumerable)keys` 显式转换绑定现行 `IEnumerable` 重载

## IconLibrary（图标统一通道）

代码位置：`Core/Gear/ResourceSystem/IconLibrary.cs`。

- 单图 Addressables 约定（2026-10-08 拍板，弃图集）：png 按变体入组，地址 = 文件名去扩展
- 面板头像使用 `GetCharacterAvatarAsync(IconLibrary.VariantSmall, unitId, ResourceScope)`，通用图标使用 `GetAsync(名, ResourceScope)`。传作用域时各次申请有独立租约，随面板释放。只有需要常驻缓存的图标才省略作用域。
- **池化单元格异步回包必须校验 `cell.unitId` 未改绑（防串图）**

| 图标族 | 命名 | Addressables 组 |
|---|---|---|
| 头像 | `CHAvatar_{Small,Collection,SpecialPopup,PlayerAvatar}_<unitId>` | `Sprite-Character-Avatar-{变体}` |
| 武器 | `CHWeapon_<unitId>` | `Sprite-Character-Weapon-Icon` |
| 饰品 | `Trinket_Icon_<款式>` | `Sprite-ItemIcon-Trinket` |

## UnitConfigLibrary（单位配置库）

代码位置：`Core/Gameplay/GAS/Core/UnitConfigLibrary.cs`。

- `GetAsync(id, scope)` 由传入作用域管理，战斗预加载使用会话作用域。`GetAsync(id)`、`TryGetCached` 和 `PreloadAsync(list)` 使用常驻缓存。按 `CharacterUnitConfig` 子类型加载。
- SO 资产地址 = unitId，组名 **Configuration-UnitConfig**（⚠️ 不是 "UnitConfigs"——2026-10-08 纠正）；模型预制体与 SO **同址不同型**，用标签交集过滤：`AcquireAssetWithLabelsAsync<GameObject>(unitId, ["UI","Non-Combat"])`

## 关联

- [[08-踩坑与排查/Addressables与资源]] —— 编辑态验证死路、组配置坑
- [[02-流程SOP/SOP-数据表流水线]] —— 配置表入组流程
- [[08-踩坑与排查/SpriteAtlas三坑]] —— 图集仍在用的场景（HomePanel 等）
