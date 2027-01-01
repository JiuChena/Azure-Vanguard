using Business.Combat;
using Core.Base.GAS;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Core.Base;
using Business.Gameplay.GAS;
using Business.Gameplay.GAS.Buff;
using Business.Gameplay.GAS.Display;
using Business.Gameplay.Battle;
using Business.Gameplay.Player;
using Business.Gameplay.Unit;
using TMPro;
using UnityEngine;
using UnityEngine.U2D;
using UnityEngine.UI;

namespace Business.UI
{
    /// <summary>
    /// Controls the selected unit's details page within CombatPanel.
    /// </summary>
    public class UnitStatPanel : MonoBehaviour
    {
        private const string EffectPool = nameof(UnitStatPanel) + "_EffectItem";
        private const string TagPool = nameof(UnitStatPanel) + "_TagItem";

        // buff 影响行的数值高亮色（Modified 行）
        private static readonly Color BuffHighlightColor = new Color(1f, 0.9f, 0.25f);

        [Header("View")]
        [Tooltip("副面板视图（SetupUnitStatPanel 接线；缺 View 停摆不报错刷屏）")]
        [SerializeField] private UnitStatPanelView view;

        [Header("Shared Unit Details")]
        [Tooltip("角色标签单元格预制体（培养面板 chTagPrefab 同款 TagItem.prefab，SetupUnitStatPanel 抄引用）")]
        [SerializeField] private GameObject chTagPrefab;

        // Tag 图集地址（定位小图标 Tag_Small_* / 标签图 Tag_<名> 切片所在，与培养面板同口径）
        private const string TagAtlasAddress = "Tag";

        // Tag 图集加载任务（去重：同一次刷新只发一次加载）；失败清任务下次刷新重试
        private Task<SpriteAtlas> tagAtlasTask;

        // Tracks whether the details page owns the current open interaction.
        private bool open;

        private const string DetailsPauseSource = nameof(UnitStatPanel) + ".Details";
        private int pausedBattleSession;

        // 单位实例与刷新批次共同区分重开、切回同一角色和同编号敌人。
        private BattleUnitState selectedUnit;
        private int selectionVersion;

        // Warehouse level of the selected character. Other units use a plain name.
        private int selectedCharacterLevel;

        // The regular HUD page shown when the unit details are closed.
        private GameObject normalPage;
        private CombatPanel owner;

        // Original text colors for the bound stat rows, used to restore non-modified values.
        private Color[] rowNormalColors;

        // 已渲染的 Effect 页签名（当前 active buffs 的 BuffId 序列含叠层；变化才 reconcile）
        private string lastEffectSignature;

        // 池化中的 buff 行绑定（EffectItemView，EffectItem 预制体挂的 ItemView）
        private readonly List<EffectItemView> effectRows = new List<EffectItemView>();

        // Buff 行模板缺失告警只报一次
        private bool effectTemplateWarned;

        private int effectRowsVersion;

        /// <summary>面板当前是否打开（CombatPanel 探针据此决定是否接点击）。</summary>
        public bool IsOpen => open;
        private static UnitStatPanel visibleDetails;
        internal static bool HasVisibleDetails => visibleDetails != null;

        #region 生命周期

        private void Awake()
        {
            if (view == null) view = GetComponent<UnitStatPanelView>();
            if (view == null)
            {
                Debug.LogError("[UnitStatPanel] 缺 UnitStatPanelView，副面板停摆。", this);
                enabled = false;
                return;
            }
            view.EnsureBindings();

            // Capture each bound row's prefab color before rendering any modifiers.
            rowNormalColors = new Color[view.StatRowValues.Length];
            for (int i = 0; i < rowNormalColors.Length; i++)
            {
                rowNormalColors[i] = view.StatRowValues[i].color;
            }

            WireTabs();
            if (view.CloseBtn != null) view.CloseBtn.onClick.AddListener(Close);
        }

        private void OnEnable()
        {
            if (open) SuppressHud();
        }

        private void OnDisable()
        {
            // The parent panel can be hidden or destroyed without calling the details close button.
            if (open) Close();
            if (visibleDetails != this) return;
            visibleDetails = null;
            if (StatPanel.Current != null) StatPanel.Current.SetHudVisible(true);
        }

        private void SuppressHud()
        {
            if (visibleDetails == this) return;
            visibleDetails = this;
            if (StatPanel.Current != null) StatPanel.Current.SetHudVisible(false);
        }

        private void OnDestroy()
        {
            if (view != null && view.CloseBtn != null) view.CloseBtn.onClick.RemoveListener(Close);
            if (ObjectsPool.Existing is ObjectsPool pool)
            {
                pool.Clear(EffectPool);
                pool.Clear(TagPool);
            }
            tagAtlasTask = null;
        }

        #endregion

        #region 显隐与点击

        /// <summary>
        /// 逐帧（面板打开时）：点单位 → 重选中（切单位刷技能）；点空白 → 清选中并关闭；
        /// 无战斗/失去选中 → 关闭。头部 + 字段每帧刷新。
        /// </summary>
        private void Update()
        {
            if (!open) return;

            BattleSelection selection = BattleSelection.Current;
            if (selection == null || !selection.HasSelection)
            {
                Close();
                return;
            }

            if (CombatSelectionPicker.TryPick(out BattleUnitState unit, out GameObject picked))
            {
                selection.Select(unit, picked);
            }
            else if (CombatSelectionPicker.IsWorldClick())
            {
                selection.Clear();
                Close();
                return;
            }

            RefreshReadout();
        }

        /// <summary>
        /// 点击探针（CombatPanel.OnUpdate 恒活宿主调用）：面板关闭时，左键命中单位 → 选中并打开。
        /// 面板打开时不处理（本组件 Update 接管点击）。
        /// </summary>
        public void PollOpenClick()
        {
            if (open) return;
            BattleSelection selection = BattleSelection.Current;
            if (selection == null) return;
            if (!CombatSelectionPicker.TryPick(out BattleUnitState unit, out GameObject picked)) return;

            selection.Select(unit, picked);
            Open();
        }

        /// <summary>接入战斗面板和普通 HUD，初始收起单位详情。</summary>
        internal void InitializePages(CombatPanel panel, GameObject hudPage)
        {
            owner = panel;
            normalPage = hudPage;
            gameObject.SetActive(false);
        }

        /// <summary>Shows details in place of the regular HUD and pauses combat.</summary>
        public void Open()
        {
            if (open) return;
            open = true;
            if (normalPage != null) normalPage.SetActive(false);
            gameObject.SetActive(true);
            if (isActiveAndEnabled)
            {
                SuppressHud();
                pausedBattleSession = CombatService.Instance.RequestPause(DetailsPauseSource);
            }
            selectedUnit = null;
            SynchronizeTabs();
            RefreshReadout();
        }

        /// <summary>Restores the regular HUD and the previous pause state, keeping the selected unit.</summary>
        public void Close()
        {
            if (!open) return;
            open = false;
            selectionVersion++;
            selectedUnit = null;
            lastEffectSignature = null;
            ClearEffectRows();
            ClearTagContent();

            if (pausedBattleSession != 0)
            {
                if (CombatService.TryGetExisting(out var battle))
                    battle.ReleasePause(DetailsPauseSource, pausedBattleSession);
                pausedBattleSession = 0;
            }

            gameObject.SetActive(false);
            if (normalPage != null) normalPage.SetActive(true);
        }

        #endregion

        #region Tab 页切换

        // 三 Toggle → 三页；手动互斥（ToggleGroup 存在时已互斥，SetIsOnWithoutNotify 为无操作兜底）
        private void WireTabs()
        {
            Toggle[] toggles = view.PageToggles;
            if (toggles == null) return;
            for (int i = 0; i < toggles.Length; i++)
            {
                Toggle toggle = toggles[i];
                if (toggle == null) continue;
                int index = i;
                toggle.onValueChanged.AddListener(on => { if (on) ActivateTab(index); });
            }
        }

        // 打开时按 Toggle 现状同步页显隐；全关时强制回第一页（Stat）
        private void SynchronizeTabs()
        {
            Toggle[] toggles = view.PageToggles;
            for (int i = 0; i < toggles.Length; i++)
            {
                if (toggles[i] != null && toggles[i].isOn)
                {
                    ActivateTab(i);
                    return;
                }
            }

            if (toggles.Length > 0 && toggles[0] != null) toggles[0].SetIsOnWithoutNotify(true);
            ActivateTab(0);
        }

        // 页显隐 + 兄弟页互斥（切到 index 时其余 Toggle 置 Off，ToggleGroup 在时无操作）
        private void ActivateTab(int index)
        {
            Toggle[] toggles = view.PageToggles;
            GameObject[] roots = view.PageRoots;
            if (toggles != null)
            {
                for (int i = 0; i < toggles.Length; i++)
                {
                    if (i == index || toggles[i] == null) continue;
                    if (toggles[i].isOn) toggles[i].SetIsOnWithoutNotify(false);
                }
            }
            for (int i = 0; i < (roots != null ? roots.Length : 0); i++)
            {
                SetPageActive(i, i == index, roots);
            }
        }

        private void SetPageActive(int index, bool active, GameObject[] roots)
        {
            if (roots == null || index < 0 || index >= roots.Length || roots[index] == null) return;
            if (roots[index].activeSelf != active) roots[index].SetActive(active);
        }

        #endregion

        #region 数据刷新

        // 头部 + 字段逐帧：选中视图 → GAS → Display 数据 → BuildModel → 渲染（值未变不重写）
        private void RefreshReadout()
        {
            BattleSelection selection = BattleSelection.Current;
            if (selection == null || !selection.HasSelection) return;
            BattleUnitState unit = selection.SelectedUnit;
            if (unit == null) return;
            if (selectedUnit != unit) RefreshSelection(unit);

            // Effect 页（buff 行）独立于 Display 键（Buff 能力只等 BattleUnit+Stat 双键，可能先就绪）
            RefreshEffectPage();

            DisplayRuntimeData displayData = null;
            GameObject selectedView = selection.SelectedView;
            if (selectedView != null)
            {
                // GetComponentInParent：命中视图可能是子骨骼节点（CH0221 碰撞体在 Bip001 Pelvis 上），GAS 在根——
                // 从命中节点沿父链上溯找根上的 GAS，否则子节点拿不到能力组件面板恒 Not ready（2026-10-27 修）
                GameplayAbilitySystem gas = selectedView.GetComponentInParent<GameplayAbilitySystem>();
                if (gas != null && gas.OwnerContext != null)
                {
                    gas.OwnerContext.TryGet(out displayData);
                }
            }

            if (displayData == null)
            {
                view.SetUnitName(unit.UnitId, selectedCharacterLevel);
                WriteText(view.HealthText, "Not ready");
                view.SetHealthRatio(0f);
                ShowStatRows(0);
                return;
            }

            DisplayModel model = displayData.BuildModel();
            view.SetUnitName(model.DisplayName, selectedCharacterLevel);
            WriteText(view.HealthText, $"{model.CurrentHp} / {model.MaxHp}");
            view.SetHealthRatio(model.HpRatio);
            RenderFields(model);
        }

        // Effect 页（buff 行）：签名门控 reconcile——面板打开战斗已暂停 buff 不 tick，签名未变不重刷；
        // Buff 表未加载先 fire-and-forget，就绪后签名含「表已加载」位触发一次重渲染。
        // 无 buff 键/未就绪（BuffAbility 未装配或仍等 BattleUnit+Stat）→ 空转不刷错（挂账装配项）。
        private void RefreshEffectPage()
        {
            BattleSelection selection = BattleSelection.Current;
            if (selection == null || !selection.HasSelection) return;
            GameObject selectedView = selection.SelectedView;
            if (selectedView == null) return;

            GameplayAbilitySystem gas = selectedView.GetComponentInParent<GameplayAbilitySystem>();
            if (gas == null || gas.OwnerContext == null) return;
            if (!gas.OwnerContext.TryGet(out BuffRuntimeData buffData)) return;

            string signature = BuildEffectSignature(buffData);
            if (lastEffectSignature == signature) return;
            lastEffectSignature = signature;
            RefreshEffectRows(buffData, signature);
        }

        // 签名 = 当前 active buffs 的 BuffId 序列含叠层（如 "1,3,3,5"）；空列表 = 空串
        private static string BuildEffectSignature(BuffRuntimeData buffData)
        {
            if (buffData == null || buffData.EffectCount == 0) return string.Empty;
            IReadOnlyList<EffectInstance> buffs = buffData.Effects;
            StringBuilder sb = new StringBuilder(buffs.Count * 4);
            for (int i = 0; i < buffs.Count; i++)
            {
                if (buffs[i] == null || !buffs[i].Definition.ShowInUI) continue;
                if (i > 0) sb.Append(',');
                sb.Append(buffs[i].EffectId).Append('x').Append(buffs[i].Stacks);
            }
            return sb.ToString();
        }

        // 重渲染效果行：归还旧条目，再从独立预制体对应的池领取并绑定数据。
        // 效果数据查 EffectsTable（一条 effect 自带 name/icon/desc；BuffTable 已于 2026-11-01 删除）
        private void RefreshEffectRows(BuffRuntimeData buffData, string signature)
        {
            if (lastEffectSignature != signature) return; // 竞态弃写（面板打开期战斗已暂停，防御性）

            ClearEffectRows();
            if (buffData == null || buffData.EffectCount == 0) return;

            GameObject template = view.EffectRowTemplate;
            if (template == null)
            {
                if (!effectTemplateWarned)
                {
                    effectTemplateWarned = true;
                    Debug.LogWarning("[UnitStatPanel] Effect 页行模板缺失（EffectRowTemplate），buff 行不渲染。", this);
                }
                return;
            }
            Transform content = view.EffectContentRoot != null ? view.EffectContentRoot.transform : null;
            if (content == null) return;
            foreach (EffectInstance buff in buffData.Effects)
            {
                if (buff == null || !buff.Definition.ShowInUI) continue;
                GameObject clone = ObjectsPool.Instance.Get(EffectPool, template, content, worldPositionStays: false);
                if (clone == null) continue;
                // 列表内容区的 GridLayoutGroup 负责尺寸、间距和位置。
                clone.transform.SetAsLastSibling();

                EffectItemView row = clone.GetComponent<EffectItemView>();
                if (row == null)
                {
                    ObjectsPool.Existing?.Put(EffectPool, clone, worldPositionStays: false);
                    continue;
                }
                effectRows.Add(row);
                SetIcon(row.buffIcon, null);
                bool found = EffectDataLibrary.TryGet(buff.EffectId, out EffectRow effectRow);
                WriteText(row.buffName, found ? $"{effectRow.Name} ×{buff.Stacks}" : $"#{buff.EffectId}");
                WriteText(row.buffDesc, found ? effectRow.Desc : string.Empty);
                if (!found || string.IsNullOrEmpty(effectRow.Icon)) continue;
                LoadEffectIconAsync(row, effectRow.Icon, effectRowsVersion);
            }
        }

        // 现有 buff 行全部回池（reconcile 前置；行根可能被回收，集合同时清空）
        private void ClearEffectRows()
        {
            effectRowsVersion++;
            for (int i = 0; i < effectRows.Count; i++)
            {
                EffectItemView row = effectRows[i];
                if (row == null) continue;
                if (row.buffIcon != null) row.buffIcon.sprite = null;
                ObjectsPool.Existing?.Put(EffectPool, row.gameObject, worldPositionStays: false);
            }
            effectRows.Clear();
        }

        // 效果图标随战斗面板释放，旧绑定的异步回包直接丢弃。
        private async void LoadEffectIconAsync(EffectItemView row, string icon, int version)
        {
            if (owner == null || string.IsNullOrEmpty(icon) || row.buffIcon == null) return;
            Sprite sprite = await owner.LoadSpriteAsync(icon);
            if (this != null && open && row != null && effectRowsVersion == version)
                SetIcon(row.buffIcon, sprite);
        }

        // 字段行：按模型条目序写标签/值；超出面板行数隐藏；Modified 行数值高亮
        private void RenderFields(DisplayModel model)
        {
            int rows = Mathf.Min(model.Fields.Count, view.StatRowNames.Length);
            ShowStatRows(rows);
            for (int i = 0; i < rows; i++)
            {
                DisplayFieldValue field = model.Fields[i];
                WriteText(view.StatRowNames[i], field.Label);
                TMP_Text value = view.StatRowValues[i];
                WriteText(value, field.Text);
                Color target = field.Modified ? BuffHighlightColor : rowNormalColors[i];
                if (value.color != target) value.color = target;
            }
        }

        // 字段行显隐：只显示前 count 行（行根 = 标签文本的父级）
        private void ShowStatRows(int count)
        {
            for (int i = 0; i < view.StatRowNames.Length; i++)
            {
                GameObject row = view.StatRowNames[i].transform.parent.gameObject;
                bool show = i < count;
                if (row.activeSelf != show) row.SetActive(show);
            }
        }

        /// <summary>切换单位时先撤掉上一单位的全部表现，再分别加载角色专属内容。</summary>
        private async void RefreshSelection(BattleUnitState unit)
        {
            selectedUnit = unit;
            int version = ++selectionVersion;
            selectedCharacterLevel = 0;
            lastEffectSignature = null;
            ClearEffectRows();
            ClearTagContent();
            SetIcon(view.AvatarImage, null);
            SetIcon(view.ArchetypeIcon, null);
            WriteText(view.ArchetypeText, string.Empty);
            HideAllSkillRows();

            bool isCharacter = unit.Camp == BattleCamp.Character;
            view.ArchetypeRoot.SetActive(isCharacter);
            view.TagsRoot.SetActive(isCharacter);
            if (!isCharacter || owner == null) return;

            selectedCharacterLevel = CharacterWarehouseManager.Instance.TryGetEntry(unit.UnitId, out CharacterEntry entry)
                ? Mathf.Max(1, entry.level) : 1;
            _ = FillSelectionIconAsync(view.AvatarImage, $"CHAvatar_Small_{unit.UnitId}", version);
            _ = RefreshArchetypeAndTagsAsync(unit.UnitId, version);
            if (view.SkillRows == null || view.SkillRows.Length == 0) return;
            await SkillDataLibrary.EnsureLoadedAsync();
            if (!IsCurrent(version)) return;
            for (int i = 0; i < view.SkillRows.Length; i++)
            {
                UnitStatPanelView.SkillRowBinding row = view.SkillRows[i];
                if (row == null) continue;

                if (!SkillDataLibrary.TryGetSkillRow(unit.UnitId, row.SkillType, out CharacterSkillRow skillRow))
                {
                    if (row.RowRoot != null && row.RowRoot.activeSelf) row.RowRoot.SetActive(false);
                    continue;
                }

                int level = SkillLevelForType(unit.Stats, row.SkillType);
                WriteText(row.SkillName, level > 0
                    ? string.Format(row.NameLevelFormat ?? "{0}", skillRow.Name, level)
                    : $"{skillRow.Name} (Locked)");
                string desc = SkillDataLibrary.FormatDesc(skillRow, level);
                WriteText(row.SkillDescription, desc ?? string.Empty);
                if (row.RowRoot != null && !row.RowRoot.activeSelf) row.RowRoot.SetActive(true);
                _ = FillSelectionIconAsync(row.SkillIcon, skillRow.Icon, version);
            }
        }

        private void HideAllSkillRows()
        {
            if (view.SkillRows == null) return;
            for (int i = 0; i < view.SkillRows.Length; i++)
            {
                UnitStatPanelView.SkillRowBinding row = view.SkillRows[i];
                if (row == null) continue;
                SetIcon(row.SkillIcon, null);
                if (row.RowRoot != null && row.RowRoot.activeSelf) row.RowRoot.SetActive(false);
            }
        }

        // 技能等级：角色走仓库养成条目（CharacterSkillLevelTable 对应等级），无条目/敌人回退 1
        /// <summary>战斗详情读取本场快照，天赋 0 级为未解锁。</summary>
        private static int SkillLevelForType(BattleUnitStats stats, string skillType)
        {
            return skillType switch
            {
                CharacterSkillRow.SkillTypes.E => stats.SkillELevel,
                CharacterSkillRow.SkillTypes.Burst => stats.SkillQLevel,
                CharacterSkillRow.SkillTypes.Talent => stats.TalentSkillLevel,
                _ => stats.NormalSkillLevel,
            };
        }

        /// <summary>关板、重开或换人时丢弃旧的异步结果。</summary>
        private bool IsCurrent(int version) =>
            this != null && open && selectionVersion == version && owner != null && owner.ResourceScope != null
            && !owner.ResourceScope.IsDisposed && BattleSelection.Current?.SelectedUnit == selectedUnit;

        /// <summary>无图时禁用图片，避免显示预制体样图或白块。</summary>
        private static void SetIcon(Image image, Sprite sprite)
        {
            if (image == null) return;
            image.sprite = sprite;
            image.enabled = sprite != null;
        }

        private async Task FillSelectionIconAsync(Image image, string address, int version)
        {
            if (image == null || string.IsNullOrEmpty(address)) return;
            Sprite sprite = await owner.LoadSpriteAsync(address);
            if (IsCurrent(version)) SetIcon(image, sprite);
        }

        /// <summary>定位与标签共用战斗面板组内的图集，按当前选中批次填写。</summary>
        private async Task RefreshArchetypeAndTagsAsync(string unitId, int version)
        {
            DataTable<CharacterRow, string> table;
            try
            {
                table = await ConfigLoader.Instance.LoadTableAsync<CharacterRow, string>("CharacterTable");
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                return;
            }
            if (table == null || !IsCurrent(version)) return;
            if (!table.TryGet(unitId, out CharacterRow row)) return;

            string archetype = !string.IsNullOrEmpty(row.Archetype) ? row.Archetype : row.Profession;
            WriteText(view.ArchetypeText, archetype ?? string.Empty);
            var request = tagAtlasTask ??= owner.ResourceScope.TryLoadAssetAsync<SpriteAtlas>(TagAtlasAddress);
            SpriteAtlas atlas = await request;
            if (atlas == null && tagAtlasTask == request) tagAtlasTask = null;
            if (atlas == null || !IsCurrent(version)) return;

            string spriteName = GetArchetypeSpriteName(archetype);
            SetIcon(view.ArchetypeIcon, owner.GetAtlasSprite(atlas, spriteName));
            RectTransform content = view.TagContent;
            CharacterTagDecl[] tags = row.TagList;
            if (content == null || chTagPrefab == null || tags == null) return;

            foreach (CharacterTagDecl tag in tags)
            {
                GameObject go = ObjectsPool.Instance.Get(TagPool, chTagPrefab, content, worldPositionStays: false);
                if (go == null) continue;
                // 挂载后归一变换（池的 Instantiate 在无父状态克隆会放大尺度；与培养面板同口径）
                go.transform.localScale = Vector3.one;
                go.transform.localPosition = Vector3.zero;
                CHTagView cell = go.GetComponent<CHTagView>();
                if (cell == null) continue;

                string emoji = tag.Extras != null && tag.Extras.Length > 0 ? tag.Extras[0] : null;
                cell.BindSprites(owner.GetAtlasSprite(atlas, $"Tag_{tag.Name}"), owner.GetAtlasSprite(atlas, emoji));
            }
        }

        // 标签容器清空（敌人 v1：无标签，回池全部单元格）
        private void ClearTagContent()
        {
            if (view == null || view.TagContent == null) return;
            for (int i = view.TagContent.childCount - 1; i >= 0; i--)
            {
                Transform child = view.TagContent.GetChild(i);
                if (!child.TryGetComponent(out CHTagView cell)) continue;
                cell.ClearSprites();
                ObjectsPool.Existing?.Put(TagPool, child.gameObject, worldPositionStays: false);
            }
        }

        // 定位类型 → Tag 图集 Tag_Small_* 切片名（培养面板同口径映射；空/未知回退 DPS）
        private static string GetArchetypeSpriteName(string archetype)
        {
            if (string.IsNullOrWhiteSpace(archetype)) return "Tag_Small_DPS";

            string key = archetype.Trim();
            if (key.StartsWith("Tag_Small_", StringComparison.OrdinalIgnoreCase)) return key;

            switch (key.ToLowerInvariant())
            {
                case "dps":
                case "maindps":
                case "subdps":
                case "attack":
                    return "Tag_Small_DPS";
                case "defence":
                case "defense":
                case "tank":
                case "defender":
                    return "Tag_Small_Defence";
                case "support":
                case "buffer":
                    return "Tag_Small_Support";
                case "heal":
                case "healer":
                    return "Tag_Small_Heal";
                default:
                    return "Tag_Small_DPS";
            }
        }

        #endregion

        // 文本写入节流：内容未变不重写（TMP 重建开销）
        private static void WriteText(TMP_Text target, string content)
        {
            if (target == null || target.text == content) return;
            target.text = content;
        }
    }
}
