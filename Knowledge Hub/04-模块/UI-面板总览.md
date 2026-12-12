---
tags: [project, ui, panels]
created: 2026-10-14
updated: 2026-10-14
---

# UI 面板总览

代码根：`Assets/Scripts/CSharp/Bissness/UI/`（Control / View / Module / Item / UIPath）。UI 框架机制见 [[03-框架/UI框架-UISystem]]；新面板流程见 [[02-流程SOP/SOP-新加UI面板]]；模板见 [[06-模板/模板-UI-MVC三件套]]。

## 面板清单（2026-10-14）

| 面板 | Control（`Panels/Control/`） | UILayer | 打开方式 | 详文 |
|---|---|---|---|---|
| PreloadPanel（启动加载） | PreloadPanel.cs | Top | `Preloader.Start` 首开 | 本文 §启动流程 |
| HomePanel（主城） | HomePanel.cs | —（prefab 加载） | 场景激活后打开 | [[04-模块/面板-HomePanel]] |
| CombatSelectPanel（出战选择） | CombatSelectPanel.cs | — | 菜单栏 combat 入口 | 本文 §CombatSelectPanel |
| CombatReadinessPanel（战备） | Control 根挂（场景常驻 Preload.unity） | — | 尚未走 PanelManager 流程 | 本文 §CombatReadinessPanel |
| CharacterListPanel（角色列表） | CharacterListPanel.cs | Mid | 菜单栏 cultivated 入口 | 本文 §CharacterListPanel |
| CultivatePanel（角色养成） | CultivatePanel.cs | Top | 列表项点击 | [[04-模块/面板-CultivatePanel]] |
| NoticePanel（提示弹窗） | NoticePanel.cs | — | 代码请求（如 TrinketManager 拒绝提示） | 本文 §NoticePanel |
| FormationPanel（战备/编队） | FormationPanel.cs | Addressables: FormationPanel | 已接入 | 本文 §FormationPanel |
| TeamEditPanel（独立编队编辑） | TeamEditPanel.cs | Addressables: TeamEditPanel | 已接入 | 本文 §FormationPanel |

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

1. **初始化顺序**：`ComponentInit`（缓存组件）→ `EventInit`（注册事件+按钮）→ `Bind`（接数据）
2. **事件成对**：`EventInit` 注册 ↔ `OnDestroy` 反注册（PanelBase 无 onClose 钩子，用 OnDestroy + base 释放 ResourceScope）
3. **池化刷新**：列表项不 Destroy——旧 Item 全部回池（立即移出内容区）→ 新排序逐个 `Get`+FillCell；Get 后强制 `localScale=one`；监听 `RemoveAllListeners` 后重绑（见 [[03-框架/对象池-ObjectsPool]] 四铁律）
4. **Bind 双路径**：`OpenPanel` 回调 + 已开时 `GetPanel` 探测直呼补挂（OpenPanel 重名去重会吞回调）
5. **异步回包竞态**：回包时校验单元格绑定 id 未改绑（池化复用防串数据）
6. **图标加载**：统一 IconLibrary（[[03-框架/资源加载-AddressableManager]]），取不到保留场景默认图
7. **文本英文**：代码流向 .text 的字符串一律英文（字体缺中文字形）；配置表/SO 来源的显示名除外
8. **接线**：预制体引用不手拖，走 AgentScripts 幂等脚本 SerializedObject 绑定 + 盘上回读断言（[[06-模板/模板-AgentScripts]]）

## Preload 启动流程

`Preloader.Start` → `PanelManager.OpenPanel<PreloadPanel>`（Top 层）→ **开场动画（Animator 默认状态，驱动溶解材质）播完后** → `LoadSceneManager.LoadSceneAsync(Home)` → 场景激活后打开 HomePanel。

- 加载开始时机由 `PreloadPanel.AddDisplayFinishedListener` 控制：面板在 `OnUpdate` 检测 Animator 默认状态（离开该状态或 normalizedTime ≥ 1 即完成），无 Animator 时兜底立即放行
- 加载进度经 `EventNames.LoadSceneProgress` 广播，PreloadPanel 刷新进度文本；进度满 → `ClosePanel`（退出动画 + `CloseDelay` 延迟销毁）
- 注意 `PanelManager.OpenPanel` 的 callback 是 `DisplayPanel()` 后同帧触发的，**不能**当"动画播完"用
- 新账号初始化：`Preloader.Start` 在 `MessageTool.Init()` 后、任何 UI 读档前调用 `PlayerDataCenter.EnsureNewAccountDefaults()`（[[04-模块/玩家数据中心]]）

## GearBar（自管理复用组件，2026-09-28 重构定稿）

代码位置：`Panels/View/Generic/GearBar.cs`（原 `GearBarInit` 扩展类已删除）。挂上即工作，宿主面板零接线：

- Awake 绑默认按钮（设置/回主页 TODO log 占位；**信用点/星光石加号 = 调试期添加模式** `InventoryManager.AddItem(Gold/StarlightStone, 数量)`，单次数量 Inspector 字段 `moneyAddAmount=10000`/`starLightStoneAddAmount=1000` 可配；体力加号 TODO log，体力域暂缓；BindDefault 空引用防御）
- OnEnable 注册 `BagUpdated` 并首刷货币文本（体力 0 占位）、OnDisable 反注册
- `RefreshCurrencyTexts()` / `RegisterGoBack(action, hint)` 为实例方法；**RegisterGoBack 已收窄单参数**（2026-10-14）
- CombatReadinessPanel 只剩 `RegisterGoBack` 一行接线
- **HomePanel_Status 仍是独立分区未并入 GearBar（归并待拍板）**，但主城添加模式已于 2026-10-06 在 Control 接线（字段名注意：主城 View 是小写 `starlightStoneAddButton`，GearBar 是大写 L）

## FormationPanel（战备界面）

`CombatSelectPanel` 通过 PanelManager 打开 Addressables 的 `FormationPanel` 预制体；返回原选关面板。

- `LeftBar/Scroll View/Viewport/Content`：编队单选页签，按已有样式补齐至存档定义的六套编队，点击刷新八个槽位。
- `CHTeam-1/CHTeam-2` 分别承载槽位 1–4、5–8 的模型与信息，两组只显示一组；`Bot/TeamOtherList` 显示另一组的头像、等级、星级和角色定位，使用 `LeftBar/SwitchCHPage`（`ChangePage`）切换。底部列表的布局可以从右向左适配，但逻辑槽位始终按画面从左到右排列为 1、2、3、4 或 5、6、7、8。大小槽位都固定保留，空位仅显示槽内的 `Empty`，有角色时显示信息栏（大槽 `CHInfo`、小槽 `Display`）。
- `RightBar/TeamEdit` 打开独立的 `TeamEditPanel`，面板接收当前编队索引并直接复用既有仓库、配置表和 `FormationTeamManager`；关闭或完成后战备面板刷新当前槽位和模型展示。
- 独立编辑页使用 `TeamEditPanel.prefab` 的布局。右侧候选名单、左上角色详情和底部八槽的头像都使用预制体原配的 `CHAvatar_Small_{unitId}`，不回退到其他头像版式。
- 技能与装备仍由原有两个单选页签切换。装备页的前三格对应当前角色穿戴的三个饰品，图标在预制体原框内等比显示。第四格仅保留节点，不显示、不绑定；角色专属武器不占饰品格。
- 动态素材沿用既有 Addressables 分组与标签：头像 `Sprite-Character-Avatar-Small` / `CHAvatar_Small`，技能图标 `Sprite-Character-Skill-Icon` / `CHSkillIcon`，饰品图标 `Sprite-ItemIcon-Trinket` / `Trinket`，定位图集 `Tag`。单图和 `Tag` 图集均绑定 `TeamEditPanel.ResourceScope`；关闭面板后由作用域释放。若图集加载与关板竞态，迟到的租约会显式归还。配置表通过共享 `DataTableManager` 加载，字节资源读完即释放，表数据作为共享缓存保留。
- `Bot/Combat/Button` 走原有编队校验及 LoadingPanel 入战流程。拖拽换位通过 `CharacterInformation` 查找槽位并交换存档数据，不修改布局位置。
- `TeamEffect`、`SupportSkills` 和 `EnemyInfo` 保留面板预留入口，未接入新业务。

## CharacterListPanel（角色列表面板，2026-10-06）

主城菜单栏"培养"入口 → `PanelManager.OpenPanel<CharacterListPanel>(UIPath.CHARACTERLISTPANEL, UILayer.Mid)`；Addressables 组 Prefab-UI-Panels-Normal（地址 `CharacterListPanel`，预制体 `Prefabs/UI/Character/`）。养成 UI 第一层；列表项点击进 CultivatePanel（[[04-模块/面板-CultivatePanel]]）。

- **MVC**：`Control/CharacterListPanel.cs`（PanelBase）+ `View/CharacterList/CHListView.cs`（挂 CHList 页根：scrollContent + sortType）+ `View/CharacterList/CHListItem.cs`（列表项卡片纯引用：rarityBg/iconImg/nameText/levelText）；列表项预制体 `CHListItem.prefab`（215×245，按 Content 格子尺寸生成，字体取面板 Title）
- **数据链**：`CharacterWarehouseManager.Snapshot()` × `CharacterTable`（DataTableManager 直载，表系统首个 UI 消费者）→ 名字/`Lv.{level}`/稀有度底图（rarityBgs 下标=稀有度-1，与 HomePanel 名片同口径）。角色图标 = 小头像 `IconLibrary.GetCharacterAvatarAsync(VariantSmall, unitId)`
- **行为**：排序下拉框（Default/Rarity/Level，选项运行时填充，变更重刷）；仓库事件（CharacterAcquired/CharacterDataUpdated）→ 列表自动跟随，OnDestroy 反注册；GearBar `RegisterGoBack` → ClosePanel
- **池化刷新**：见"共性运作流程"第 3 条（本面板是先例出处）
- **点击入口**：列表项 → `OpenCultivate(unitId)`——先 `GetPanel<CultivatePanel>` 探测（已开直接 `Bind(unitId)` 补挂），未开则 `OpenPanel<CultivatePanel>(UIPath.CULTIVATEPANEL, UILayer.Top, p => p.Bind(unitId))`
- **接线**：`AgentScripts/SetupCharacterListPanel.cs`（幂等）——生成 cell 预制体 + LoadPrefabContents 挂 CHListView/CharacterListPanel 并回写 gearBar/chListView/itemPrefab/avatarAtlas（Control 私有字段走 SerializedObject）

## CombatSelectPanel（出战选择，2026-10-13 前后落地）

`Control/CombatSelectPanel.cs` + View 五件（`View/CombatSelectPanel/`：CombatSelectPanelView / CombatSelectMainPageView / CombatSelectMainStagePageView / CombatSelectLevelItemView / CombatSelectCharacterAgent）。接线脚本 `AgentScripts/SetupCombatSelectPanel.cs`。关卡/出战玩法层未建，面板结构先行。

## NoticePanel（提示弹窗）

`Control/NoticePanel.cs` + `View/Notice/NoticePanelView.cs`。系统级提示通道：服务层拒绝类提示走 `NoticeRequested`（TrinketManager "Already worn" 先例），面板负责展示。

## 旧版式经验（HomePanel_Temp 迁移时仍适用）

- 页签切换：`Panels` 直接子节点才是可切换面板（子节点名 = ToggleHelper 的 `eventParameter`）；不能用 `GetComponentsInChildren<GameObject>`（GameObject 不是 Component，直接抛 ArgumentException）
- 初始 isOn 的页签不会触发 ToggleHelper 状态变化事件，需手动同步一次
- 旧版式根节点 `HomePanel_Temp` 暂留参考，删除时机由用户定

## 关联

- [[04-模块/面板-CultivatePanel]] / [[04-模块/面板-HomePanel]] —— 两复杂面板专篇
- [[08-踩坑与排查/池化与UI]] —— 池化/缩放/Canvas 坑汇总
