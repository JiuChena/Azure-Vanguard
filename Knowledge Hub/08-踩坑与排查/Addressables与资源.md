---
tags: [project, debugging, addressables]
created: 2026-10-14
updated: 2026-10-14
---

# Addressables 与资源踩坑

> 当前加载入口及资源组约定见 [[03-框架/资源加载-AddressableManager]]。

## 编辑态同步等待配置表

**现象**：AgentScripts 的 Verify 脚本在 UnityCLI 内跑表驱动逻辑（养成结算等），等 Addressables 异步加载链 → 死锁/超时。

只验证数据时可以直接解码正式 .bytes。若要在编辑态执行依赖取表的业务逻辑，可用测试脚本提供的同步读取方法。

```csharp
var previous = ConfigLoader.EditModeTestReader;
try
{
    ConfigLoader.EditModeTestReader = ReadLocalTableBytesAsync;
    // 执行测试。同步读取方法返回已完成的 Task<byte[]>。
}
finally
{
    ConfigLoader.EditModeTestReader = previous;
}
```

测试回调只影响编辑态实际读文件的步骤，已缓存的表仍会命中。模拟数据要隔离缓存。Lua、预制体等依赖仍可能异步加载，避免同步阻塞主线程。Play Mode 和 Player 直接通过 AssetGroupService 加载。

## 坑二：组名与标签，拿不准先看盘上文件名

- SO 配置表组的真名是 **`Configuration-UnitConfig`**，不是 `UnitConfigs`——按记忆里的名字找组会扑空
- 模型组 `Prefab-UI-CultivatePanel-Characters` 带 **UI + Non-Combat 双标签**（决定打包与加载作用域）
- 组会随迭代合并/改名（如 CultivatePanel-Characters 组并入 Panels-Normal），**盘上 `Assets/AddressableAssetsData/AssetGroups/` 的文件名才是唯一事实**

## 坑三：`RemoveAssetEntry(guid, postEvent: false)` 的幽灵条目

清条目用 `postEvent: false` 不发变更事件 → 开着的 Addressables Groups 窗口不重建树 → 窗口里剩**幽灵条目**，按 Delete 报 NRE（真身已删 `parentGroup=null`，树缓存的旧节点遍历到 null 组）。

- 盘上复核干净后**只需重开窗口**，不是真丢数据
- 编辑器驱动条目增删要走 `postEvent: true`（或删完手动让窗口刷新）；`false` 只适合无人看窗口的 CLI 场景

## 坑四：租约竞态——"资源加载失败"但操作本身成功

两条链同地址进 `ShowModelAsync` → AddressableManager `GetOrLoadEntryAsync` 去重并发、共享同一 entry。输家链从 await 醒来时发现令牌已失效 → `lease.Dispose()`；若这步落在「赢家 await 完成后、CreateLease 前」的窗口，引用计数被砸到 0 → entry 释放句柄并从 resources 摘除 → 赢家拿到已死 entry → `IsLoaded=false` → 包装层**静默抛"资源加载失败"**（操作本身成功，无 Addressables 异常日志，故难查）。

现行实现中，每次申请都由 Unity 保留一份引用。切换角色时关闭旧模型组，迟到的请求按原组状态归还自己的句柄。相等的原生句柄可以对应多次申请，资源组按每次申请登记和归还。

## 坑五：1.22.3 API 差异（编译期就撞）

- 集合求交是 `Intersection()`，不是 LINQ 的 `Intersect()`
- 部分返回值要显式 `(IEnumerable<…>)` 转换，隐式 var 推导会编译错

全表见 [[03-框架/资源加载-AddressableManager]]。

## 关联

- [[08-踩坑与排查/UnityCLI工作流]] — CLI 内跑 Addressables 相关验证的综合限制
- [[06-模板/模板-AgentScripts]] — 编辑态验证约定
