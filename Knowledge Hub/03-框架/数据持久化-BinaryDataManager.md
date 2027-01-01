---
tags: [project, framework, persistence, messagepack]
created: 2026-10-14
updated: 2026-12-19
---

# 数据持久化（BinaryDataManager）

代码位置：`Assets/Scripts/CSharp/Core/Gear/BinaryDataManager/`——`BinaryDataManager.cs` + `MessagePackRuntime.cs`。MessagePack 二进制存档，写入 `Application.persistentDataPath/Data/<子目录>/<文件名>.bin`。

## 数据层约定（MessagePack）

- 存档根对象标注 `[Serializable]` + `[MessagePackObject]`，字段用 `[Key(n)]` 显式编号
- **[Key] 契约只追加不重排**；首个字段固定为 `version`，是未来数据迁移的唯一抓手（schema version，迁移链 switch-case 逐版升级，与热更包版本无关）
- 普通存档仅在主档和备份都不存在时返回空。主档丢失或内容损坏时校验备份，用临时文件修复主档并保留备份。锁定、权限不足或修复失败时停止读取，禁止存入空数据。
- 动态格式化器只接受 public 类型；[MessagePackObject] 类型**所有 public 成员必须标 [Key] 或 [IgnoreMember]**
- MessagePack 3.1.4 的 `Assets/Plugins/MessagePack/MessagePack.SourceGenerator.dll` 必须带 `RoslynAnalyzer` 标签且禁止作为普通运行插件加载。它为 `[MessagePackObject]` 生成IL2CPP所需formatter；仅有运行库时编辑器Mono能动态生成，IL2CPP Player会因formatter未注册而无法读取配置和存档。新增类型须验证生成结果与Player，不能仅看编辑器成功。

## API

| API | 说明 |
|---|---|
| `Save<T>` / `Load<T>` | 普通写入保留上一代备份。无法恢复时读取抛出异常。 |
| `TryLoad<T>` | 返回 Missing、Ok 或 Corrupt。读取或修复失败归入 Corrupt。 |
| `SaveCheckpoint<T>` | 由持有养成日志的业务调用，一次序列化，同步写入主档和备份。 |
| `LoadJournal<T>` | 只读当前日志，避免重放已清除的旧操作。 |
| `FolderExists(path)` / `WipeFolder(path)` | 新账号判定 / 调试清档（不可恢复） |

## 各域统一纪律（玩家数据中心钉死）

- **条目形状**：[Key] 契约只追加不重排
- **版本策略**：首字段 version + 迁移链
- **入口**：Manager 单例唯一存档者，**变更即保存**；`LoadData` 内 Normalize 防脏数据（同 id 留首个、字段下限防御、去重）
- 写操作一律走管理器，直改数据对象不落盘

序列化工具链踩坑（信封/动态格式化器/排查手段）见 [[08-踩坑与排查/序列化与存档]]；新存档域落地步骤见 [[04-模块/玩家数据中心]] 的"新域落地模板"节。
