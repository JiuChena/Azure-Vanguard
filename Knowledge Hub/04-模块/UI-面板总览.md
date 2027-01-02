---
tags: [project, ui, panels]
created: 2026-10-14
updated: 2026-12-19
---

# UI 面板总览

代码根：`Assets/Scripts/CSharp/Business/UI/`（Control / View / Module / Item / UIPath）。UI 框架机制见 [[03-框架/UI框架-UISystem]]；新面板流程见 [[02-流程SOP/SOP-新加UI面板]]；模板见 [[06-模板/模板-UI-MVC三件套]]。

## 面板与打开入口

| 面板 | Control（`Panels/Control/`） | UILayer | 打开方式 | 详文 |
|---|---|---|---|---|
| PreloadPanel（启动加载） | PreloadPanel.cs | Top + 3 | `GameStartup` | 本文 §启动流程 |
| HomePanel（主城） | HomePanel.cs | Bot + 1 | 启动或从战斗返回 | [[04-模块/面板-HomePanel]] |
| CombatSelectPanel（出战选择） | CombatSelectPanel.cs | Mid + 1 | 主城出击、结算返回 | 本文 §CombatSelectPanel |
| CharacterListPanel（角色列表） | CharacterListPanel.cs | Mid + 2 | 主城 studentsButton | 本文 §CharacterListPanel |
| CultivatePanel（角色养成） | CultivatePanel.cs | Mid + 4 或 Top + 4 | 主城直达或角色列表进入 | [[04-模块/面板-CultivatePanel]] |
| NoticePanel（提示弹窗） | NoticePanel.cs | System + 2 | 启动后常驻，接收提示 | 本文 §NoticePanel |
| FormationPanel（战备） | FormationPanel.cs | Mid + 5 | 主关卡列表进入 | 本文 §FormationPanel |
| TeamEditPanel（编队编辑） | TeamEditPanel.cs | Top + 10 | 战备面板打开，保留战备实例 | 本文 §FormationPanel |
| LoadingPanel（加载过渡） | LoadingPanel.cs | System + 1 | `LoadingPanel.TrySubmitAsync` | [[03-框架/UI框架-UISystem#游戏内加载过渡]] |
| StatPanel（血条） | StatPanel.cs | Bot + 2 | 由战斗服务打开和关闭 | [[04-模块/战斗框架]] |
| CombatPanel（战场交互） | CombatPanel.cs | Mid + 3 | 由战斗服务打开和关闭 | [[04-模块/战斗框架]] |
| CombatStatePanel（开场与结果） | CombatStatePanel.cs | Top + 2 | 由战斗服务按需打开 | [[04-模块/战斗框架]] |

View 分区脚本在 `Panels/View/<面板名>/`，复用组件在 `Panels/View/Generic/`（GearBar）。通用小组件在 `UI/Item/`（ToggleHelper/ToggleMarkList/SwitchScene/Tag）。

## MVC 三层惯例

| 层 | 位置 | 职责 |
|----|------|------|
| View | `View/<面板名>/` | 纯组件持有者，public 字段挂 UI 引用，**不含逻辑** |
| Control | `Control/<面板名>.cs` | 继承 `PanelBase`，声明 View 字段，数据只从 Model 读 |
| Module | `Module/<面板名>Model.cs` | 展示数据模型；Control 的唯一数据来源，数据源接入后只改这里 |

**架构约定修订（2026-09-28）**：可复用组件（GearBar 类）不受"View 只存引用不含逻辑"约束——更新逻辑写在组件自己的 View 脚本；一次性面板分区 View 仍守旧规。

完整代码骨架与检查单 → [[06-模板/模板-UI-MVC三件套]]。

## 面板共性运作流程（各面板同款，写新面板照抄）

1. **初始化顺序**：`Awake` 调 `EventInit` 注册事件，`Start` 调 `ComponentInit` 初始化组件。打开回调中的 `Bind` 可能先于 `Start`。
2. **事件成对**。`EventInit` 注册，`HidePanel` 先归还条目，`OnDestroy` 注销并调用基类释放作用域。
3. **池化刷新**：动态列表执行 [[_规范/项目规范#动态列表接入细则]]，实际调用见 [[03-框架/对象池-ObjectsPool]]。
4. **Bind 双路径**：`OpenPanel` 回调 + 已开时 `GetPanel` 探测直呼补挂（OpenPanel 重名去重会吞回调）
5. **异步回包竞态**：回包时校验单元格绑定 id 未改绑（池化复用防串数据）
6. **图标加载**。面板通过 `LoadSpriteAsync` 复用单图请求，图集切片由 `GetAtlasSprite` 管理。详见 [[03-框架/资源加载-AddressableManager]]。
7. **文本英文**：面向玩家的文案与项目配置默认英文。明确指定或用户自行配置的内容沿用其约定。
8. **接线**：配置序列化引用，导入后回读检查。动态列表逐个核对空容器和独立模板，见 [[02-流程SOP/SOP-新加UI面板]]。

## Preload 启动流程

启动入口位于 `Business/Startup/`，步骤执行器位于 `Core/Base/Preload/`，职责与目录见 [[03-框架/启动框架-Preloader]]。

`Preload` 场景由 `GameStartup` 调用 `PreloaderService` 初始化 Addressables，执行器从 `Steps` 依次取出 `PreloadStepDefinitionSO` 资产，调用各自的 `RunAsync` 并等待当前步骤完成。SO 保存该步骤的配置，运行期间直接调用现有业务接口。

- `RunAsync` 只接收进度回调。步骤可以上报 0 到 1 的局部进度，或由启动服务在步骤完成后计入总进度。步骤抛出的未处理异常会记录为启动失败，流程停在出错处。
- `Steps` 当前依次为 `PlayerDataPreload`、`PoolPrewarm`、`ConfigPrewarm`、`LuaPrewarm`。启动配置资产位于 `Assets/Configurations/Preload`。拖动资产即可调整执行顺序。在 `Create/Game/Startup` 创建玩家和配置步骤，在 `Create/Framework/Preload` 创建对象池和 Lua 步骤。
- `Steps Before Panel` 默认是 2。前两项准备账号数据并补足对象池，开板后继续执行表和 Lua 预热。见 [[04-模块/玩家数据中心]]。
- 在 `LuaPrewarm.asset` 的 `Scripts` 列表拖入 `.lua.txt`。脚本从上到下执行，顶层指令执行完即视作该项完成。空列表直接通过，单项报错记录脚本名和序号后继续执行。
- 启动器直接更新 `PreloadPanel` 的进度。预热完成且收到 `AddDisplayFinishedListener` 的开场完成通知后加载 `Home`。确认场景激活后，启动器关闭启动面板并打开 `HomePanel`。

## GearBar（自管理复用组件，2026-09-28 重构定稿）

代码位置：`Panels/View/Generic/GearBar.cs`（原 `GearBarInit` 扩展类已删除）。挂上即工作，宿主面板零接线：

- Awake 绑默认按钮（设置/回主页 TODO log 占位；**信用点/星光石加号 = 调试期添加模式** `InventoryManager.AddItem(Gold/StarlightStone, 数量)`，单次数量 Inspector 字段 `moneyAddAmount=10000`/`starLightStoneAddAmount=1000` 可配；体力加号 TODO log，体力域暂缓；BindDefault 空引用防御）
- OnEnable 注册 `BagUpdated` 并首刷货币文本（体力 0 占位）、OnDisable 反注册
- `RefreshCurrencyTexts()` 和 `RegisterReback(Reback)` 为实例方法。战备页的返回按钮交给本面板的 `Reback`。
- **HomePanel_Status 仍是独立分区未并入 GearBar（归并待拍板）**，但主城添加模式已于 2026-10-06 在 Control 接线（字段名注意：主城 View 是小写 `starlightStoneAddButton`，GearBar 是大写 L）

## FormationPanel（战备界面）

`CombatSelectPanel` 在打开回调中调用 `FormationPanel.Initialize(stageId)`。回退时返回原选关实例，出击时把关卡 ID 和当前编队快照交给 `CombatService`。

- `LeftBar/Scroll View/Viewport/Content`：预制体内固定六个编队页签，点击刷新对应的八个槽位。
- `CHTeam-1/CHTeam-2` 分别承载槽位 1–4、5–8 的模型与信息，两组只显示一组；`Bot/TeamOtherList` 显示另一组的头像、等级、星级和角色定位，使用 `LeftBar/SwitchCHPage`（`ChangePage`）切换。底部列表的布局可以从右向左适配，但逻辑槽位始终按画面从左到右排列为 1、2、3、4 或 5、6、7、8。大小槽位都固定保留，空位仅显示槽内的 `Empty`，有角色时显示信息栏（大槽 `CHInfo`、小槽 `Display`）。
- `RightBar/TeamEdit` 在 Top 层打开独立的 `TeamEditPanel`。战备面板及模型预览保持激活，由编辑面板的全屏遮罩拦截指针。编辑面板接收当前编队索引，复用既有仓库、配置表和 `FormationTeamManager`。关闭、完成或按 ESC 时只收起编辑面板，原战备实例刷新当前槽位和模型，保留原页签。
- 独立编辑页使用 `TeamEditPanel.prefab` 的布局。右侧候选名单、左上角色详情和底部八槽的头像都使用预制体原配的 `CHAvatar_Small_{unitId}`，不回退到其他头像版式。
- 右侧名单复用条目自带的 `Button`：点击查看角色，同时加入或移出编队；编队满八人时点击未入队角色只查看。选中和槽位号按存档刷新，不为条目额外挂 `Toggle`。
- 右侧名单从 `TeamEditRosterItem` 独立预制体对应的池取条目，固定八个编队槽继续使用面板内的槽位。
- 编队编辑内容容器以 `2670 × 1200` 为参考分辨率，整体按 `min(当前宽 / 2670, 当前高 / 1200)` 等比缩放。容器的本地倍率扣除共享 Canvas 已施加的倍率，根遮罩与其他面板保持不变。
- 技能与装备仍由原有两个单选页签切换。装备页的前三格对应当前角色穿戴的三个饰品，图标在预制体原框内等比显示。第四格仅保留节点，不显示、不绑定；角色专属武器不占饰品格。
- 动态素材沿用既有 Addressables 分组与标签。头像用 `Sprite-Character-Avatar-Small` / `CHAvatar_Small`，技能图标用 `Sprite-Character-Skill-Icon` / `CHSkillIcon`，饰品图标用 `Sprite-ItemIcon-Trinket` / `Trinket`，定位图集用 `Tag`。单图和图集均归 `TeamEditPanel.ResourceScope`。若完成时原组已关闭，加载请求自行归还句柄。配置表的字节资源读完即释放，表数据由 `ConfigLoader` 缓存。
- 战备角色模型由独立 Addressables 组 `Prefab-Unit-Character-Formation` 提供，按角色 ID 和 `Formation` 标签定位。战备 Variant 沿用角色模型和轨道绑定，移除培养页转向组件，改挂 `FormationModelDisplay`；显示时播放 Director 上配置的正面 `Stat` Timeline，可切换 Timeline，不修改朝向。
- 战备模型由 Canvas 外独立场地上的单台透视相机渲染到透明 RT，前后四槽与编队切换共用相机和纹理。场地按面板方向偏移出主镜头，不继承 Canvas 缩放；原 `LayerInBGUI` 挂点只决定各槽的位置和固定朝向，模型保留预制体缩放，画面中的大小由预览相机取景控制。RT 通过底图上方、槽位信息下方的 `ModelPreview` 绘制，参与原有 Canvas 排序；隐藏面板时停用场地，关闭时销毁场地并释放 RT，不改变 LoadingPanel 或共享 Canvas 的管理方式。
- 战备 RT 依赖 Alpha 做 UI 合成。General Toony 的不混合描边通道保留材质描边 RGB，但输出不透明覆盖，避免旧材质的描边颜色 Alpha 为零时轮廓消失。
- General Toony 的 `ScreenNormalPixels` 模式沿网格平滑法线在屏幕上的投影方向外扩，以材质像素宽度和顶点色尖端权重定幅。战备预览相机绘制期间用 `RawImage` 的最终显示尺寸，避免 RT 降采样让描边变粗；普通相机沿用自身画幅。
- CH0209、CH0221 的选关、培养和战备模型共用各自的非战斗材质，脸、身体和头发按夏的 `ScreenNormalPixels` 设为 1.5 像素。战斗预制体单独引用 `Assets/Art/Materials/Combat/<角色 ID>/` 中的材质，按花子的 `WorldNormal` 设置脸和身体 0.2、头发 0.3、距离自适应系数 0.4。战斗详情镜头仍使用场上模型。两套共用贴图，调节时检查预制体的实际引用。
- `Bot/Combat/Button` 走原有编队校验及 LoadingPanel 入战流程。拖拽换位通过 `CharacterInformation` 查找槽位并交换存档数据，不修改布局位置。
- `TeamEffect`、`SupportSkills` 和 `EnemyInfo` 保留面板预留入口，未接入新业务。

## CharacterListPanel（角色列表面板，2026-10-06）

主城 `studentsButton` 通过 `OpenPanel<CharacterListPanel>(UIPath.CHARACTERLISTPANEL, UILayer.Mid, 2, rebackPanel: this)` 打开角色列表。列表项点击进入 [[04-模块/面板-CultivatePanel]]。

- **MVC**：`Control/CharacterListPanel.cs`（PanelBase）+ `View/CharacterList/CHListView.cs`（挂 CHList 页根：scrollContent + sortType）+ `View/CharacterList/CHListItem.cs`（列表项卡片纯引用：rarityBg/iconImg/nameText/levelText）；列表项预制体 `CHListItem.prefab`（215×245，按 Content 格子尺寸生成，字体取面板 Title）
- **数据链**：`CharacterWarehouseManager.Snapshot()` × `CharacterTable`（ConfigLoader 直载，表系统首个 UI 消费者）→ 名字/`Lv.{level}`/稀有度底图（rarityBgs 下标=稀有度-1，与 HomePanel 名片同口径）。角色列表用 `CHAvatar_Collection_<unitId>`，战备底栏和编队编辑的小头像使用 `CHAvatar_Small_<unitId>`。
- **行为**。排序下拉框支持 Default、Rarity、Level。角色获取及成长广播驱动列表刷新，销毁时退订。返回按钮绑定 `Reback`。
- **池化刷新**。独立卡片模板不预填角色。首次加载和排序重绑都从模板恢复默认底图，配置了稀有度图时优先使用配置。归池清空头像并递增绑定版本，加载完成时同时核对面板、版本和角色编号。
- **点击入口**。`OpenCultivate(unitId)` 复用已打开的养成面板，或在 `UILayer.Top, 4` 打开新实例并绑定角色。
- **接线**。CHListItem 预制体保存底图、头像、名字、等级、星标、星数和按钮七项引用。磁盘引用正确但 Inspector 读空时，重新导入该预制体并检查运行实例。

## CombatSelectPanel（出战选择，2026-10-13 前后落地）

`CombatSelectPanel` 从 `StageTable` 按顺序建立关卡列表，由 `StageProgressManager.IsCleared` 判定下一关是否解锁。选择关卡时传递本次关卡 ID。战斗结束后 `CombatService` 打开大厅和选关，调用 `EnterMainStagePage()`。返回时先退到出击菜单，再回大厅。

`S-Rank Progress` 显示历史最高评级为 S 的关卡数和当前关卡总数。章节完成标记在列表非空且每关都已通关时点亮。无评级通关同样解锁下一关并计入章节完成，不增加 S 级计数。

## NoticePanel（提示弹窗）

`Control/NoticePanel.cs` + `View/Notice/NoticePanelView.cs`。系统级提示通道：服务层拒绝类提示走 `NoticeRequested`（TrinketManager "Already worn" 先例），面板负责展示。

## 旧版式经验（HomePanel_Temp 迁移时仍适用）

- 页签切换：`Panels` 直接子节点才是可切换面板（子节点名 = ToggleHelper 的 `eventParameter`）；不能用 `GetComponentsInChildren<GameObject>`（GameObject 不是 Component，直接抛 ArgumentException）
- 初始 isOn 的页签不会触发 ToggleHelper 状态变化事件，需手动同步一次
- 旧版式根节点 `HomePanel_Temp` 暂留参考，删除时机由用户定

## 关联

- [[04-模块/面板-CultivatePanel]] / [[04-模块/面板-HomePanel]] —— 两复杂面板专篇
- [[08-踩坑与排查/池化与UI]] —— 池化/缩放/Canvas 坑汇总
