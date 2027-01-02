---
tags: [project, sop, data-pipeline, excel]
created: 2026-10-14
updated: 2026-12-19
---

# SOP-数据表流水线

表与导出产物随功能验收。通用检验与提交步骤见 [[02-流程SOP/SOP-功能开发与交付]]。

用户已授权项目 Excel 配置表的常规写入与重新导出，无需逐次确认。通过原生补丁保留改表脚本或逐项记录，核对源表、JSON 和二进制产物。仅提交当前功能涉及的表。

## 正式数据与消费链

新结构已替换正式Excel/ConfigTables，旧目录、旧字段与旧运行链已移除。无参导出只处理正式目录，--v2选项已删除。完整字段、精度、效果边界与迁移差异见 [[03-框架/角色成长与效果配置]]。

角色成长为 `Excel/Growth/<角色ID>_BaseStatsTable.xlsx`，文件名=页签名，顶层全部非锁文件自动转换。统一80级；角色主表无成长值/攻击周期/成长表名/版本。逐级成长按需读取，当前等级基础快照持久化，不把几百张成长表预热。战前只收集参战角色。固定移速/距离在主表，攻击时序在BE。

技能表提供冷却和能量等基础字段。EffectParameterTable 每个 `effectId.key` 一行，`values` 用英文逗号分隔各等级数值，单值各级共用。运行时按 `(effectId,key,level)` 查询。角色依赖集中在 CharacterTable.effectIds，BE 附加器只配置效果 ID，Lua 消费命名参数。改表后重新导出，按需调用 InvalidateSnapshots 刷新派生快照。

## 管线全景

```
Assets/Module/<模块>/Excel/*.xlsx   ← 唯一真源（git 管理，手改这里）
  │ Unity 菜单 Tools/Export Excel Tables → Tools/ExcelTableExporter
  ├─→ Assets/Module/<模块>/ConfigTables/<表名>.bytes      运行时格式
  └─→ Assets/Module/<模块>/ConfigTables/<表名>.json       调试副本
        ↓ Addressables 组 ConfigTables（地址 ConfigTables/<表名>，标签 DataTable）
运行时 ConfigLoader.LoadTableAsync<TRow,TKey>(表名)
```

## 常用操作

### 调整攻防倍率

1. 在 `CharacterTable` 或 `EnemyTable` 填写 `attackAttribute` 和 `armorAttribute`。攻击取攻防表列名，护甲取第一列 ID，区分大小写。
2. 打开 [BattleAttributeTable.xlsx](<../../Assets/Module/Battle/Excel/BattleAttributeTable.xlsx>)，按护甲行、攻击列直接填写非负倍率。例如 `0.85` 表示承受 85% 伤害。`×` 由数字格式显示，无需输入。中文护甲名列只用于读表。
3. 按下方 A 节导出。若关卡表现与表不一致，先查 `LevelConfig.attributeRules` 的单格覆盖。检查跳字时用 `Tools → 战斗 → 战斗跳字设置与预览`，切换攻击属性与暴击，见 [[04-模块/战斗框架#攻防倍率与跳字]]。

### A. 改现有表的数值（最常见）

1. 手改 xlsx 对应单元格（**不直接改 json/bytes**——它们是产物，下次导出被覆盖）
2. 对所有修改页签执行本篇“Excel保存前格式收尾”：列宽/行高自适应、全部左对齐、所有框线，检查数值精度并保存。
3. 保存 Excel，退出 Play Mode，在 Unity 顶栏点击 `Tools/Export Excel Tables`。从编辑器进度栏查看任务，在 Console 查看导出表数及错误。成功后自动刷新资源并请求重新编译，等编译结束再进游戏。
4. 在 Play Mode 验证正式地址和读取结果。编辑态同步测试可直接读取导出的 .bytes。

### B. 批量插行

```bash
dotnet run --project Tools/TableRowInserter -- <xlsx路径> <rows.json>
```
rows.json 按表头字段名/类型行写单元格；**主键幂等跳过**（已存在的主键不动）。

### C. 新建一张表

1. Excel 建页签：第 1 行字段名（`#` 开头=注释列）、第 2 行类型（`int/long/float/bool/string`，只写纯类型）、第 3 行中文注释（不导出）、第 4 行起数据；**第 1 列即主键**（允许 skillId 等语义化命名）
   - 战斗波次按关卡拆表：`Wave_<stageId>`（如 `Wave_LV_0001`，一页签一关，含 `stageId` 列）；`StageTable` 只做关卡索引（`id/name/waveTable`），选关面板按需读行列表
2. 写行类：[[06-模板/模板-配置表行类]]（`IConfigTableRow<TKey>`，主键属性标 `[IgnoreMember]`）
3. 导出（同 A.2）
4. **入组**：`AgentScripts/SetupConfigTablesAddressables.cs` 追加表名（幂等；复制已有条目 schema 建 AddressableAssetEntry，地址 `ConfigTables/<表名>`）
5. 验证：新建 Verify 脚本（先例 `VerifyCharacterTables.cs`：反序列化 → 引用完整性 → 数值断言）

### D. 放表的新位置约定

新模块的表放 `Assets/Module/<模块>/Excel/`（源）→ 同级 `ConfigTables/`（产物）；Addressables 逻辑地址统一 `ConfigTables/<表名>` 不变。**所有数据文本/表放 Module 下**，工具链 DefaultDirPairs 同步追加新目录对。

### E. 表格行序规则（同角色行连续分块，2026-11-01 立规）

**同一角色的行必须连续挨在一起，不可断裂混杂**——适用于按角色/单位分组的表（EffectsTable / CharacterSkillTable / CharacterTable 等）：

- ✅ 正确：`2210101, 2210201, 2210202, 2210203, 2210301, 2210303, 2090101, …, 9010101`
- ❌ 错误：`2210101, 2090101, 2210201, …`（221 与 209 交错断裂）
- **新行追加到对应角色块末尾**（不是表尾）；块内按 id 顺序排（2210101 → 2210201 → … → 2210303）
- 整理方式：读全行 → 按目标顺序重写数据区 → 重导出（一次性脚本，用后即删）

### F. Excel保存前格式收尾（每次修改必做）

对每个修改工作簿的所有页签、全部已用单元格执行，包含字段行、类型行、说明行、数据区和`#`记录页：

1. 生命、攻击、防御等大数值实际四舍五入到一位小数并显示 `0.0`。其他字段保持原有精度及表示方式，不统一处理比例、倍率、概率、时间、移速、距离或效果参数。ID、等级、数量、消耗等整数仍按整数。
2. 按全部内容执行列宽自适应，再执行行高自适应，不使用固定宽高代替自适应。
3. 全部单元格左对齐，包含数字和表头。
4. 设置“所有框线”，每个已用单元格的上下左右都必须有实际边框；显示网格线不能代替边框。
5. 检查内容无遮挡、无截断、数值语义正确后保存，再进行导出。

暴击、暴伤、充能、加成、概率等保持原有比例小数语义，例如0.05=5%；不能为套用一位小数改变数值或量纲。

## 导出工具细则（Tools/ExcelTableExporter）

- ClosedXML 读 xlsx；直接引用 `Assets/Plugins/MessagePack/Runtime/MessagePack.dll`（两端零版本漂移）
- Unity 菜单和命令行共用 .NET 9 导出器。编辑器需要能从 PATH 启动 dotnet。命令行在工程根目录执行 `dotnet run --project Tools/ExcelTableExporter`，手动刷新资源和重编译。
- 先检查整批表的主键、必填项、类型和输出路径，错误定位到单元格坐标。整批通过后才开始写入，发布出错时会尝试恢复已替换的旧产物。导出器返回非零退出码时，菜单在 Console 报错，不主动刷新或请求编译。
- 序列化：MessagePack map 格式按列名匹配（工具端不需要知道 C# 行类）；信封 `{version, tableName, rows}`
- **加列不破坏契约**：Excel 加列而行类没加字段 → 运行时反序列化忽略该 key

## 运行时消费

| 场景 | 用法 |
|---|---|
| 业务加载 | `await ConfigLoader.Instance.LoadTableAsync<TRow,TKey>(表名)`（按名缓存，类型不符抛异常） |
| UnitConfig | 仅引用行为表现资产，不持有数值表；成长按需读取（[[04-模块/角色养成系统]]） |
| 编辑态/CLI 验证 | 仅同步测试可临时设置 `ConfigLoader.EditModeTestReader` 读取 .bytes，在 finally 恢复原值。地址、加载和资源释放用 Play Mode 验证。见 [[08-踩坑与排查/Addressables与资源]]。 |

## 常见坑

| 坑 | 出处 |
|---|---|
| 直接改 bytes/json → 下次导出被覆盖 | 本篇 §A |
| 信封用 Dictionary<string,object> → 反射字段序列化两端对不上 | [[08-踩坑与排查/序列化与存档]] |
| 行类 public 成员漏 [Key]/[IgnoreMember] → 抛异常 | 同上 |
| 主键重复 → LogError 保留先出现行（静默错数据） | [[03-框架/配置表-DataTable]] |
| 编辑态用 Addressables 加载表 → 死路 | [[08-踩坑与排查/Addressables与资源]] |

## 版本记录

- **v1（2026-10-14）**：首版。
