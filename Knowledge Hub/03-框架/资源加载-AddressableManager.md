---
tags: [project, framework, addressables, resource]
created: 2026-10-14
updated: 2026-12-19
---

# 资源加载（AssetGroupService）

代码位置：`Assets/Scripts/CSharp/Core/Gear/ResourceSystem/`——`AssetGroupService.cs` / `ResourceScope.cs` / `IconLibrary.cs`。Addressables 1.22.3。

## 原生句柄与资源组
| 接口 | 用法 |
|---|---|
| `AcquireAssetAsync<T>(key, scope)` | 按唯一地址申请。返回加载成功的 `AsyncOperationHandle<T>`，业务从 `handle.Result` 取资源。 |
| `AcquireAssetWithLabelsAsync<T>(key, requiredLabels, scope)` | 按地址和全部标签解析唯一位置。多命中或无命中报错。无标签时走按地址申请。 |
| `scope.TryLoadAssetAsync<T>(key)` | 从同一个管理器申请，直接返回资源对象。组关闭或加载失败时返回空，加载失败记录警告。 |

- 每次申请都从 Addressables 取得一份引用。重复请求的操作复用和引用计数由 Unity 管理。管理器的事件登记仅用于归零通知。
- 由调用方提供拥有这批资源的 `ResourceScope`。调用方用 `Result` 实例化或读取，组用 `Dispose()` 批量归还。两个相等的句柄若来自两次独立申请，组也会归还两次。业务需在组存活期间使用结果，释放统一通过组。
- 发起申请时保留原组。加载失败由申请归还句柄。若加载完成时原组已经关闭，也由申请归还，并抛出 `OperationCanceledException`。重开的同名面板有独立的新组。组归属与业务的绑定状态都需校验，旧 UI 数据不能覆盖已重新绑定的控件。
- 可提前卸下的模型、视频持有各自的资源组，销毁实例或换下视频后关闭对应组。全局 Canvas 和明确需要常驻的资源可加入 `ResourceScope.Persistent`。

## 资源归零通知

- 外部通过 `EventCenter.Instance.Register("资源名_ResReleased", callback)` 注册无参回调，用同名 `Unregister` 退订。管理器监听原生操作的 `Destroyed`，在 Unity 完成操作销毁后发通知。若同名地址对应多个实际操作，等这一名称下剩余操作全部归零才通知。
- 外部也可以订阅精确事件。直接加载的键为 `FullTypeName::地址`。标签定位的键为 `FullTypeName::InternalId`，缺失内部路径时使用地址。调用 `EventNames.ResourceReleased(key)` 生成事件名。对象池由自身的持有者主动清理。
- 这里的归零指原生加载操作销毁。多个资源可以共用 AssetBundle，Unity 按 Bundle 的引用另外决定何时卸载。

## Addressables 1.22.3 API 坑

- `MergeMode` 交集成员叫 **`Intersection`**，没有 `Intersect`（编译期 CS0117）
- `LoadResourceLocationsAsync(IList<object>, MergeMode, Type)` 已 `[Obsolete]`；传 `List<object>` 会精确匹配到它，需 `(IEnumerable)keys` 显式转换绑定现行 `IEnumerable` 重载

## IconLibrary（图标统一通道）

代码位置：`Core/Gear/ResourceSystem/IconLibrary.cs`。

- 单图 Addressables 约定（2026-10-08 拍板，弃图集）：png 按变体入组，地址 = 文件名去扩展
- 面板头像通过 `GetCharacterAvatarAsync` 传入所属资源组。通用图标调用 `GetAsync` 时同样传入资源组。需要常驻缓存的图标可以省略作用域。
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
