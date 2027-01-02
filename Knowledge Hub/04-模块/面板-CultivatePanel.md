---
tags: [project, ui, cultivatepanel]
created: 2026-10-14
updated: 2026-12-13
---

# 面板-CultivatePanel（角色养成面板）

主城直达养成时使用 `UILayer.Mid, 4`。从 `CharacterListPanel` 进入时使用 `UILayer.Top, 4` 并回传角色 ID。养成服务见 [[04-模块/角色养成系统]]，共性流程见 [[04-模块/UI-面板总览]]。

## MVC 构成

- **Control**：`Control/CultivatePanel.cs`（PanelBase）
- **Model**：`Module/CultivatePanelModel.cs`——UnitId/Row/Entry/Stats + LevelCap/ExpToNext/ExpProgress 计算属性，Control 选中后填充
- **View**（`View/CultivatePanel/`）：`CultivatePanelView`（根汇总）/ `CultivateCharacterBarView`（content+模板）/ `CultivateCharacterItem`（toggle/icon/markList/**unitId**——池化单元格必须自带绑定数据）/ `CultivateStatPageView`（名字/星级×5/等级/经验条/职业/7 属性格/Up/Fill/InputField/Upgrade）/ `CultivateCharacterDisplayView` + `CultivateModelDisplay`（模型展示，pages 数组下标即页号）/ `CultivateWeaponPageView` / `CultivateTrinketPageView`（+ TrinketBagView/TrinketSlotView/TrinketBagItemView/TrinketFilterItemView）/ `CultivateAbilityPageView`

## 数据链

`CharacterProgressionManager.EnsureReadyAsync` 准备配置。控制层按仓库条目与 `CharacterTable` 选择角色，`RefreshStatNumbersAsync` 调用 `CalculateStatsAsync` 结算生命、攻击、防御、充能、暴击率、暴击伤害、伤害加成。仅当前角色的最新请求可以更新数值。

## 关键机制

- **角色选择列表**：从独立预制体经 ObjectsPool 取用，按局部坐标挂接容器。Toggle 互斥由 Control 调用 `SetIsOnWithoutNotify` 维护，取消选中时弹回。
- **Bind 双路径**：OpenPanel 回调（Start 前仅记录，InitAsync 按此选中）；面板已开时 `GetPanel` 探测后直呼补挂（OpenPanel 重名去重会吞回调）
- **角色与武器成长**。喂养页暂存选中的经验材料，确认后由养成服务统一扣耗和结算。达到阶段上限后按配置显示突破消耗。成功通知在两个数据域都保存后发布。
- **换装**。选择饰品格与背包款式后只调用 `TrinketManager.SwapTrinketAtSlot`。收到 `TrinketUpdated` 时刷新在穿列表、背包和七项属性，保留当前模型、选中角色和喂养暂存。见 [[04-模块/饰品系统]]。
- **角色名**。使用 `CharacterTable` 的 `Name`。CHName 在 28 至 45 号之间单行适配，避免长名挤入星级。武器图标和饰品图标通过 `LoadSpriteAsync` 按面板复用，属性与标签切片由面板统一销毁。
- **透明服装**。CH0209 的两个非战斗预制体共用展示材质。该材质关闭 UnitContourMask，避免叠加相机的描边深度遮挡稍后绘制的透明面。战斗材质保留该通道。

## 接线（AgentScripts 幂等）

`AgentScripts/SetupCultivatePanel.cs`（挂 View+Control 回读全 True）；`WireCultivatePanelAtlas.cs`（avatarAtlas 补接）；`WireCultivateAbilityPage.cs`（Ability 页）；`WireCultivateModelChain.cs` / `SetupCh0209ModelPrefab`（模型展示链，新角色复制改路径）。

两处层级坑（以 dump 缩进为准别想当然）：经验条 Fill 实际在 `Progress/BG/Fill`（不是 Progress 直下）；`InputField (TMP)` 嵌在 `Text (TMP)` 标签节点内（"Upgrade From Lv.{0}[输入框]" 内联式样）。

## 关联

- [[04-模块/角色养成系统]] —— 服务层/公式/表
- [[04-模块/饰品系统]] —— Trinket 页数据源
- [[03-框架/对象池-ObjectsPool]] —— 动态列表用法
