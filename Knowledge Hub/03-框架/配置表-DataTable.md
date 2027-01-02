---
tags: [project, framework, configtable, datatable]
created: 2026-10-14
updated: 2026-12-19
---

# 配置表系统（DataTable）

代码位置：`Assets/Scripts/CSharp/Core/Base/ConfigTable/`。运行时读表代码放在模块根目录，Unity 导表菜单放在模块内的 `Editor/ExcelTableExportMenu.cs`，仅参与 `Assembly-CSharp-Editor` 编译。默认使用 `Tools/ExcelTableExporter/ExcelTableExporter.csproj`，可用 `Tools/Configure Excel Exporter` 指定另一个导出项目。操作流程见 [[02-流程SOP/SOP-数据表流水线]] 与 [[02-流程SOP/SOP-新加物品与配表]]。

## 数据两分法

- **网络传输 / 实时变动**（商店表、物品表等）→ Excel 编辑 → 工具转 MessagePack 二进制 → 运行时反序列化
- **固定单位配置**（UnitConfig：id/图标/BEclip 等）→ SO，不变；SO 资产照常走 Addressables 出 bundle，不与热更冲突
- 玩家运行时数据（背包 ID-数量、配队）**不经 Excel**，运行时直接 MessagePack，与配置表共用一套序列化栈

## Excel → 二进制管线

```
<模块>/Excel/*.xlsx（策划源头，位于Assets/Module，git管理）
  │ Unity 顶栏 Tools/Export Excel Tables → Tools/ExcelTableExporter（.NET 9）
  ├─→ <模块>/ConfigTables/<表名>.bytes   运行时格式（MessagePack map 格式）
  └─→ <模块>/ConfigTables/<表名>.json    调试副本（工具直接生成带字段名）
        ↓ Addressables 组 ConfigTables，地址 ConfigTables/<表名>，标签 DataTable
运行时 ConfigLoader → AssetGroupService → MessagePack 解码 → 按需建立主键索引
```

- **工具**：`Tools/ExcelTableExporter/`（ClosedXML 读 xlsx；直接引用 `Assets/Plugins/MessagePack/Runtime/MessagePack.dll`，两端零版本漂移）。无参全量导出（DefaultDirPairs 多目录对）；`--init 表名 字段:类型...` 生成模板；校验（主键唯一/必填/类型）错误定位到单元格坐标，有错不写文件
- **Excel 约定**：第 1 行字段名（`#` 开头=注释列不导出）、第 2 行类型 `int/long/float/bool/string`（只写纯类型）、第 3 行中文注释（不导出）、第 4 行起数据；每个页签一张表，**第 1 列即主键**（允许 skillId/effectId 等语义化命名，不要求字面 id）
- **序列化格式**：map 格式按列名匹配（工具端不需要知道 C# 行类，免共享程序集）；信封 `{version, tableName, rows}`，`version` 是迁移抓手；**加列不破坏契约**——Excel 加列后运行时行类没加字段时反序列化只忽略该 key
- **表地址新规**：模块表放 `Assets/Module/<模块>/Excel/`（源）→ 同级 `ConfigTables/`（产物）；Addressables 逻辑地址统一 `ConfigTables/<表名>`

## 运行时（Core/Base/ConfigTable/）

| 文件 | 职责 |
|------|------|
| `ConfigTableFile<TRow>` | 信封 [MessagePackObject]，map 格式 [Key("version"/"tableName"/"rows")] |
| `IConfigTableRow<TKey>` | 行约定：`TKey PrimaryKey { get; }` |
| `DataTable<TRow,TKey>` | 只读行集 + 主键索引；重复主键 LogError 保留先出现的行 |
| `ConfigLoader` | 两种入口共用私有方法 `LoadTableBytesAsync`，经临时资源组读取 `ConfigTables/<表名>` 的 TextAsset。复制字节后关闭该组，再解码为 `ConfigTableFile<TRow>`。 |

同名、同类型的 `LoadTableAsync` 并发首读共享一次读取、反序列化和建索引。成功后以表实例替换在途任务，失败时移除任务以便重试。相同表名使用不同的行类型或主键类型，在等待期间也会报错。`LoadRowsAsync` 每次独立解码，不写入全局表缓存。

两个入口遇到资源读取或解码失败时都抛出带表名的异常，保留源异常供定位。合法空表仍返回零行，由选关、出击等调用方处理相应业务条件。

## 用法
- 常驻热表：`await ConfigLoader.Instance.LoadTableAsync<ItemRow, string>("ItemTable")`
- 按需表（选关/章波次）：`IReadOnlyList<StageRow> rows = await ConfigLoader.Instance.LoadRowsAsync<StageRow>("StageTable")`——用完丢引用即可，生命周期由调用方（选关面板/一场战斗）管理。

编辑态同步验证可临时指定 `ConfigLoader.EditModeTestReader`，用完恢复。Play Mode 跳过该回调，Player 不编译该字段。见 [[08-踩坑与排查/Addressables与资源]]。

## 现有表（2026-11-15）

| 模块目录 | 表 |
|---|---|
| `Assets/Module/Items/` | ItemTable |
| `Assets/Module/Unit/Character/` | CharacterTable、CharacterLevelTable（含升级经验/消耗）、CharacterSkillTable、CharacterSkillLevelTable、BreakthroughTable |
| `Assets/Module/Effects/` | EffectsTable、EffectParameterTable |
| `Assets/Module/Unit/Enemy/` | EnemyTable、EnemyLevelTable |
| `Assets/Module/Battle/` | StageTable、Wave_LV_0001（按需波次）、[[04-模块/战斗框架#攻防倍率与跳字|BattleAttributeTable]]（战斗预热，护甲 ID 为主键） |
| `Assets/Module/Unit/Character/ConfigTables/Growth/` | CH0209_BaseStatsTable、CH0221_BaseStatsTable（按需，不入全局缓存） |
| `Assets/Module/Unit/Trinket/` | TrinketTable、EnsembleTable |
| `Assets/Module/Unit/Weapon/` | WeaponTable、WeaponLevelTable |

行类落在 `Business/Gameplay/Unit/` 与 `Business/Gameplay/Item/`，写法见 [[06-模板/模板-配置表行类]]。

## 关联

- [[02-流程SOP/SOP-数据表流水线]] —— 全链操作步骤
- [[04-模块/角色养成系统]] —— 角色域表设计（当前等级基础快照/显式技能引用）
