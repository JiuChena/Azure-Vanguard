# 攻防倍率与四色跳字验收

2027-01-02，Windows，Unity 2022.3.55f1c1，Preload → Home → LV_0001。首版倍率和四个单位的分配见 [战斗框架](<../../../Knowledge Hub/04-模块/战斗框架.md#攻防倍率与跳字>)，未做整关平衡定稿或真机评测。

## 复验入口

使用 UnityCLI 的 `command --project-path . script run --file AgentScripts/VerifyBattleAttributes.cs --entry VerifyBattleAttributes.Preview`，进入播放并到达 Home 后把入口换为 `VerifyBattleAttributes.Play --timeout 90`。使用本机现有三人阵容。

- [预览网格对照](2027-01-02-BattlePreview.png) 直接取编辑器生成的顶点和图集，以相同倍率排列。
- [战斗 HUD 样例](2027-01-02-BattleAttributes.png) 在实际画布注入八个 1234，上排非暴击，下排暴击，依次为普通、贯穿、特殊、爆炸。
- [自然命中](2027-01-02-BattleHit.png) 由 CH0209 与敌方步枪兵互相攻击，连续蓝字中可见带底板的暴击。连续命中的标签可短暂重叠，沿用原有漂移策略。

## 项目规范

| 项 | 结果 | 证据 |
|---|---|---|
| P01 | 通过 | 4×4 数字乘区，角色、敌人双向读表，四种字色与暴击正交。 |
| P02 | 通过 | 在 Business/Gameplay/Battle 复用 BattleDataModule、BattleDamage 和原有视图服务。编辑器位于 Business/UI/Editor，Core 未动。 |
| P03 | 通过 | 使用现有 StatPanel，原九个样式编号不变，仅修改暴击锚点和偏移。 |
| P04 | 不涉及 | 没有数据列表，数字沿用 FloaterView 网格。 |
| P05 | 通过 | 沿用 ConfigLoader 与 HUD 图集资源作用域。重新进场后表正常，八个跳字在 1.1 秒后全部归还。 |
| P06 | 通过 | 两张主表只增加两列，新增 BattleAttributeTable。Excel、JSON、MessagePack 逐值核对。无存档变更。 |
| P07 | 通过 | Lua 效果仍调用统一伤害入口。未改开放业务 key、BE 轨道或 xLua 暴露类型。 |
| P08 | 通过 | 预热后用护甲主键查表，复用字形和池。实测见 A10。 |
| P09 | 通过 | 原生补丁覆盖源文件和配置迁移、验证脚本。二进制表、导出副本和截图由这些脚本及项目导出器生成。经授权保存 Preload，无场景文件差异。 |
| P10 | 通过 | 同步战斗框架、数据表 SOP、查询地图、配置表索引与开发日志。以上三张图区分测试样例和实际受击。 |
| P11 | 通过 | main 跟踪 origin/main，提交前本地与远端均为 7e5c80d5。只交付本批文件，提交及推送结果由交付回复记录。 |

## 检验清单

| 项 | 结果 | 证据 |
|---|---|---|
| A01 | 通过 | 差异含两份脚本、攻防表及两张单位表、表地址、战斗结算与表现、StatPanel、跳字编辑器和配套文档证据。排除并行武器特效、Lua 移动、字体和实验目录。 |
| A02 | 通过 | 查找 ApplyFloater_Number 的调用点，受击用 hit.StatSource 选择字色，治疗不传属性。追击归属与数值来源分离。关卡首个有效覆盖值优先。 |
| A03 | 通过 | InitializeBattleAttributes.ps1 一次性迁移，ExcelTableExporter 导出 29 张，变化仅三张。原单元格值不变，三表共 8 行配置比对一致。缺失属性、未知行列、无效覆盖和免疫共 5 项验证。 |
| A04 | 通过 | ConfigTables/BattleAttributeTable GUID 267957d7473149709558334fa7c21480，DataTable 标签。StatPanel 使用原 Crit 引用，锚点 Center。Preview 切换四种属性与暴击并检查另七种样式，底板锁定，未覆盖用户预制体其他设置。 |
| A05 | 不涉及 | 没有新增或变更动态 Item 和列表。 |
| A06 | 通过 | 首次并行加载早于新表导出，出现 InvalidKeyException。导出并导入后从 Home 重入成功。事件用 finally 退订，测试模拟实例 Dispose，预览窗口关闭释放，样例回池。 |
| A07 | 通过 | 既有攻防字符串列和固定四列数值协议，未新增 Lua 公共接口。表地址和导出物已在真实战斗消费。 |
| A08 | 通过 | UnityCLI script recompile_status b3f2d0b0c95344ffa32ab4e3d4cfd6b4 完成，errors 为空。运行时 DLL 21:17:28，编辑器 DLL 21:05:01，命中 NormalizeDamageIcon。终轮 Console 0 错误，17 条与初始相同数量的警告。 |
| A09 | 通过 | Play 中使用正式表和隔离模拟器执行 32 次攻击、32 次追击及减防后乘区断言。正常进场部署 CH0209，实测对重甲 2 次 Weak，承受 3 次普通攻击 Resist。 |
| A10 | 通过 | Windows 编辑器同线程预热后，10000 次技能结算 2.40 ms，GC.GetAllocatedBytesForCurrentThread 增量 0 B，不含渲染。HUD 8 条同时播放未扩池。 |
| A11 | 通过 | 核对原生 fileChange 记录、源表迁移脚本、导出物、图像和文档链接。仓库含 CRLF，使用 git -c core.whitespace=cr-at-eol diff --cached --check 检查。 |
| A12 | 通过 | 审阅暂存清单和差异，合计 35 个文件。三份混合文档只暂存本批段落。目标 origin/main。 |

复查时先后排除加载遮挡和远程先击杀导致无法取样的情况。改为等进场动画完成再出样例、敌人靠近后再部署。将底板改为居中、爆炸改用深描边红字后重新执行编译、Preview 和 Play，最终截图为调整后的版本。
