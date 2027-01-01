---
tags: [project, framework, addressables, resource]
created: 2026-10-14
updated: 2026-12-19
---

# 资源加载（AssetGroupService）

代码位置：`Assets/Scripts/CSharp/Core/Gear/ResourceSystem/`——`AssetGroupService.cs` / `ResourceScope.cs`。Addressables 1.22.3。

## 原生句柄与资源组
| 接口 | 用法 |
|---|---|
| `AcquireAssetAsync<T>(key, scope)` | 按唯一地址申请。返回加载成功的 `AsyncOperationHandle<T>`，业务从 `handle.Result` 取资源。 |
| `AcquireAssetWithLabelsAsync<T>(key, requiredLabels, scope)` | 按地址和全部标签解析唯一位置。多命中或无命中报错。无标签时走按地址申请。 |
| `scope.TryLoadAssetAsync<T>(key)` | 从同一个管理器申请，直接返回资源对象。组关闭或加载失败时返回空，加载失败记录警告。 |

- 每次申请都从 Addressables 取得一份引用。重复请求的操作复用和引用计数由 Unity 管理。对象池由业务显式清理，资源组释放不发事件。
- 由调用方提供拥有这批资源的 `ResourceScope`。调用方用 `Result` 实例化或读取，组用 `Dispose()` 批量归还。两个相等的句柄若来自两次独立申请，组也会归还两次。业务需在组存活期间使用结果，释放统一通过组。
- 发起申请时保留原组。加载失败由申请归还句柄。若加载完成时原组已经关闭，也由申请归还，并抛出 `OperationCanceledException`。重开的同名面板有独立的新组。组归属与业务的绑定状态都需校验，旧 UI 数据不能覆盖已重新绑定的控件。
- 可提前卸下的模型、视频持有各自的资源组，销毁实例或换下视频后关闭对应组。全局 Canvas 和明确需要常驻的资源可加入 `ResourceScope.Persistent`。

## Addressables 1.22.3 API 坑

- `MergeMode` 交集成员叫 **`Intersection`**，没有 `Intersect`（编译期 CS0117）
- `LoadResourceLocationsAsync(IList<object>, MergeMode, Type)` 已 `[Obsolete]`；传 `List<object>` 会精确匹配到它，需 `(IEnumerable)keys` 显式转换绑定现行 `IEnumerable` 重载

## 面板图标

- 业务决定图片地址和变体。PNG 按文件名入组，图片与子资源同名。面板调用 `LoadSpriteAsync(name)`，由当前面板的 `ResourceScope.TryLoadAssetAsync<Sprite>` 申请 `名[名]`。
- 同一个面板复用相同名称的在途任务与成功结果。失败后再次请求会重试。两个面板各自独立申请和归还，面板销毁时清理缓存。普通资源组的独立申请语义不变。
- 图集用面板组加载。通过 `GetAtlasSprite(atlas, name)` 借用本面板的切片。池化条目归还时清空图片绑定，切片由面板销毁，原图集交资源组释放。
- 赋图前核对当前实例与绑定版本。战斗详情在换人时先清空头像、技能、效果及标签，敌人隐藏头像。血条效果图标由 StatPanel 统一持有。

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
