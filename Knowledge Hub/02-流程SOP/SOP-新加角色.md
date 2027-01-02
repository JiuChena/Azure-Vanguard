---
tags: [project, sop, onboarding, character]
created: 2026-10-08
updated: 2027-01-02
---

# SOP-新加角色

按 [[02-流程SOP/SOP-功能开发与交付]] 开工和验收。CH0209 是输出样板，CH0221 是治疗样板。CH0167 已从导表跑到 LV_0001，见 [验收记录](<../../production/qa/evidence/2027-01-02-CH0167.md>)。

## 1. 确定输入与边界

- 📐 确认 ID、英文名、定位、初始持有、费用、数值、技能模板与独有资源。CH0167 为 Reisa，3 星、8 cost，复用 CH0209 成长与技能规则。普攻每轮三枪，每枪两枚弹丸平分本枪伤害。E 在锁定点建立持续减防区，EX 为六段扇形，天赋按队友 EX 充能。技能图标共用 CH0209 地址。
- 🤖 先查 FBX、材质、贴图、动作、骨骼、音效、头像及特效的实际依赖。用 Unity 读取 Renderer 和 Shader，查找空贴图、InternalErrorShader、缺失脚本。核对 FBX 使用的实际贴图名，外部配套素材先比对模型哈希。CH0167 的贴图已在模型旁 Textures，正常重建无需外部目录。
- 🖐 需要美术调整时重点看光环绑定、武器方向、粒子强度和动作帧。生成前检查工作树和未保存场景，先保存再 Play，出现 Unsaved Scenes 时按项目约定选 Save and Continue。
- 单位 ID 同时用作 CharacterTable 主键、仓库键、单位 SO 文件名和多套模型地址。技能按显式字段查找，勿在运行时从 ID 算槽位。图标带用途前缀。

## 2. 准备表和脚本

先定位当前分支的 Lua 根目录。下文用本地迁移后的 `Assets/Scripts/LuaScripts` 举例，尚未迁移的分支用 `Assets/LuaScripts`。按现有目录放置，同一脚本只保留一套 GUID。确认 Python 已安装 openpyxl，Unity 编辑器已打开本项目。新建脚本和导表后先等待导入完成。

🤖 从项目根执行。以下命令用于复验 CH0167。下一位角色先以这两个脚本为模板，改目标 ID、参照行、动作表、资源路径与回调，再运行。保留已有角色脚本，避免直接修改 CH0167 的产物。

```powershell
python AgentScripts/SeedCH0167.py
dotnet run --project Tools/ExcelTableExporter
$unity = "$env:LOCALAPPDATA/Unity/bin/unity.exe"
& $unity command --project-path "$pwd" script run --file AgentScripts/BuildCH0167.cs --entry BuildCH0167.Run --timeout 90
```

1. 源表在 `Assets/Module`。按 [[02-流程SOP/SOP-数据表流水线]] 写 Excel。角色、武器、突破各一行，普攻、E、Q、天赋各一行。显式槽位对应 16701–16704。Growth/CH0167_BaseStatsTable.xlsx 页签同名，等级 1–80 唯一连续。种子脚本仅补缺行，手调已存在的值时要改源表，重导后处理已缓存的基础快照。
2. EffectsTable 写 ownerId、scriptKey、生命周期、持续时间与重施加策略。CharacterTable.effectIds 列全直接和间接引用，含天赋授予的增益。EffectParameterTable 每个 effectId.key 一行，values 一个值或按等级英文逗号分隔。检查英文 desc 的占位符、中文说明和图标。核对导出的 JSON 与 bytes，成长表地址为 ConfigTables/CH0167_BaseStatsTable，标签 DataTable。
3. `Assets/Scripts/LuaScripts/Combat` 下准备 `<ID>_SkillPolicy.lua.txt`、`<ID>_Skills.lua.txt` 和 `Effects/<ID>/*.lua.txt`。策略返回 Talent、E、Q 或空，BE 的事件和命中框调用技能脚本，效果脚本实现 activate、create 与必要的释放逻辑。检查回调内硬编码的效果号和 GroundFX 子节点。每角色独立组 LuaScripts-Combat-Effects-<ID>，地址 Effects/<ID>/<效果号>。使用已有接口时无需新增 C# 枚举或生成桥。
4. 需要新号默认持有时修改 `Assets/Scripts/LuaScripts/Player/NewAccount.lua.txt` 的 characters。老档不会自动发放。需要补发的测试档先核对 Snapshot 中的已知持有者且加载成功，再调用 CharacterWarehouseManager.Instance.AddCharacter 一次。空快照、加载失败或已持有时停止补发。不得清档。天赋默认 0，单独覆盖解锁态。

## 3. 接入资产

🤖 `BuildCH0167.Run` 会重建目标预制体及其 Timeline 和 BehaviorClip。重跑前核对目标下的手调差异，先把需要保留的配置写回生成逻辑。仅初次修复缺图时可调用 Materials，参数是同一模型配套 PNG 目录。此方法按样板重设材质，不覆盖既有贴图。

| 用途 | 接入和回读 |
|---|---|
| 单位 | Configurations/Unit/Character/<ID>.asset 入 Configuration-UnitConfig。BetterHSMAbility_<ID> 指向本单位，核对 GAS 能力、Animator 控制器、AnimatorSegmentPlayer、导航、碰撞体、子弹和命中效果。 |
| 战斗 | Prefabs/Unit/Character/Combat/<ID>，标签 Combat。按状态图接 NormalIdle、Move、MoveEndToNormal、NormalAttackStart、NormalAttacking、NormalAttackEnd、Death、Skill、EX、Talent。按模型补 Reload、蹲姿等动作，CH0167 另有 NormalReload。 |
| 养成 | Non-Combat/<ID>/CultivatePanel，标签 Cultivate。目录下 TimelineClips 按页号绑定，关闭 playOnAwake。按下表核对模型自身的动作名。 |
| 战备与选关 | FormationPanel 用 Formation 标签及待机动作，CombatSelectPanel 用 CombatSelect 标签及 Idle、Walk、Reaction。组名沿用 Prefab-Unit-Character-CombateSelect 的现有拼写。三套非战斗模型都继承样板的 Non-Combat、UI 等标签。 |
| 图标 | 生成到 Assets/Art/Sprites/Unit/Character，按 Small、Collection、SpecialPopup、PlayerAvatar、Weapon 分组。Sprite 单图的文件名、地址和子资源名都要相同，如 CHAvatar_Small_CH0167。只改地址会在运行时加载失败。 |

### 普攻循环

依次对照 CH0221 和 CH0209 的 Timelines、BehaviorClips 和 Animator 实播。起手 NormalAttackStart 单独播 Start，NormalAttacking 在同一动画轨上先放 Ing 再放 Delay，播放模式 Loop。连续攻击按整轮回绕，退出攻击时由状态图进入 NormalAttackEnd。技能可按现有门控转出，别把 End 插进每轮。检查 Playback 时长覆盖两段，枪口、发射事件只落在 Ing 内。Delay 如有上膛声，按枪械骨骼的实际往复时间对齐。

以 CH0167 为例，30 fps 下第 5、13、21 帧各触发一次 fire，第 36 帧进入拉栓，第 64 帧回绕。原 Ing 含两次后坐，首段播放到第 11 帧，在第 8 帧混入第二段 Ing，再接完整 Delay。用 `BuildCH0167.UpdateAttack` 定向重导。验收动画轨三个片段、连续两轮、失去目标及技能插入。见 [三枪实测](<../../production/qa/evidence/2027-01-02-ReisaTriple.md>)。

逐条核对枪声音频里的主起音。CH0167 的 Auto 录音包含两响，每枪从 315 毫秒处单独播放后一响，提前 25 毫秒起播。不要按枪数叠播整条录音。实测音源起点、枪焰、后坐、弹丸数和命中事件。

每轮枪数由 BE 的 fire 次数决定。每枪弹丸数在命中效果的 EffectParameterTable 中配置全等级共用参数 pelletCount，缺省 1。每枪倍率与固定伤害按整枪配置。CH0167 的 1670101 配 2，仍由 Lua 调用一次 FireNormalAttack。两枚弹丸分别检测、暴击和结算，命中同一敌人时应看到两个伤害事件，每枪只回能一次。

### 养成动作与表情

从 CH0221、CH0209 的 CultivateModelDisplay.pages 逐槽回读 Timeline 内的 AnimationClip，动作前缀替换为新角色 ID。缺动作时先核对资源，不自行改成换弹或呼号。

| 页号 | 页面 | 动作后缀 | 朝向 |
|---|---|---|---|
| 0 | Stat | Formation_Idle | Front |
| 1 | Gun | Normal_Idle | Left |
| 2 | Trinket | Cafe_Idle | Front |
| 3 | Ability | Victory_End | Front |
| 4 | Ascend | Formation_Pickup | Front |

若模型有互斥的脸部网格，逐个单独预览，再依据演示视频的动作节点切换。四套预制体都要检查初始状态。CH0167 常态只开 Body_Face_Outline，眯眼笑只开 Body_Face01_Outline。30 fps 下，突破页第 96 帧张开双臂起到第 363 帧前、EX 起手到第 85 帧前用笑脸。其余时段由常态网格承接眨眼与星星眼。两条 Activation 轨道互补，停止时恢复常态。验证中途换页、重复播放、收招和回池。见 [0167 复查](<../../production/qa/evidence/2027-01-02-ReisaFaces.md>)。

- HaloHelper 跟随 Bip001 Head、偏移空间用 Bip001，绑定当前偏移。枪口必须从本模型读取。0167 路径为 bone_root/Bip001/Bip001_Weapon/fire_01。
- 用 Timeline 的 Animation、Playback、Event、Hitbox、Activation、Audio 轨道配置动作和表现。绑定单位内对象及 AudioSource，激活节点默认关闭，退出时还原。通过 BE 编译器导出同名 BehaviorClips，读回运行时事件、层、路径和时长。仅修改 Timeline 不会改变战斗。
- 三枪对照 CH0167_EX1.playable 的 30 fps 第 14、33、68 帧。采样出膛位置，抵消特效 Pos 自带偏角，按锁定方向展开。每枪两个命中窗，同窗按单位去重。逐帧看第一枪、转向、第三枪和收招，核对伤害数字、枪口朝向及粒子是否跟随收枪。E 的 GroundFX/Marked 必须在持续效果结束后归位。

## 4. 验收与提交

声音也要随动作复核。技能音与换弹音分开，普攻每次后坐匹配一声，命中音在子弹碰撞时播放。CH0167 的 EX 有霰弹枪声、专属叠音、末枪与收招音。比对原 Timeline 的 AudioData、实际播放中的 AudioSource 和实战抓帧。共享枪口和弹着粒子由 `AgentScripts/BuildGunEffects.cs` 独立生成，保留 Generic_Shoot_Muzzle 和 Generic_Shoot_Hit 的 GUID，改动会影响全队。

检查角色和敌人武器时，在实际开火帧确认挂点 +Z 沿枪管向外。骨骼轴向不同就调整挂点的局部旋转，保留共享特效预制体。分别截取出膛和飞行中画面，检查枪焰方向及弹体长轴。即使命中正常，也要核对弹体 forward 与 flightDirection 的夹角接近零。

按 30 fps 列出每次后坐、枪焰、音频起音、发射和命中时刻。先确认一条素材包含单发还是整轮连射。实弹命中随距离变化，枪声跟出膛，弹着声跟碰撞。记录每次爆发的第一帧、后坐最高点和收枪，分别在近距离裁切与完整游戏镜头查看。若日志显示已命中却看不到粒子，从伤害事件所在帧开始查寿命、缩放、深度遮挡、透明队列和回池。覆盖正面与斜向目标、目标提前死亡及两轮连续释放。

1. 🤖 编辑态回读配置、标签、材质、模型绑定、成长和脚本依赖。查 Unity Console groundTruth 和本轮新增错误。复查 Git 中新依赖及对应 meta，特别是尚未跟踪的特效依赖。
2. 从 Preload 进入大厅，打开养成检查头像、名字、模型、等级和武器。切换角色和页签，确认没有串图。核对战备、选关和战斗模型同址不同标签。
3. 大厅 Play 下执行下方命令。脚本使用已有角色和正式 LV_0001 入口，尝试部署及重复部署，记录技能、受击、伤害次数并抓帧。脚本不会永久解锁天赋；测试用角色需已有对应等级。出生点、路线或费用调整后先更新测试落点。

```powershell
& $unity command --project-path "$pwd" script run --file AgentScripts/ObserveUnitBattle.cs --entry ObserveUnitBattle.Run --args '["CH0167"]' --timeout 95
```

4. 实测离场、再次进场、技能中断、效果结束和退场清理。复验样板角色，核实它们的配置与资源没有被改写。区分实测、静态回读与待验证项，按 [[_规范/项目检验清单]] 留证、审查暂存范围并交付。
