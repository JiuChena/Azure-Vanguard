---
tags: [project, framework, behavioreditor, presentation]
created: 2026-10-14
updated: 2026-12-19
---

# 行为表现（BehaviorEditor，BE）

运行时在 `Assets/Scripts/CSharp/Core/Base/BehaviorEditor/`，含 `Data/`、`Tracks/` 和 `Runtime/`。编辑窗口、脚本模板和时间轴编译器在同级 `Editor/`。已有资产通过 `SerializeReference` 记录 `BehaviorEditor` 类型名，移动脚本时保留命名空间和 GUID。六类轨道数据用 `MovedFrom` 兼容原 `Assembly-CSharp` 中的托管引用，重导出前先检查旧资产是否有缺失类型。项目集成测试仍在 `Assets/Editor/Gameplay/BehaviorEditor/Tests/`。见 [[04-模块/GAS-能力与状态机]]。

## 定位

- BE 负责"一个行为片段（BehaviorClip）怎么播"：轨道数据 + 到点分发。`.playable`/TimelineClips 由用户在编辑器制作（养成页动画先例：`Non-Combat/<unitId>/TimelineClips/*.playable`，每页配什么动作由用户自定）
- 行为数据（clip）挂在 UnitConfig SO 的行为表上：键 = 叶子状态类 `public const string BehaviorKey`（见 GAS 篇）

## 播放生命周期约定（GAS×BE 桥接口径）

- 状态 `OnEnter` 调 `Play(key)`、`OnExit` 调 `Stop()`
- `BehaviorAbilityRuntimeData.Reset` 空实现——通用重置不打断表现

## 反向事件（BE → 玩法）

时间事件由 `EventTrackExecutor` 排序、到点分发并解析骨骼位姿。HitBox 由 `HitboxTrackExecutor` 在时间窗内按 Tick 规则查询碰撞。两种 Timeline 片段的回调字段均为 `Lua Script`（`.lua.txt`）和 `Lua Entry`（留空调用 `execute`）。执行时把本次事件或命中数据传给 Lua，业务入口由脚本选择。

- 修改 Timeline 配置后用 **End Editing And Export** 重新导出。`BehaviorClip` 随轨道数据保存 Lua 入口和 `TextAsset` 引用，脚本随 `BehaviorClip` 依赖加载。
- 时间事件和命中框共用 `IBehaviorScriptCallbacks`。本项目由 `Integrations/XLua/BehaviorLuaCallbacks.cs` 在编辑器加载和运行时初始化时注册 `BehaviorExecutionContext.CreateCallbacks`，通过 [[03-框架/其他基建#Lua 运行时（LuaService）]] 执行脚本。未配置适配器时，使用脚本回调会报缺少注册。同一次播放中，同一 `TextAsset` 首次触发时执行脚本主体，两个轨道共用本轮的 `self`。停止、播完和回卷会释放本轮实例。脚本或入口报错时输出资源名和函数名，同一失败项本轮只记一次。
- HitBox 每次求交只做一轮查询。Lua 的 `ctx.targets` 是这批原始命中对象的 1-based 快照，施法者通过 `ctx.owner` 读取。Lua 保存快照后，下一帧复用的 C# 命中列表不会改写它。

| Lua 上下文 | 字段 |
|---|---|
| 两种回调 | `owner`、`ownerTransform`、`ownerContext`（GAS 宿主可用）、`referenceTransform`、`referenceBone`、`position`、`rotation`、`scale`、`triggerTime`、`elapsedTime` |
| HitBox 额外字段 | `targets`、`hitboxName`、`size`（查询形状使用的尺寸） |

一个脚本可以返回多个入口，分别填入不同片段的 `Lua Entry`。

```lua
return {
    onEvent = function(self, ctx)
        self.castPosition = ctx.position
    end,
    onHit = function(self, ctx)
        self.lastTargets = ctx.targets
    end,
}
```

### 时间事件与子弹发射

CH0221 站姿和蹲姿普攻的枪口时间事件调用 `CH0221_NormalAttack.lua.txt` 的 `fire`。`SimpleBullet.FireNormalAttack` 读取角色配置上的子弹预制体和命中效果 ID，再调用 `CombatBullet.Spawn` 出池。飞行、射线命中和回收由子弹类负责，命中特效由预制体的 `hitFxTable` 配置。

E、EX 和天赋使用 `CH0221_Skills.lua.txt` 中各自的时间事件入口。脚本通过 `LuaEffectApi.TriggerFromBehavior` 提交效果 ID，`CombatEffectService` 按效果表的 `scriptKey` 执行目标选择和内容逻辑。

### CH0221 战斗粒子

在 `Assets/Prefabs/Unit/Character/Combat/CH0221/CH0221.prefab` 上维护嵌套特效和 Director 绑定。特效默认关闭，激活轨道的停止状态设为 Inactive，防止切换行为后循环粒子继续播放。修改同目录 `Timelines` 后，用这个角色的 Director 和根节点重新导出到 `BehaviorClips`。

- Skill 的起手、蓄力和释放挂 `EX_Root/FX_Local_DM`，手部光效挂 `Bone_Semla`，跟道具在 2.2 秒一起消失。
- EX 的开始、循环和结束挂 `FX_Local_DM`，鼓面挂 `bone_drum_cymbal_01`，双棒分别挂 `bone_drum_stick_l/r`。光圈在 5.167 秒切入收尾，6.167 秒随动作结束。
- Talent 在 0.917 秒启用左棒特效与 `bone_root/prop_root/FX_CH0221_Callsign_01`。星星和圆环采用道具局部轴向，挂到 FX_Local_DM 会落到地面以下。天赋效果仍由时间事件施加。

CH0221 战斗行为均直接切换动画。源动画片段不设淡入或重叠，导出后检查 `crossFadeDuration` 为零。

站姿和蹲姿普攻由 Playback 轨道提供 1.112 倍速，每轮三发。小技能保留 Healing Up 时间事件，EX 的两条事件分别施加糖分和治疗区域。设计与参数见 [[05-玩法设计/CH0221技能设计]]。

战斗镜头下的调整保存在 CH0221 战斗预制体的嵌套实例上。甜点的四层图案用 View 朝向，蓄力特效上移 0.42 个本地单位避开血条。EX 外圈、点阵、扩散波的缩放分别为 0.59、0.78、0.66。鼓面和双棒保持骨骼原比例。替换嵌套预制体后需复查这些覆盖项，见[视频对照记录](<../../production/qa/evidence/2026-12-19-ch0221-video.md>)。

素材来自 `Assets/_Experiment/BAEffects` 的 CH0221 和 Base 子目录，包括导入纹理的 `BAEffectTextureImporter`。这些文件已被战斗预制体直接引用，清理实验目录时需保留依赖。见[验收记录](<../../production/qa/evidence/2026-12-19-ch0221-vfx.md>)。

### GameObject 挂载脚本

通过 **Add Component > Framework > Lua Behaviour** 添加组件，再拖入 `.lua.txt`。脚本返回函数表，组件在 `Awake` 查找并缓存其中定义的生命周期函数。每个组件单独持有 `self`，可通过 `self.gameObject` 和 `self.transform` 访问宿主。组件重新启用时保留 `self`，销毁时释放。

支持 `Awake`、`OnEnable`、`Start`、`FixedUpdate`、`Update`、`LateUpdate`、`OnDisable`、`OnDestroy`。按需实现即可。帧回调的第二个参数为对应的 `deltaTime`，其余回调只接收 `self`。

```lua
return {
    Awake = function(self)
        self.elapsed = 0
    end,
    Update = function(self, deltaTime)
        self.elapsed = self.elapsed + deltaTime
    end,
}
```

## 编辑器：单位行为快捷选择

代码位置：`Assets/Scripts/CSharp/Core/Base/BehaviorEditor/Editor/CoreAuthoring/BehaviorEditorWindow.UnitPicker.cs`（可选 UI）、`BehaviorUnitAssetCollection.cs`（只读收集、精确名称配对）；入口仍为 `Tools > Behavior Editor > Timeline Exporter`。原有 Main/Export/Preview 分工保留，未改变运行时 BehaviorClip 格式。

1. 🖐 展开“单位行为快捷选择（可选）”，拖入场景单位/预制体/UnitConfig SO，按需指定单位资产目录。
2. 🖐 点击“收集 / 刷新单位行为引用（替换列表）”：收集单位层级组件（含非激活）与配置 SO 序列化引用，再补充显式目录下的 TimelineAsset / BehaviorClip。UnitConfig 本身没有 Timeline 表，未被引用的 Timeline 通过单位目录或手动引用补齐。
3. 🖐 展开引用列表，补充、替换或移除资产；支持批量拖入。刷新替换列表，目录外的手动项请在刷新后添加。
4. 🤖 按资产 `Object.name` 精确同名配对，区分大小写；重复对象去重，不同资产同名标记冲突，不猜测后缀、字典键或角色 ID。
5. 🖐 点击配对行“选择”填入旧 Source Timeline / Target BehaviorClip；有效场景单位可作为 Reference Root。预制体和 SO 不自动用于预览根，需指定场景对象。
6. 🖐 用原 Begin Behavior Authoring 编辑，再用 End Editing And Export 导出。

**兼容与防误操作**：快捷区可完全不用，旧手动流程与输出参数保持原样。快捷选择不创建资产、不导出、不创建组件。活动会话或 Play Mode 锁定快捷切换；重名冲突/仅 SO 组禁止快捷选择。仅 Timeline 组会清空旧 Target 并设同名输出名，请确认 Output Folder——该输出路径有同名 SO 时仍按旧规则复用，否则导出时创建。更换单位范围清空快捷列表但不修改旧表单，选择新配对后才切换。

**性能范围**：收集只在按钮触发时执行，配对缓存仅在引用变化/窗口启用时重建；不在重绘时扫描整个项目。序列化 SO 图有循环保护，发现行为资产后不再递归其内部图。显式目录只能选 Assets 子目录，不接受 Assets 根目录。

技术 API 与完整操作说明：`Assets/Technical Documentation/编辑器工具/BehaviorEditor-单位行为快捷选择.md`。
隔离验证脚本：`Assets/Editor/Gameplay/BehaviorEditor/Tests/VerifyBehaviorUnitPicker.cs`（入口 `VerifyBehaviorUnitPicker.Run`）；使用独立 Preview Scene 与唯一临时资产目录，不动真实单位行为资产。编译/脚本跑法见 [[08-踩坑与排查/UnityCLI工作流]]。

## 原生 ActivationTrack / AudioTrack

原生激活、音频轨道已加入既有编译器注册目录，导出为 BehaviorClip 内的 `ActivationTrackData` / `AudioTrackData`，由总执行器自动创建对应执行器。旧动画、事件、Hitbox 与单位快捷选择流程保留；新增轨道需重新导出才写入 SO。

- 🖐 激活轨道绑定单位内 GameObject，音频轨道绑定单位内单一 AudioSource；Reference Root 必须与运行时宿主对应。绑定以相对路径保存，不写入场景对象。
- 🤖 激活片段按区间并集执行，区间外关闭；行为 Stop 执行 Active / Inactive / Revert / LeaveAsIs。重复绑定同对象的激活轨道保留第一条并警告。
- 音频轨道进入片段窗口时向 `AudioManager` 申请挂在宿主下的音源，应用裁切起点、倍速、声像和空间混合。重叠片段分别取得音源。循环片段退出窗口或停止行为时归还，一次性片段实际播完后归还。
- 轨道音量乘以片段音量得到本次播放倍率。管理器用全局音效音量乘以倍率，设置变更时沿用原倍率。详见 [[03-框架/其他基建#音频（AudioManager）]]。
- 激活轨道需要有效路径，激活单位根节点会警告其可能停掉自身 Tick。音频轨道允许缺失绑定，导出时记录警告并保留片段，运行时使用宿主的 Transform。
- 动画化混音参数暂不导出。混入混出曲线保留在导出数据里，池化音源播放时忽略淡入淡出并给出提示。

代码：运行时 `Tracks/ActivationTrack/`、`Tracks/AudioTrack/`；编译器 `TimelineCompilation/ActivationTrack/`、`TimelineCompilation/AudioTrack/`；共享绑定校验 `TimelineCompilation/Core/NativeTrackBindingExportUtility.cs`。
完整 API、使用步骤和限制见 `Assets/Technical Documentation/编辑器工具/BehaviorEditor-原生激活与音频轨道.md`；隔离验证入口 `VerifyBehaviorNativeTracks.Run`。

## 关联

- [[04-模块/GAS-能力与状态机]] —— 谁在何时播哪个 clip
- [[02-流程SOP/SOP-新加角色]] —— 步骤 4 模型预制体（TimelineClips 用户手调）

### 可选震屏轨道

1. 在需要冲击反馈的 Timeline 上添加 `BehaviorTimelineCameraShakeTrack`，创建片段并对齐出力帧。无需绑定相机。通过 BE 重新导出同名 BehaviorClip，运行时随行为时间采样。
2. 首个有效片段通过主相机的 CinemachineBrain 找到当前 CinemachineVirtualCamera。Noise 阶段空闲时自动添加 Basic Multi Channel Perlin，使用仅含横纵位移的轻震配置，静止振幅为 0。后续复用组件。已有配置优先，已有组件缺配置时只在震屏期间借用默认配置。没有可用镜头、组件被禁用或 Noise 阶段另有占用时跳过。
3. 片段默认 0.2 秒，振幅增益 0.08，频率倍率 1。Envelope 横轴为片段归一化进度，最终增益限制在 0 至 0.15。多段同时生效取最强一段的振幅与频率，退出或切镜时归还原值。
4. 目前仅 CH0209 的 EX 在 1.30 至 1.55 秒使用一次，后续命中不重复触发。默认配置使用固定振幅的横向 8 Hz 和纵向 11 Hz 振动，强度随片段曲线衰减。正交相机及有跟随目标的透视相机在可见高度小于 10 个世界单位时等比缩小默认震幅，手工配置保持原有增益计算。见[自动配置验证](<../../production/qa/evidence/2026-12-19-be-shake-auto-noise.md>)和[全景与详情复测](<../../production/qa/evidence/2026-12-19-ch0209-shake.md>)。

### CH0209 战斗表现

战斗预制体通过 BetterHSMAbility_CH0209 绑定自己的角色配置。与 CH0221 共用状态图，不能直接复用已指向其他角色的能力资产。枪口用 fire_01，水柱用 EX_Root/FX_Local_DM，激活轨结束关闭实例。

CH0209 战斗光环由 HaloRoot 上的 HaloHelper 跟随 Bip001 Head，偏移和旋转均以 CH0209 模型根为基准。调整姿态时同步更新绑定值。网格子节点 HaloMesh 保持局部原点，避免使用普攻间隔动画中仍有位移曲线的旧路径 HaloRoot/Hanako_Original_Halo。

CH0209 的普攻在 CharacterUnitConfig 上引用三条 SFX_Hit_Water_Pop，命中存活敌方时随机播放一条，音量倍率为 0.55。声音挂在 AudioManager 的根节点，子弹回池不截断尾音。未配置的角色不播放额外命中声。NormalReload 和 CrouchReload 分别在 0.4 秒播放专属 Cart_01 和 Cart_02，未增加换弹触发条件。

CH0209 小技能的 BE 事件 `pool` 在投掷动作第 68 帧（30 fps，从 0 计，约 2.267 秒）触发 2090202，与初次命中和落地雨声对齐。玩偶第 50 帧离手，技能总长 2.5 秒。进入技能态时，`StartSkillCast` 为要求目标的技能按角色索敌策略取点。CH0209 使用射程内最近敌人的位置。若确认前已无候选，不扣费或启动冷却。确认后 `CastTargetPosition` 独立于普攻目标，敌人移动或退场均不重新选点。落地时 Lua 效果复制该坐标作为减防和 `PlayGroundEffect` 的共同中心，水面离地 0.05 米。退出技能态清除施法快照，已生成的水池独立维持。初次伤害仍经 `skillHit` 命中框。后续进入只减防，离开后在下一次检查解除。半径取自参数表，当前为 3 米，效果持续 20 秒，检查间隔 0.2 秒。

角色预制体的 `GroundFX/Soaked` 默认隐藏，内含 `FX_CH0209_Public_Hit_Start` 和 `FX_CH0209_Public_Debuff_Start`。每米半径的缩放由预制体子节点配置。播放时暂挂到战场的视图根，效果实例释放时隐藏并归还，不随施法者转向。变更时长时应同步核对水波粒子的寿命。

战斗场景的视图根 `UnitViews` 应与战场底面同高。地面特效使用该基准加预制体节点的局部 Y 作为世界高度。`GroundFX/Soaked` 的离地间隙为 0.05，持续水波的根节点和内部 `Pos` 局部 Y 均为 0。半径缩放只改变特效尺寸，高台会自然遮挡水面。

Hitbox 轨道的 maxOverlapResults 是物理查询容量，包含同层场景物体。默认 16，多轨合并导出取最大值。CH0209 的 Skill 和 EX 设为 128。改动后用 BE 重新导出，按目标检查每段实际伤害。见[验收记录](<../../production/qa/evidence/2026-12-19-ch0209-combat.md>)。
