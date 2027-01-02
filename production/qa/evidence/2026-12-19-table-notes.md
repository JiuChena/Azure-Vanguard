# 配置表中文参数与逐行说明

2026-12-19，Unity 2022.3.55f1c1，Windows DX11。

## 核对范围

检查 17 本 Excel 的 27 张正式表。更新 14 本中的 24 张正式表，新增 890 条说明，保留已有技能和效果说明 24 条。物品表与两张角色基础属性表已有中文字段说明，未修改。

| 表 | 说明数 | 核对内容 |
| --- | ---: | --- |
| EffectParameterTable | 123 | 24 种效果参数，逐行引用 D、E 列，区分固定值、倍率、百分点、秒数、半径和次数 |
| EffectsTable、CharacterSkillTable | 24 | 保留已有说明，补第三行字段注释 |
| CharacterTable、BreakthroughTable、CharacterLevelTable、CharacterSkillLevelTable | 94 | 定位、突破各阶上限、升级与解锁消耗 |
| EnemyTable、EnemyLevelTable | 81 | 首领标记、守点扣血、成长倍率 |
| WeaponTable、WeaponLevelTable | 82 | 武器属性、占位特效和成长 |
| TrinketTable、EnsembleTable | 452 | 主属性、副属性和合奏条件 |
| StageTable、10 张 Wave 页 | 58 | 评级、波次触发、出兵时间、路线和数量 |

## 检验记录

- P01 仅供策划读表，游戏内继续使用原有英文。
- P02 沿用导出器对 # 前缀的处理。
- P03 无场景、面板或相机变更。
- P04 无列表和对象池变更。
- P05 无资源加载或生命周期变更。
- P06 逐个比较主键、顺序、英文、数值、来源与归档数据。除第三行注释和新增列外，原字段值一致。
- P07 核对效果参数和脚本语义，区分总伤与单段伤害、共用与分级参数。敌人表仅有普通步枪兵。
- P08 中文和公式只在工作簿内使用，无新增运行开销。
- P09 使用原生补丁记录 AgentScripts/UpdateChineseTableNotes.mjs，按已授权流程更新二进制表。
- P10 同步框架说明、日志和索引。
- P11 单独提交并核对远端。
- A01 以本地工作簿为输入，效果参数表在本轮前已有本地差异，原始业务值与 HEAD 一致。
- A02 24 张正式表打印忽略 #descZh，效果参数表也跳过 #source。
- A03 回读正式表和归档页，核对边框、换行、左对齐、前三行冻结、效果表两处下拉和预览。无公式错误。
- A04 UnityCLI 刷新后读取效果参数 TextAsset 为 9755 字节，JSON 包含 2090302.multiplier.1，未包含 #descZh。
- A05 无列表、交互或适配变更。
- A06 无异步操作和资源依赖变更。
- A07 无 Lua、行为编辑器或桥接代码变更。参数语义和静态说明仍需随配置维护。
- A08 执行 dotnet run --project Tools/ExcelTableExporter --no-restore 导出 27 张表，Unity 当前控制台 0 错误、19 警告。
- A09 逐一比较 54 份 JSON 和 bytes 的 SHA-256，全部相同。未进入 Play。副本中将花子 1 级大招倍率改为 4.5，说明由 337% 更新为 450%。正式表保留 3.37，10 级为 6.42。
- A10 无新增运行时字段或体积。
- A11 核对 914 条说明、123 条公式与缓存值，检查文档链接及本轮改动范围。
- A12 仅暂存改表脚本、14 本工作簿、配套文档和验收记录，目标 origin/main。
