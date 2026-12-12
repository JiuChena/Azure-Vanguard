using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Core.Gear;
using Framework.Gameplay.Player;
using Framework.Gameplay.Trinket;
using Framework.Gameplay.Unit;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>独立编队编辑面板：名单、八个槽位和当前角色详情均由面板自身管理。</summary>
public sealed class TeamEditPanel : PanelBase
{
    [Header("名单与槽位")]
    [SerializeField] private RectTransform rosterContent;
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

    private readonly List<Toggle> rosterToggles = new List<Toggle>();
    private readonly List<string> rosterIds = new List<string>();
    // 图标地址到本面板内的加载任务；同一资源只在面板作用域登记一次租约。
    private readonly Dictionary<string, Task<Sprite>> iconLoads = new Dictionary<string, Task<Sprite>>(StringComparer.Ordinal);
    private string inspectedId;
    private int slotVersion;
    private MultiToggleGroup rosterGroup;
    private DataTable<CharacterRow, string> characterTable;
    private int teamIndex;
    private bool initialized;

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
        ShowPage(!equipmentTab.isOn);
        foreach (Transform item in rosterContent) item.gameObject.SetActive(false);
        ClearMember();
        rosterGroup = rosterContent != null ? rosterContent.GetComponent<MultiToggleGroup>() : null;
        if (rosterGroup == null && rosterContent != null) rosterGroup = rosterContent.gameObject.AddComponent<MultiToggleGroup>();
        if (rosterGroup != null)
        {
            rosterGroup.MaxOnCount = FormationTeamData.TeamSlotCount;
            rosterGroup.SelectionChanged += OnRosterChanged;
        }

        initialized = true;
        _ = LoadAndRefreshAsync();
    }

    protected override void OnDestroy()
    {
        // GetSprite 返回独立的 Sprite 副本。销毁这些副本，原图集及单图租约仍由基类作用域释放。
        if (rosterGroup != null) rosterGroup.SelectionChanged -= OnRosterChanged;
        foreach (Sprite sprite in roleSprites.Values)
            if (sprite != null) Destroy(sprite);
        roleSprites.Clear();
        roleAtlas = null;
        iconLoads.Clear();
        base.OnDestroy();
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
            characterTable = await DataTableManager.Instance.LoadTableAsync<CharacterRow, string>("CharacterTable");
            if (this == null || characterTable == null) return;
            RefreshAll();
        }
        catch (Exception exception)
        {
            Debug.LogError($"[TeamEditPanel] 角色表加载失败：{exception.Message}");
        }
    }

    private void RefreshAll()
    {
        RefreshRoster();
        RefreshSlots();
        List<string> selected = FormationTeamManager.Instance.GetTeamUnitIds(teamIndex);
        string firstSaved = selected.Find(rosterIds.Contains);
        if (firstSaved != null || rosterIds.Count != 0) InspectMember(firstSaved ?? rosterIds[0]);
    }

    private void RefreshRoster()
    {
        if (rosterContent == null || characterTable == null) return;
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

        foreach (Toggle existing in rosterToggles) rosterGroup.Unregister(existing);
        while (rosterContent.childCount < rosterIds.Count)
            Instantiate(rosterContent.GetChild(0), rosterContent, false);

        for (int i = 0; i < rosterContent.childCount; i++)
        {
            Transform card = rosterContent.GetChild(i);
            bool hasData = i < rosterIds.Count;
            card.gameObject.SetActive(hasData);
            if (!hasData) continue;

            Toggle toggle;
            if (i < rosterToggles.Count) toggle = rosterToggles[i];
            else
            {
                toggle = card.GetComponent<Toggle>() ?? card.gameObject.AddComponent<Toggle>();
                toggle.targetGraphic = card.Find("BG").GetComponent<Image>();
                toggle.transition = Selectable.Transition.None;
                int cardIndex = i;
                toggle.onValueChanged.AddListener(_ => InspectMember(rosterIds[cardIndex]));
                rosterToggles.Add(toggle);
            }

            string unitId = rosterIds[i];
            toggle.SetIsOnWithoutNotify(selected.Contains(unitId));
            rosterGroup.Register(toggle);
            BindCharacterCard(card.Find("Container"), unitId);
        }
        RefreshRosterMarks();
    }

    private void RefreshRosterMarks()
    {
        string[] slots = FormationTeamManager.Instance.GetTeamSlots(teamIndex);
        for (int i = 0; i < rosterIds.Count; i++)
        {
            int slot = Array.IndexOf(slots, rosterIds[i]);
            Transform mark = rosterToggles[i].transform.Find("Mask");
            mark.gameObject.SetActive(slot >= 0);
            if (slot >= 0) mark.Find("Text").GetComponent<TMP_Text>().SetText((slot + 1).ToString());
        }
    }

    /// <summary>按预制体的 Small 头像版式填充名单卡或编队槽。</summary>
    /// <param name="content">卡片内容根节点。</param>
    /// <param name="unitId">角色 ID；空值表示空槽。</param>
    /// <param name="version">槽位刷新版本；名单卡传零。</param>
    private void BindCharacterCard(Transform content, string unitId, int version = 0)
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
        _ = FillImageAsync(avatar, IconLibrary.CharacterAvatarKey(IconLibrary.VariantSmall, unitId),
            () => version == 0 || version == slotVersion);
        _ = FillRoleAsync(role, row.Archetype, version);
    }

    private Task<UnityEngine.U2D.SpriteAtlas> roleAtlas;
    private readonly Dictionary<string, Sprite> roleSprites = new Dictionary<string, Sprite>();

    private async Task FillRoleAsync(Image image, string archetype, int version)
    {
        try
        {
            roleAtlas ??= LoadRoleAtlasAsync();
            var atlas = await roleAtlas;
            if (atlas == null || this == null || image == null || ResourceScope == null || ResourceScope.IsDisposed
                || (version != 0 && version != slotVersion)) return;
            string key = string.IsNullOrWhiteSpace(archetype) ? "DPS" : archetype.Trim();
            if (!key.StartsWith("Tag_Small_", StringComparison.OrdinalIgnoreCase)) key = $"Tag_Small_{key}";
            if (!roleSprites.TryGetValue(key, out Sprite sprite)) roleSprites[key] = sprite = atlas.GetSprite(key);
            image.sprite = sprite;
            image.enabled = sprite != null;
        }
        catch (Exception exception)
        {
            if (this != null) Debug.LogWarning($"[TeamEditPanel] 定位图标加载失败：{exception.Message}");
        }
    }

    private async Task<UnityEngine.U2D.SpriteAtlas> LoadRoleAtlasAsync()
    {
        // 捕获本次加载所属作用域，确保异步期间关板时能手动归还未能登记的租约。
        ResourceScope scope = ResourceScope;
        if (scope == null || scope.IsDisposed) return null;
        ResourceLease<UnityEngine.U2D.SpriteAtlas> lease =
            await AddressableManager.Instance.AcquireAssetAsync<UnityEngine.U2D.SpriteAtlas>("Tag", scope);
        if (scope.IsDisposed)
        {
            lease?.Dispose();
            return null;
        }
        return lease?.Asset;
    }

    private void OnRosterChanged(IReadOnlyList<Toggle> toggles)
    {
        var selected = new List<string>(toggles.Count);
        foreach (Toggle toggle in toggles) selected.Add(rosterIds[rosterToggles.IndexOf(toggle)]);
        if (FormationTeamManager.Instance.GetTeamUnitIds(teamIndex).SequenceEqual(selected)) return;
        if (!FormationTeamManager.Instance.SetTeam(teamIndex, selected)) return;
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
            BindCharacterCard(content, slots[i], version);
        }
    }

    /// <summary>用面板作用域加载图标，同址复用租约，过期的回包不写入界面。</summary>
    /// <param name="image">接收图标的目标组件。</param>
    /// <param name="key">图标的 Addressables 地址。</param>
    /// <param name="isCurrent">当前视图是否仍需要该图标。</param>
    private async Task FillImageAsync(Image image, string key, Func<bool> isCurrent)
    {
        // 关板以后不再发起请求，也不写回已销毁的卡片。
        ResourceScope scope = ResourceScope;
        if (scope == null || scope.IsDisposed) return;
        try
        {
            if (!iconLoads.TryGetValue(key, out Task<Sprite> load))
                iconLoads[key] = load = IconLibrary.GetAsync(key, scope);
            Sprite sprite = await load;
            if (this == null || scope.IsDisposed) return;

            // 失败不长期缓存，后续刷新仍可重试。
            if (sprite == null && iconLoads.TryGetValue(key, out Task<Sprite> cached) && cached == load)
                iconLoads.Remove(key);
            if (image == null || !isCurrent()) return;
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
        _ = FillImageAsync(portrait, IconLibrary.CharacterAvatarKey(IconLibrary.VariantSmall, unitId),
            () => inspectedId == unitId);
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
            var trinkets = DataTableManager.Instance.LoadTableAsync<TrinketRow, string>("TrinketTable");
            await Task.WhenAll(skills, trinkets);
            if (this == null || ResourceScope.IsDisposed || inspectedId != unitId) return;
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
