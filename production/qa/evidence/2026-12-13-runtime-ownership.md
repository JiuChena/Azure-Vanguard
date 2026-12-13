# 2026-12-13 面板、战斗与资源生命周期验收

**结论为待验收。** Unity 2022.3.55f1c1 编辑器编译和隔离回归通过。进战、结算与返回选关的连续实机流程、目标平台桥接、代表性性能采样和完整变更记录回读尚未通过验收。未暂存、提交或推送。

## 范围和边界

本批对应架构审查第 1、2、3、4、6、7、8 项。第 5 项所述的开发配置缺失沿用已有报错。编队编辑覆盖在战备界面上，战备实例、Canvas、模型预览及编队选择都要保留。战斗加载完全遮挡后，才由战斗服务明确关闭本次流程的面板。

下列路径标明本批复核范围。同一文件已有并行工作，不能把相对 HEAD 的整份差异直接作为本批提交。

| 功能 | 所核对的文件或入口 |
|---|---|
| 表与租约 | `Assets/Scripts/CSharp/Core/Gear/ConfigTable/` 的 DataTableManager、AddressableTableSource，`ResourceSystem/` 的 AddressableManager、ResourceEntry、ResourceScope、IconLibrary，`Core/Gameplay/GAS/Core/UnitConfigLibrary.cs` |
| UI 生命周期 | `Core/Gear/UISystem/` 的 PanelBase、PanelManager，`Bissness/UI/Panels/Control/` 的 HomePanel、LoadingPanel、NoticePanel、CombatSelectPanel、FormationPanel、TeamEditPanel、CharacterListPanel、CultivatePanel、CombatStatePanel、CombatPanel、UnitStatPanel、StatPanel |
| 战斗与玩家数据 | `Core/Gameplay/Battle/` 的 CombatService、CombatService.SceneFlow、CombatBullet，`Player/` 的 StageProgressManager、CharacterWarehouseManager，`Inventory/InventoryManager.cs`、`Progression/CharacterProgressionManager.cs`、`Trinket/TrinketManager.cs` |
| 事件与池 | `Core/Gear/EventSystem/` 的 EventCenter、EventsContainers、EventNames，`Core/Gear/ObjectPool/` 的 ObjectsPool、BufferReturnObjectInfo，`Core/Preloader.cs`。UI 核对 CostItemView、CHTagView、UnitStatView、CHListItem、CultivateCharacterItem、TrinketBagItemView、TrinketFilterItemView、CombatSelectLevelItemView、CharacterInformation、UnitStatPanelView |
| xLua 工具产物 | `Assets/XLua/Gen/` 的 Core_Gear_EventCenterWrap、Core_Gear_ObjectsPoolWrap、Framework_Gameplay_Battle_CombatServiceWrap 及其 meta，DelegatesGensBridge、XLuaGenAutoRegister、link.xml |
| 项目流程 | [项目规范](<../../../Knowledge Hub/_规范/项目规范.md>)、[项目检验清单](<../../../Knowledge Hub/_规范/项目检验清单.md>)、[交付流程](<../../../Knowledge Hub/02-流程SOP/SOP-功能开发与交付.md>)，UI 新增 SOP 和 MVC 模板，表、资源、UI、事件、对象池框架及战斗、玩家数据、养成、饰品、面板文档和日志索引 |

## 环境与测试边界

- UnityCLI 连到现有编辑器。Addressables 保持 `Simulate Groups (advanced)`。最后一次检查时 `Preload` 有未保存修改，未再次进 Play、未代为保存、丢弃或切换模式。复验前后六个场景根节点相同，按子树名称、本地位置、缩放和激活状态计算的摘要相同。这项检查不覆盖所有序列化字段。
- 编辑器隔离用例使用 UnityCLI `eval`、预览场景和真实预制体，在内存中控制异步完成次序。资源并发用例以已完成句柄加延迟任务模拟等待。面板测试把预览副本的关闭延时设为 0.01 秒，以便执行返回逻辑后统一释放预览场景。未据此推定实际帧末销毁、指针命中或场景切换已验证。
- 测试事故记录。较早一次 Play 尝试通过反射临时修改存档根目录。实际保存仍命中原目录，六份正式档内容未变，四份原有备份被轮换并新增两份备份。已停止测试，依照测试前保存的 SHA-256 恢复四份原备份，移除本次新增的两份备份，并恢复六份正式档的原修改时间。清点文件名和 SHA-256 与基线 **10/10 一致**。四份原备份的旧修改时间没有基线，无法确认。临时恢复脚本已删除。后续不再用静态只读字段替换方式做存档隔离。

## 项目规范复核

| 编号 | 结果 | 依据 |
|---|---|---|
| P01 | 通过 | 战备编辑上下层、选关到战斗的交接、暂停来源、养成提交、换装、按名分池、Lua key 与清理均列入范围。第 5 项未增设额外兜底。 |
| P02 | 通过 | 复用 PanelManager、CombatService、DataTableManager、现有事务日志、TrinketManager、EventCenter 和 ObjectsPool。业务标识归各调用方。正式代码和序列化资产不再引用已删的批量关板及待选关卡接口。 |
| P03 | 通过 | 实际预制体在共享 Canvas 下按 1005、2010 排序。TeamEditPanel 持有原 FormationPanel 返回目标，活动 Mask 覆盖全屏。战备与模型预览保持激活。 |
| P04 | 通过 | 读取 7 个面板预制体，动态名单、关卡、材料、筛选、标签、效果容器为空，引用外部 Item。固定编队页签 6 个、槽位 8 个继续保留。旧内嵌编辑容器未绑定，当前入口使用独立面板。 |
| P05 | 通过 | 以申请中计数保护等待者。独立面板作用域关闭时取消，业务先回收再释放，换模型可提前归还。隔离验证并发、迟到回包、重开、两个池共用同一模板及依赖释放。 |
| P06 | 通过 | 正式 StageTable、角色成长和饰品表直接读取导出物。存档结构、表字段及资源地址沿用原有契约。提示文案英文，新增注释中文。存档测试影响及恢复限制见上文。 |
| P07 | 通过 | 开放 key 不经过 C# 注册表。运行 Lua 新键完成池、事件及暂停申请和释放。桥由 Unity 菜单生成，未改 BE 轨道或角色脚本。目标平台另见 A07。 |
| P08 | 未验证 | 已做隔离复用微测和取消回归。缺进战、连续开关面板和长时间战斗的代表性采样。 |
| P09 | 未验证 | 手工文件用原生 apply_patch，桥由 xLua 工具更新。用户确认看到了规范、清单、交付流程的卡片，临时会话不支持回读全部 fileChange。存档测试曾越出隔离目录，影响及恢复情况已记录。 |
| P10 | 未验证 | 文档、索引和当前实测证据已记录。玩家正常入口的完整回归待补，不能以隔离探针替代。 |
| P11 | 未验证 | 未满足提交条件。现有 main 领先 origin/main 一个既有提交 88e9f25b，工作区另有场景、预制体、资源和文档等改动，未处理这些既有差异。 |

## 检验清单复核

| 编号 | 结果 | 依据 |
|---|---|---|
| A01 | 通过 | 上表按入口列出复核范围。现有 Preload、Addressables、UI 预制体、模型、项目设置及其他并行变更需在提交前按差异块区分。 |
| A02 | 通过 | 搜索 Assets 下 C#、Lua、场景、预制体及资产，CloseAllPanel、SetPendingStage、PendingStageId、HasPendingPanelOpens、ResidentPanel、ToggleSimulationPause 无命中。单次请求由 LoadingPanel 执行，CombatService 负责转场和结果，面板按归属关闭。 |
| A03 | 通过 | 10 行 StageTable 均为 100:80:60:10。逐关检查 300 血量下四条阈值和各低 1 点、零血量、非法上限及 int 最大值，共 110 项通过。无评级通关解锁已在选关列表验证。养成事务与中断恢复等隔离测试 14 项通过，后续未再次进行存档写入测试。 |
| A04 | 未验证 | 7 个面板根 Canvas 和引用已回读。双击编辑、排序、Mask、ESC 目标、返回保留关卡及队伍共 16 项通过。尚需真机交互核对遮挡、点击与转场。 |
| A05 | 未验证 | 选关 31 项、编队名单 11 项通过，覆盖空数据、真实 10 关、S 数、无评级解锁、重排、复用、迟到头像与回收。第 4 行 Enter 传入对应关卡。池隔离 8 项，预热 6 种共 60 个。其他列表逐一实机关闭重开待验。 |
| A06 | 通过 | 表首读共享、失败重试、作用域与并发申请 17 项，开板去重、取消、同名重开和返回目标失效 10 项。加载 Animator 15 项覆盖重复提交、等待、成功、失败恢复后退出。开场及胜败横幅 Animator 16 项含结果覆盖开场。 |
| A07 | 未验证 | UnityCLI 调用 `menu --path 'XLua/Generate Code'`，程序集可解析三个生成类。Lua 运行时构造新名称，验证同模板两池、取用回调、同名还池、复用及清理，双监听退订后事件字典为空，双来源暂停、重复申请、错会话释放、最后释放及 Reset 通过。增加测试 key 期间未改 C# 或重新生成桥。IL2CPP 尚未验证。 |
| A08 | 通过 | Unity 2022.3.55f1c1，UnityCLI recompile_status 为 completed，failed 与 compilationFailed 为 false。console_status 的 groundTruth 为 0 错误、0 警告，未清历史记录。 |
| A09 | 未验证 | `run_script --file AgentScripts/VerifyBattleSimulation.cs --entry VerifyBattleSimulation.RunSim` 返回 SIM-ALL-PASS 54/54。养成预制体 7 个独立文本、3 个装备槽及副词条引用有效。CH0221 等级 1 的纯计算依次传入 450 件饰品，450 次均出现数值变化，撤掉加成恢复初值。未覆盖实际点击后完整刷新和连续转场。 |
| A10 | 未验证 | 编辑器预热后 2,000 对 Get/Put，复验耗时 68.33 ms，当前线程分配增量 0 B，复用原实例。该数值只适用于隔离微测，未测实际帧时、GPU、整体 GC 或峰值内存。 |
| A11 | 未验证 | 框架、模块、SOP、模板、日志与证据同步。按 CRLF 处理后手写代码和文档的差异检查通过。普通 git diff --check 会报告 CRLF，按 CRLF 处理后两个已跟踪 xLua 生成文件仍有 21 行自动生成空白，保留工具产物。完整原生卡片状态无法回读。 |
| A12 | 未验证 | 暂存区为空，未验收项尚在。不得把并行工作或已有领先提交当成本批成果一起推送。 |

## 待补回归

1. 用户完成场景保存后，保留原 Addressables 模式。先确认测试存档与实际玩家目录物理隔离。通过大厅进入关卡列表，选择第四关，切换队伍及页签，重复打开编辑器，用返回、完成和 ESC 分别退出，观察底层战备不消失、不能被穿透点击，模型和选择保持。
2. 正常出击，检查遮罩完全盖住后关闭指定面板，进入正确关卡。手动暂停与详情暂停重叠，分别交换解除顺序，确认最后一个来源释放才恢复原倍率，效果计时继续。完成胜、败和失败恢复流程，检查战斗结束返回选关、加载失败返回大厅，评级与解锁符合实际记录。
3. 逐项复验角色仓库、养成、装备筛选和战斗详情列表的关闭重开，切换角色时换装，核对装备与属性同步、仅一次通知、无旧结果回写。采集连续进出和实战帧时、GC、内存及池占用。
4. 目标平台复验 Lua 新 key，检查工具生成物及全部原生变更卡片。补齐证据后再按 P01 至 A12 顺序核对，区分同文件并行改动，核验提交范围和远端。
