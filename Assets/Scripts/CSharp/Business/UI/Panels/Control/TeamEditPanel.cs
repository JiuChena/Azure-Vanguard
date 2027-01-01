using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Core.Base;
using Business.Gameplay.Player;
using Business.Gameplay.Trinket;
using Business.Gameplay.Unit;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Business.UI
{
    /// <summary>独立编队编辑面板：名单、八个槽位和当前角色详情均由面板自身管理。</summary>
    public sealed class TeamEditPanel : PanelBase
    {
        private const string RosterPool = nameof(TeamEditPanel) + "_TeamEditRosterItem";

        [Header("内容缩放")]
        // 只缩放独立内容容器，遮罩仍由面板根节点撑满。
        [SerializeField, Tooltip("需要整体等比缩放的内容容器。")]
        private RectTransform contentContainer;
        // 内容布局的设计分辨率，单位为像素。
        [SerializeField, Tooltip("内容布局的参考分辨率，单位为像素；按宽高比例中较小者缩放。")]
        private Vector2 referenceResolution = new Vector2(2670f, 1200f);

        [Header("名单与槽位")]
        [SerializeField] private RectTransform rosterContent;
        // 右侧名单从独立预制体出池，容器不保留占位条目。
        [SerializeField, Tooltip("右侧候选名单的独立条目预制体。")]
        private GameObject rosterItemPrefab;
        [SerializeField] private RectTransform slotContent;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button completeButton;

        [Header("角色资料")]
        [SerializeField] private Image portrait;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private TMP_Text rarityText;
        [SerializeField] private TMP_Text archetypeText;
        [SerializeField] private Toggle skillTab;
        [SerializeField] private Toggle equipmentTab;
        [SerializeField] private GameObject skillPage;
        [SerializeField] private GameObject equipmentPage;

        private static readonly string[] SkillCards = { "NormalAttack", "Talent", "Skill", "EX" };
        private static readonly string[] SkillTypes = { CharacterSkillRow.SkillTypes.Normal, CharacterSkillRow.SkillTypes.Talent,
            CharacterSkillRow.SkillTypes.E, CharacterSkillRow.SkillTypes.Burst };

        // 名单索引到已绑定点击回调的预制体按钮。
        private readonly List<(Button button, UnityAction click)> rosterButtons = new List<(Button, UnityAction)>();
        // 名单重绑批次，防止旧头像回包写进复用的条目。
        private int rosterVersion;
        private readonly List<string> rosterIds = new List<string>();
        private string inspectedId;
        private int slotVersion;
        private DataTable<CharacterRow, string> characterTable;
        private int teamIndex;
        private bool initialized;
        private bool closing;
        // 共享根 Canvas 提供当前画面尺寸和已应用的全局缩放。
        private Canvas rootCanvas;

        /// <summary>由战备面板传入本次编辑的编队索引。</summary>
        public void Initialize(int index)
        {
            teamIndex = index;
            if (initialized) RefreshAll();
        }

        protected override void EventInit()
        {
            closeButton?.onClick.AddListener(Reback);
            completeButton?.onClick.AddListener(Reback);
            skillTab.onValueChanged.AddListener(selected => { if (selected) ShowPage(true); });
            equipmentTab.onValueChanged.AddListener(selected => { if (selected) ShowPage(false); });
        }

        protected override void ComponentInit()
        {
            rootCanvas = GetComponent<Canvas>().rootCanvas;
            OnUpdate();

            ShowPage(!equipmentTab.isOn);
            ClearMember();
            initialized = true;
            _ = LoadAndRefreshAsync();
        }

        /// <summary>适应窗口和分辨率变化，只更新内容容器的等比缩放。</summary>
        protected override void OnUpdate()
        {
            if (contentContainer == null || rootCanvas == null || referenceResolution.x <= 0f || referenceResolution.y <= 0f) return;
            Vector2 resolution = rootCanvas.renderingDisplaySize;
            float canvasScale = rootCanvas.scaleFactor;
            if (resolution.x <= 0f || resolution.y <= 0f || canvasScale <= 0f) return;

            // 抵消根 Canvas 已经施加的倍率，避免在最终画面重复缩放。
            float fit = Mathf.Min(resolution.x / referenceResolution.x, resolution.y / referenceResolution.y);
            Vector3 localScale = Vector3.one * (fit / canvasScale);
            if (contentContainer.localScale != localScale) contentContainer.localScale = localScale;
        }

        protected override void OnDestroy()
        {
            ReturnRoster();
            ObjectsPool.Existing?.Clear(RosterPool);
            roleAtlas = null;
            base.OnDestroy();
        }

        /// <summary>在面板作用域释放前回收名单。</summary>
        public override void HidePanel()
        {
            closing = true;
            slotVersion++;
            ReturnRoster();
            base.HidePanel();
        }

        /// <summary>断开条目对面板与异步图标的引用，再归还对象池。</summary>
        private void ReturnRoster()
        {
            rosterVersion++;
            foreach (var (button, click) in rosterButtons)
            {
                if (button == null) continue;
                button.onClick.RemoveListener(click);
                var content = button.transform.Find("Container");
                content.Find("CHAvatar").GetComponent<Image>().sprite = null;
                content.Find("Archetype").GetComponent<Image>().sprite = null;
                if (ResourceScope?.IsDisposed != true)
                    ObjectsPool.Existing?.Put(RosterPool, button.gameObject, worldPositionStays: false);
            }
            rosterButtons.Clear();
        }

        public override void Reback()
        {
            FormationPanel formation = RebackPanel as FormationPanel;
            base.Reback();
            if (formation != null) formation.OnTeamEditPanelClosed();
        }

        private void ShowPage(bool showSkills)
        {
            skillPage.SetActive(showSkills);
            equipmentPage.SetActive(!showSkills);
        }

        private async Task LoadAndRefreshAsync()
        {
            try
            {
                characterTable = await ConfigLoader.Instance.LoadTableAsync<CharacterRow, string>("CharacterTable");
                if (this == null || closing || characterTable == null) return;
                RefreshAll();
            }
            catch (Exception exception)
            {
                Debug.LogError($"[TeamEditPanel] 编队编辑初始化失败：{exception}");
            }
        }

        private void RefreshAll()
        {
            if (closing) return;
            RefreshRoster();
            RefreshSlots();
            List<string> selected = FormationTeamManager.Instance.GetTeamUnitIds(teamIndex);
            string firstSaved = selected.Find(rosterIds.Contains);
            if (firstSaved != null || rosterIds.Count != 0) InspectMember(firstSaved ?? rosterIds[0]);
        }

        private void RefreshRoster()
        {
            if (rosterContent == null || rosterItemPrefab == null || characterTable == null) return;
            ReturnRoster();
            List<string> selected = FormationTeamManager.Instance.GetTeamUnitIds(teamIndex);
            rosterIds.Clear();
            foreach (string unitId in selected)
            {
                if (CharacterWarehouseManager.Instance.TryGetEntry(unitId, out _) && characterTable.TryGet(unitId, out _))
                    rosterIds.Add(unitId);
            }
            foreach (CharacterEntry entry in CharacterWarehouseManager.Instance.Snapshot())
            {
                if (!selected.Contains(entry.unitId) && characterTable.TryGet(entry.unitId, out _)) rosterIds.Add(entry.unitId);
            }

            int version = rosterVersion;
            for (int i = 0; i < rosterIds.Count; i++)
            {
                var card = ObjectsPool.Instance.Get(RosterPool, rosterItemPrefab, rosterContent, worldPositionStays: false);
                var button = card.GetComponent<Button>();
                int cardIndex = i;
                UnityAction click = () => OnRosterClicked(cardIndex);
                button.onClick.AddListener(click);
                rosterButtons.Add((button, click));
                BindCharacterCard(card.transform.Find("Container"), rosterIds[i], () => version == rosterVersion);
            }
            RefreshRosterMarks();
        }

        private void RefreshRosterMarks()
        {
            string[] slots = FormationTeamManager.Instance.GetTeamSlots(teamIndex);
            for (int i = 0; i < rosterIds.Count; i++)
            {
                int slot = Array.IndexOf(slots, rosterIds[i]);
                Transform mark = rosterButtons[i].button.transform.Find("Mask");
                mark.gameObject.SetActive(slot >= 0);
                if (slot >= 0) mark.Find("Text").GetComponent<TMP_Text>().SetText((slot + 1).ToString());
            }
        }

        /// <summary>按预制体的 Small 头像版式填充名单卡或编队槽。</summary>
        /// <param name="content">卡片内容根节点。</param>
        /// <param name="unitId">角色 ID；空值表示空槽。</param>
        /// <param name="isCurrent">判定当前批次是否仍拥有条目。</param>
        private void BindCharacterCard(Transform content, string unitId, Func<bool> isCurrent)
        {
            Image avatar = content.Find("CHAvatar").GetComponent<Image>();
            Image role = content.Find("Archetype").GetComponent<Image>();
            Transform level = content.Find("Lv");
            Transform rarity = content.Find("Star");
            avatar.enabled = false;
            role.enabled = false;
            bool occupied = !string.IsNullOrEmpty(unitId) && characterTable.TryGet(unitId, out _)
                && CharacterWarehouseManager.Instance.TryGetEntry(unitId, out _);
            level.gameObject.SetActive(occupied);
            rarity.gameObject.SetActive(occupied);
            content.Find("ArchetypeBG").gameObject.SetActive(occupied);
            if (!occupied) return;
            characterTable.TryGet(unitId, out CharacterRow row);
            CharacterWarehouseManager.Instance.TryGetEntry(unitId, out CharacterEntry entry);
            level.GetComponent<TMP_Text>().SetText($"Lv.{entry.level}");
            rarity.Find("Text (TMP)").GetComponent<TMP_Text>().SetText(row.Rarity.ToString());
            _ = FillImageAsync(avatar, $"CHAvatar_Small_{unitId}", isCurrent);
            _ = FillRoleAsync(role, row.Archetype, isCurrent);
        }

        private Task<UnityEngine.U2D.SpriteAtlas> roleAtlas;

        private async Task FillRoleAsync(Image image, string archetype, Func<bool> isCurrent)
        {
            try
            {
                if (closing || ResourceScope == null) return;
                var request = roleAtlas ??= ResourceScope.TryLoadAssetAsync<UnityEngine.U2D.SpriteAtlas>("Tag");
                var atlas = await request;
                if (atlas == null && roleAtlas == request) roleAtlas = null;
                if (atlas == null || this == null || closing || image == null || ResourceScope == null || ResourceScope.IsDisposed
                    || !isCurrent()) return;
                string key = string.IsNullOrWhiteSpace(archetype) ? "DPS" : archetype.Trim();
                if (!key.StartsWith("Tag_Small_", StringComparison.OrdinalIgnoreCase)) key = $"Tag_Small_{key}";
                Sprite sprite = GetAtlasSprite(atlas, key);
                image.sprite = sprite;
                image.enabled = sprite != null;
            }
            catch (Exception exception)
            {
                if (this != null) Debug.LogWarning($"[TeamEditPanel] 定位图标加载失败：{exception.Message}");
            }
        }

        /// <summary>点击名单项时预览角色，并按现有编队顺序加入或移出。</summary>
        /// <param name="cardIndex">被点击的名单索引。</param>
        private void OnRosterClicked(int cardIndex)
        {
            if (cardIndex < 0 || cardIndex >= rosterIds.Count) return;
            string unitId = rosterIds[cardIndex];
            InspectMember(unitId);

            // 移出后补齐槽位；新加入的角色追加到末尾，满员时只预览。
            FormationTeamManager teams = FormationTeamManager.Instance;
            List<string> selected = teams.GetTeamUnitIds(teamIndex);
            if (!selected.Remove(unitId))
            {
                if (selected.Count >= FormationTeamData.TeamSlotCount) return;
                selected.Add(unitId);
            }
            if (!teams.SetTeam(teamIndex, selected)) return;
            RefreshRosterMarks();
            RefreshSlots();
        }

        private void RefreshSlots()
        {
            if (slotContent == null) return;
            string[] slots = FormationTeamManager.Instance.GetTeamSlots(teamIndex);
            int version = ++slotVersion;
            for (int i = 0; i < FormationTeamData.TeamSlotCount; i++)
            {
                Transform content = slotContent.Find($"CH{i + 1}/Container");
                BindCharacterCard(content, slots[i], () => version == slotVersion);
            }
        }

        /// <summary>复用面板内的图标请求，过期的回包不写入界面。</summary>
        /// <param name="image">接收图标的目标组件。</param>
        /// <param name="key">图标的 Addressables 地址。</param>
        /// <param name="isCurrent">当前视图是否仍需要该图标。</param>
        private async Task FillImageAsync(Image image, string key, Func<bool> isCurrent)
        {
            // 关板以后不再发起请求，也不写回已销毁的卡片。
            ResourceScope scope = ResourceScope;
            if (closing || scope == null || scope.IsDisposed) return;
            try
            {
                Sprite sprite = await LoadSpriteAsync(key);
                if (this == null || closing || scope.IsDisposed || image == null || !isCurrent()) return;
                image.sprite = sprite;
                image.enabled = sprite != null;
            }
            catch (Exception exception)
            {
                if (this != null) Debug.LogWarning($"[TeamEditPanel] 图标加载失败：{exception.Message}");
            }
        }

        private void InspectMember(string unitId)
        {
            if (string.IsNullOrEmpty(unitId) || unitId == inspectedId || !characterTable.TryGet(unitId, out CharacterRow row)
                || !CharacterWarehouseManager.Instance.TryGetEntry(unitId, out CharacterEntry entry)) return;
            ClearMember();
            inspectedId = unitId;
            nameText?.SetText(row.Name ?? unitId);
            levelText?.SetText($"Lv.{entry.level}");
            rarityText?.SetText(row.Rarity.ToString());
            archetypeText?.SetText(row.Archetype ?? row.Profession ?? string.Empty);
            // 左上详情与名单、底部槽位共用预制体原配的 Small 头像比例。
            _ = FillImageAsync(portrait, $"CHAvatar_Small_{unitId}", () => inspectedId == unitId);
            _ = LoadMemberCardsAsync(entry);
        }

        private void ClearMember()
        {
            inspectedId = null;
            portrait.enabled = false;
            nameText.SetText(string.Empty);
            levelText.SetText(string.Empty);
            rarityText.SetText(string.Empty);
            archetypeText.SetText(string.Empty);
            foreach (string name in SkillCards)
            {
                Transform card = skillPage.transform.Find($"SkillList/{name}");
                card.Find("Icon").GetComponent<Image>().enabled = false;
                card.Find("Lv").GetComponent<TMP_Text>().SetText(string.Empty);
                card.Find(name).GetComponent<TMP_Text>().SetText(string.Empty);
            }
            // 只清理可见的三个饰品槽，第四格在预制体中保留但不启用。
            for (int i = 0; i < TrinketManager.MaxWornCount; i++)
            {
                Transform card = equipmentPage.transform.Find($"EquipmentList/Equipment{i + 1}");
                card.Find("EquipmentIcon").GetComponent<Image>().enabled = false;
                card.Find("SetEffectIcon").GetComponent<Image>().enabled = false;
                card.Find("Lv").GetComponent<TMP_Text>().SetText(string.Empty);
            }
        }

        /// <summary>用配置表和角色存档填充技能与已穿戴饰品。</summary>
        /// <param name="entry">当前查看的角色存档。</param>
        private async Task LoadMemberCardsAsync(CharacterEntry entry)
        {
            string unitId = entry.unitId;
            try
            {
                var skills = SkillDataLibrary.EnsureLoadedAsync();
                var trinkets = ConfigLoader.Instance.LoadTableAsync<TrinketRow, string>("TrinketTable");
                await Task.WhenAll(skills, trinkets);
                if (this == null || closing || ResourceScope == null || ResourceScope.IsDisposed || inspectedId != unitId) return;
                int[] levels = { entry.skillLevelNormal, entry.skillLevelTalent, entry.skillLevelE, entry.skillLevelQ };
                for (int i = 0; i < SkillCards.Length; i++)
                {
                    if (!SkillDataLibrary.TryGetSkillRow(unitId, SkillTypes[i], out var row)) continue;
                    string name = SkillCards[i];
                    Transform card = skillPage.transform.Find($"SkillList/{name}");
                    card.Find(name).GetComponent<TMP_Text>().SetText(row.Name);
                    card.Find("Lv").GetComponent<TMP_Text>().SetText(levels[i] > 0 ? $"Lv.{levels[i]}" : "Locked");
                    if (!string.IsNullOrEmpty(row.Icon)) _ = FillImageAsync(card.Find("Icon").GetComponent<Image>(),
                        row.Icon, () => inspectedId == unitId);
                }

                // 三格与已穿戴饰品按顺序对应，角色专属武器不占这里的格子。
                if (trinkets.Result == null) return;
                var worn = TrinketManager.Instance.GetWornBy(unitId);
                for (int i = 0; i < worn.Count && i < TrinketManager.MaxWornCount; i++)
                {
                    if (!trinkets.Result.TryGet(worn[i].itemId, out var row)) continue;
                    Transform card = equipmentPage.transform.Find($"EquipmentList/Equipment{i + 1}");
                    card.Find("Lv").GetComponent<TMP_Text>().SetText($"Quality {row.Quality}");
                    if (!string.IsNullOrEmpty(row.Icon)) _ = FillImageAsync(card.Find("EquipmentIcon").GetComponent<Image>(),
                        row.Icon, () => inspectedId == unitId);
                }
            }
            catch (Exception exception)
            {
                if (this != null) Debug.LogWarning($"[TeamEditPanel] 技能或装备加载失败：{exception.Message}");
            }
        }

    }
}
