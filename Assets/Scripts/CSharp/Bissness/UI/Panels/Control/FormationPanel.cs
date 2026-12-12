using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Core.Gear;
using Framework.Gameplay.Battle;
using Framework.Gameplay.Player;
using Framework.Gameplay.Progression;
using Framework.Gameplay.Trinket;
using Framework.Gameplay.Unit;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.U2D;
using UnityEngine.UI;

/// <summary>
/// 战备面板控制层（MVC 的 C）：六套编队页签切换、8 槽位信息与模型展示、角色拖拽换位、
/// 编辑队伍面板（仓库名单多选编入、选中排序、Mark/Num 角标）、战斗按钮校验进战斗。
/// 状态栏（GearBar）为自管理复用组件，货币刷新与默认按钮零接线，面板仅注册返回按钮语义。
/// </summary>
public class FormationPanel : PanelBase, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    //模型加载标签：与培养面板同源（Cultivate 标签展示模型，实例化后不播 Timeline 即静立 Stat 姿态）
    private static readonly string[] ModelLabels = { "Cultivate" };

    [Header("View 分区")]
    //顶部状态栏分区：返回/货币/加号/设置/回主页
    [SerializeField] private GearBar gearBar;
    //左侧编队页签容器。
    [SerializeField, Tooltip("左侧编队页签列表")] private Transform teamTabContent;
    //左右侧操作栏及对应按钮。
    [SerializeField, Tooltip("左侧编队操作栏")] private GameObject leftBar;
    [SerializeField, Tooltip("右侧功能操作栏")] private GameObject rightBar;
    [SerializeField, Tooltip("编辑队伍按钮")] private Button teamEditButton;
    [SerializeField, Tooltip("开始战斗按钮")] private Button combatButton;
    [SerializeField, Tooltip("切换前四个和后四个模型槽位的按钮")] private Button changePageButton;
    //左页角色列表分区：4 个角色信息栏，挂在 CHList1 页根节点上
    [SerializeField] private CHInfoList leftInfoList;
    //右页角色列表分区：4 个角色信息栏，挂在 CHList2 页根节点上
    [SerializeField] private CHInfoList rightInfoList;

    [Header("编辑队伍分区")]
    //编辑队伍面板根节点：编队按钮激活，完成按钮收起
    [SerializeField] private GameObject teamEditPanelRoot;
    //底部操作分区根（Bot：TeamEdit/Finish 按钮）：编辑面板打开时隐藏，关闭时恢复
    [SerializeField] private GameObject botRoot;
    //编辑名单滚动内容区：列表项容器（多选组运行时补建到此节点）
    [SerializeField] private RectTransform teamEditContent;
    //完成编辑按钮
    [SerializeField] private Button teamEditCompleteButton;
    //编辑名单项预制体（面板内预置的 Item 实例，ObjectsPool 以名字池化复用）
    [SerializeField] private GameObject editItemTemplate;
    [Header("编辑队伍详情")]
    [SerializeField, Tooltip("预制体上的头像")] private Image editPortrait;
    [SerializeField, Tooltip("姓名、等级和定位，按此顺序")] private TMP_Text[] editMemberLabels;
    [SerializeField, Tooltip("技能、装备页签，按此顺序")] private Button[] editTabs;
    [SerializeField, Tooltip("技能、装备页面，按此顺序")] private GameObject[] editPages;
    [SerializeField, Tooltip("四个技能与四个装备的按钮，按页排列")] private Button[] editCards;
    [SerializeField, Tooltip("卡片按钮对应的文本")] private TMP_Text[] editCardLabels;
    [Header("编辑队伍操作")]
    [SerializeField, Tooltip("固定八槽的按钮，按画面从左到右")] private Button[] editSlotButtons;
    [SerializeField, Tooltip("固定八槽对应的头像")] private Image[] editSlotFaces;
    [SerializeField, Tooltip("候选名单排序按钮")] private Button editSortButton;
    [SerializeField, Tooltip("候选名单排序文本")] private TMP_Text editSortLabel;
    [SerializeField, Tooltip("预制体上的排序选项容器")] private GameObject editSortOptions;
    [SerializeField, Tooltip("依次为队伍顺序、等级、稀有度、姓名")] private Button[] editSortChoices;
    [SerializeField, Tooltip("预制体上的详情小窗")] private GameObject editPopup;
    [SerializeField, Tooltip("小窗标题和正文，按此顺序")] private TMP_Text[] editPopupLabels;
    [SerializeField, Tooltip("关闭详情小窗")] private Button editPopupClose;

    private static readonly string[] EditSkillTypes =
    {
        CharacterSkillRow.SkillTypes.Normal, CharacterSkillRow.SkillTypes.Talent,
        CharacterSkillRow.SkillTypes.E, CharacterSkillRow.SkillTypes.Burst
    };
    private readonly (string title, string body)[] editCardDetails = new (string, string)[EditSkillTypes.Length + 1 + TrinketManager.MaxWornCount];
    private string[] currentEditSlots = Array.Empty<string>();
    private Sprite emptySlotSprite;
    private string editMemberId;
    private int editMemberRequest;
    private int editLineupRequest;
    private int editSortMode;

    [Header("另一组角色预览")]
    //另一组角色的四个头像卡片。
    [SerializeField, Tooltip("底部另一组角色的预览容器")] private Transform teamOtherList;
    //编队页签按容器内的顺序排列。
    private readonly List<Toggle> teamToggles = new List<Toggle>();
    //预览卡片按固定槽序缓存，角色 ID 用于防止异步图标串位。
    private readonly (GameObject display, GameObject empty, Image avatar, TMP_Text level, TMP_Text stars, Image role, string unitId)[]
        previewCards = new (GameObject, GameObject, Image, TMP_Text, TMP_Text, Image, string)[FormationTeamData.TeamSlotCount / 2];
    //定位图集随面板加载，避免每张卡片重复获取租约。
    private Task<SpriteAtlas> roleAtlasTask;
    private readonly Dictionary<string, Sprite> roleSprites = new Dictionary<string, Sprite>();

    //当前是否显示左页（true=左页 false=右页）
    private bool isLeftPage = true;
    //拖拽起手命中的角色信息栏（槽位换位判定用）
    private CharacterInformation dragSourceInfo;
    //射线结果缓存列表，避免拖拽事件中反复分配
    private readonly List<RaycastResult> raycastResults = new List<RaycastResult>();

    //当前选中的编队索引（0 = 第 1 套配队）
    private int currentTeamIndex;
    private bool startingBattle;

    //角色表缓存：槽位信息与编辑名单填充用（主键 unitId，如 CH0221）
    private DataTable<CharacterRow, string> characterTable;

    //8 槽信息栏缓存：左页 0~3、右页 4~7，EventInit 建立一次
    private CharacterInformation[] slotInfos;

    //槽位模型租约/实例/加载令牌（下标 = 槽位 0~7；切槽/切队/关板按令牌判失效防竞态）
    private readonly ResourceLease<GameObject>[] slotModelLeases =
        new ResourceLease<GameObject>[FormationTeamData.TeamSlotCount];
    private readonly GameObject[] slotModelInstances = new GameObject[FormationTeamData.TeamSlotCount];
    private readonly int[] slotModelTokens = new int[FormationTeamData.TeamSlotCount];
    //各槽在途加载的角色 id（null=无在途）：同槽同角重复请求直接短路，防并发取址互杀共享条目
    private readonly string[] slotLoadingIds = new string[FormationTeamData.TeamSlotCount];

    //编辑名单展示数据：仓库条目与角色表行配对（编队中角色排前）
    private readonly List<(CharacterEntry entry, CharacterRow row)> editDisplayList =
        new List<(CharacterEntry, CharacterRow)>();

    //编辑名单多选组（运行时补建到 teamEditContent，上限 = 槽位数）
    private MultiToggleGroup editToggleGroup;

    protected override void EventInit()
    {
        //返回按钮为本面板语义，手动注册返回回调（货币刷新/默认按钮由 GearBar 自管理，面板零接线）
        gearBar.RegisterReback(Reback);

        //右侧编辑按钮和底部进战按钮各自归属独立分区。
        if (teamEditButton != null) teamEditButton.onClick.AddListener(OpenTeamEdit);
        if (combatButton != null) combatButton.onClick.AddListener(StartBattle);
        if (changePageButton != null) changePageButton.onClick.AddListener(SwitchCharacterPage);
        InitOtherTeamPreview();

        //8 槽信息栏缓存建立后初始化编队页签（建组+绑切队回调；定选在 ComponentInit 做）
        BuildSlotInfos();
        InitTeamToggles();
    }

    protected override void ComponentInit()
    {
        //编辑面板默认收起（预制体默认激活，进面板先隐藏）
        if (teamEditPanelRoot != null) teamEditPanelRoot.SetActive(false);

        //底部操作分区与翻页分区默认激活（预制体默认失活，操作按钮都藏在这两处）
        if (botRoot != null) botRoot.SetActive(true);
        if (leftBar != null) leftBar.SetActive(true);
        if (rightBar != null) rightBar.SetActive(true);

        //默认显示左页，右页整页隐藏
        ShowLeftPage();

        //定选第 1 套配队（Start 晚于全部 Toggle.OnEnable，页签此时才真正注册进 ToggleGroup；
        //Awake 阶段置 isOn 会被序列化 isOn=1 的页签在 OnEnable 重放时反杀，故定选放这里）
        if (teamToggles.Count > 0)
        {
            teamToggles[0].isOn = true;
        }
        SwitchTeam(0);

        //角色表异步就绪后首刷；事件先于表就绪时刷新以空表安全跳过
        InitTableAsync();
    }

    /// <summary>
    /// 异步等角色表就绪后首刷 8 槽；编辑面板已开时同步刷名单（表未就绪期间打开编辑面板以空表安全跳过）。
    /// </summary>
    private async void InitTableAsync()
    {
        try
        {
            characterTable = await DataTableManager.Instance.LoadTableAsync<CharacterRow, string>("CharacterTable");
            if (this == null) return;
            if (characterTable == null)
            {
                Debug.LogError("[FormationPanel] 角色表加载失败，槽位信息为空");
                return;
            }
            RefreshTeamSlots();
        }
        catch (Exception e)
        {
            Debug.LogError($"[FormationPanel] 角色表加载异常：{e.Message}");
        }
    }

    /// <summary>
    /// 面板销毁时释放全部槽位模型租约并注销编辑多选回调，防止向已销毁组件写入。
    /// </summary>
    protected override void OnDestroy()
    {
        ReleaseAllSlotModels();
        foreach (Sprite sprite in roleSprites.Values)
        {
            if (sprite != null) Destroy(sprite);
        }
        roleSprites.Clear();
        if (editToggleGroup != null) editToggleGroup.SelectionChanged -= OnEditSelectionChanged;
        base.OnDestroy();
    }

    #region 编队索引页签

    /// <summary>
    /// 初始化编队索引页签：保证单选（场景未配 ToggleGroup 时运行时补建），注册选中回调并默认选中第 1 套。
    /// </summary>
    private void InitTeamToggles()
    {
        if (teamTabContent == null) return;
        foreach (Transform child in teamTabContent)
        {
            if (child.TryGetComponent(out Toggle toggle)) teamToggles.Add(toggle);
        }
        if (teamToggles.Count == 0) return;

        //页签数量以原有编队数据为准，使用新布局中的页签样式补齐缺少的项。
        while (teamToggles.Count < FormationTeamData.TeamCount)
        {
            Toggle toggle = Instantiate(teamToggles[0], teamTabContent, false);
            toggle.SetIsOnWithoutNotify(false);
            teamToggles.Add(toggle);
        }
        ToggleGroup group = teamTabContent.GetComponent<ToggleGroup>();
        if (group == null) group = teamTabContent.gameObject.AddComponent<ToggleGroup>();
        group.allowSwitchOff = false;

        for (int i = 0; i < teamToggles.Count; i++)
        {
            Toggle toggle = teamToggles[i];
            if (toggle == null) continue;
            toggle.gameObject.SetActive(i < FormationTeamData.TeamCount);
            if (i >= FormationTeamData.TeamCount) continue;
            toggle.group = group;
            toggle.name = $"Team {i + 1}";
            TMP_Text label = toggle.GetComponentInChildren<TMP_Text>(true);
            if (label != null) label.text = $"Team - {i + 1}";

            //闭包捕获局部索引，避免循环变量陷阱
            int teamIndex = i;
            toggle.onValueChanged.AddListener(isOn =>
            {
                if (!isOn) return;
                SwitchTeam(teamIndex);
            });
        }

        //默认选中不放这里：Awake 早于各 Toggle 的 OnEnable（注册进组发生在 OnEnable），
        //此处置 isOn 组内无成员可踢，且会被其他页签序列化的 isOn=1 在 OnEnable 反杀。
        //定选统一在 ComponentInit（Start）做。
    }

    /// <summary>
    /// 切换编队：记录索引并写入编队管理器（当前选中即存档），刷新 8 个角色槽位。
    /// </summary>
    /// <param name="teamIndex">编队索引（从 0 起）。</param>
    private void SwitchTeam(int teamIndex)
    {
        currentTeamIndex = teamIndex;
        FormationTeamManager.Instance.SetCurrentTeamIndex(teamIndex);
        RefreshTeamSlots();
    }

    #endregion

    #region 编队槽位（信息栏 + 模型）

    /// <summary>建立 8 槽信息栏缓存：左页 0~3、右页 4~7；缺失项报错定位（Inspector 未拖引用）。</summary>
    private void BuildSlotInfos()
    {
        slotInfos = new CharacterInformation[FormationTeamData.TeamSlotCount];
        FillSlotInfosFromList(leftInfoList, 0);
        FillSlotInfosFromList(rightInfoList, FormationTeamData.TeamSlotCount / 2);

        for (int i = 0; i < slotInfos.Length; i++)
        {
            if (slotInfos[i] == null) Debug.LogError($"[FormationPanel] 第 {i + 1} 槽信息栏引用缺失（CHInfoList 未拖满）");
        }
    }

    //把一个 CHInfoList 的 4 个信息栏填入槽位缓存（baseIndex 起）。
    private void FillSlotInfosFromList(CHInfoList list, int baseIndex)
    {
        if (list == null) return;
        CharacterInformation[] infos =
        {
            list.characterInformation1, list.characterInformation2,
            list.characterInformation3, list.characterInformation4,
        };
        for (int i = 0; i < infos.Length && baseIndex + i < slotInfos.Length; i++)
        {
            slotInfos[baseIndex + i] = infos[i];
        }
    }

    /// <summary>
    /// 刷新 8 个编队槽位：按当前编队槽位数据填充信息栏，并按槽位加载/清空角色模型。
    /// </summary>
    private void RefreshTeamSlots()
    {
        if (slotInfos == null) return;

        string[] slots = FormationTeamManager.Instance.GetTeamSlots(currentTeamIndex);
        for (int i = 0; i < slotInfos.Length; i++)
        {
            string unitId = i < slots.Length ? slots[i] : string.Empty;
            bool occupied = RefreshSlotInfo(slotInfos[i], unitId);
            _ = ShowSlotModelAsync(i, occupied ? unitId : string.Empty);
        }
        RefreshOtherTeamPreview();
    }

    /// <summary>更新固定模型槽位的角色信息与空位占位，不改变槽位本身的显隐。</summary>
    /// <param name="info">槽位视图。</param>
    /// <param name="unitId">编队角色 ID；空值表示空位。</param>
    /// <returns>此槽是否有可展示的角色。</returns>
    private bool RefreshSlotInfo(CharacterInformation info, string unitId)
    {
        if (info == null || info.displayRoot == null || info.emptyRoot == null) return false;

        CharacterRow row = null;
        bool occupied = !string.IsNullOrEmpty(unitId) && characterTable != null && characterTable.TryGet(unitId, out row);
        info.displayRoot.SetActive(occupied);
        info.emptyRoot.SetActive(!occupied);
        if (!occupied) return false;
        //名字随表走；等级/星级取仓库养成条目（表行 Rarity 即星数，与 CharacterListPanel 同口径）
        if (info.chNameText != null) info.chNameText.text = row.Name;
        if (info.chLevelText != null)
        {
            int level = CharacterWarehouseManager.Instance.TryGetEntry(unitId, out CharacterEntry entry)
                ? entry.level
                : 1;
            info.chLevelText.text = $"Lv.{level}";
        }
        if (info.chStarNumberText != null) info.chStarNumberText.text = $"{row.Rarity}";
        return true;
    }

    /// <summary>
    /// 加载槽位角色模型：培养面板同源（unitId + Cultivate 标签），实例挂槽位 LayerInBGUI 渲染层下并归一变换，
    /// 挂载后播 Stat 页 Timeline（pages[0]）。切换槽位/编队先卸旧再加载，等待期间连切/关板由令牌判失效、
    /// 结果直接归还；空槽仅卸载。
    /// </summary>
    /// <param name="slotIndex">槽位下标（0~7）。</param>
    /// <param name="unitId">角色 id（模型 Addressable 地址）；空串清空槽位模型。</param>
    private async Task ShowSlotModelAsync(int slotIndex, string unitId)
    {
        //同槽同角在途：直接让在途链落模型（本次请求不再起链，避免令牌互杀共享加载条目——
        //编队面板一轮点击/表就绪都会重跑 RefreshTeamSlots，同角两条链并发时后者必死，10-10 培养面板同型竞态）
        if (!string.IsNullOrEmpty(unitId) && slotLoadingIds[slotIndex] == unitId) return;

        int token = ++slotModelTokens[slotIndex];
        ReleaseSlotModel(slotIndex);
        slotLoadingIds[slotIndex] = string.IsNullOrEmpty(unitId) ? null : unitId;
        if (string.IsNullOrEmpty(unitId)) return;

        ResourceLease<GameObject> lease;
        try
        {
            lease = await AddressableManager.Instance.AcquireAssetWithLabelsAsync<GameObject>(unitId, ModelLabels);
        }
        catch (Exception e)
        {
            Debug.LogError($"[FormationPanel] 编队模型加载失败：{unitId}（未登记 Addressable 或缺 Cultivate 标签）：{e.Message}");
            if (token == slotModelTokens[slotIndex]) slotLoadingIds[slotIndex] = null;
            return;
        }

        //令牌失效：等待期间已切槽/切队/关板，新租约立即归还避免悬挂引用
        if (token != slotModelTokens[slotIndex])
        {
            lease.Dispose();
            return;
        }

        //锚点：槽位专用渲染层 LayerInBGUI（未接时兜底槽位节点本身）；信息栏未接或资产为空时不挂模型
        Transform anchor = null;
        if (slotInfos != null && slotInfos[slotIndex] != null)
        {
            anchor = slotInfos[slotIndex].chModelAnchor != null
                ? slotInfos[slotIndex].chModelAnchor
                : slotInfos[slotIndex].transform;
        }
        if (anchor == null || lease.Asset == null)
        {
            Debug.LogError($"[FormationPanel] 槽位锚点缺失，模型未挂载：slot={slotIndex}");
            lease.Dispose();
            slotLoadingIds[slotIndex] = null;
            return;
        }

        slotModelLeases[slotIndex] = lease;
        GameObject instance = Instantiate(lease.Asset, anchor);
        instance.name = unitId;
        //位置/缩放归一，旋转保留源模型自带摆位（培养面板 ShowModelAsync 同口径）
        instance.transform.localPosition = Vector3.zero;
        instance.transform.localScale = Vector3.one;
        slotModelInstances[slotIndex] = instance;

        //播 Stat 页展示（pages[0]，培养面板同源；playOnAwake 已在预制体压关，须显式播）。
        //展示区视图传 null = 不转向，保持 LayerInBGUI 继承朝向；实例未挂组件或该页未配 Timeline 时静立。
        CultivateModelDisplay display = instance.GetComponent<CultivateModelDisplay>();
        if (display != null) display.Play(0, null);
        slotLoadingIds[slotIndex] = null;
    }

    /// <summary>卸载单槽模型：销毁实例 + 归还租约（引用计数归零时 AddressableManager 释放底层资源）。</summary>
    private void ReleaseSlotModel(int slotIndex)
    {
        if (slotModelInstances[slotIndex] != null) Destroy(slotModelInstances[slotIndex]);
        slotModelInstances[slotIndex] = null;
        slotModelLeases[slotIndex]?.Dispose();
        slotModelLeases[slotIndex] = null;
    }

    /// <summary>卸载全部槽位模型：先令在途加载令牌全部失效再逐槽释放（关板防竞态）。</summary>
    private void ReleaseAllSlotModels()
    {
        for (int i = 0; i < slotModelTokens.Length; i++)
        {
            slotModelTokens[i]++;
            ReleaseSlotModel(i);
            //关板即全链作废：在途标记一并清掉，重开面板的同角请求按新链加载
            slotLoadingIds[i] = null;
        }
    }

    #endregion

    #region 编辑队伍

    /// <summary>打开独立编队编辑面板，加载成功后才隐藏战备页。</summary>
    private void OpenTeamEdit()
    {
        int teamIndex = currentTeamIndex;
        PanelManager.Instance.OpenPanel<TeamEditPanel>(
            UIPath.TEAMEDITPANEL,
            UILayer.Top,
            10,
            panel =>
            {
                if (this == null || !isActiveAndEnabled)
                {
                    PanelManager.Instance.ClosePanel(panel);
                    return;
                }
                panel.Initialize(teamIndex);
                gameObject.SetActive(false);
            },
            this);
    }

    /// <summary>独立编队编辑面板关闭后恢复战备页的实时显示。</summary>
    public void OnTeamEditPanelClosed()
    {
        RefreshTeamSlots();
        if (isLeftPage) ShowLeftPage();
        else ShowRightPage();
    }

    /// <summary>完成编辑：收起面板（编队变更已实时写编队管理器）。</summary>
    private void CloseTeamEdit()
    {
        editMemberId = null;
        editMemberRequest++;
        editLineupRequest++;
        editSortOptions.SetActive(false);
        editPopup.SetActive(false);
        if (teamEditPanelRoot != null) teamEditPanelRoot.SetActive(false);
        if (botRoot != null) botRoot.SetActive(true);
        if (leftBar != null) leftBar.SetActive(true);
        if (rightBar != null) rightBar.SetActive(true);
        //恢复编辑前的角色页（isLeftPage 仍记录开编辑时的页，翻页函数内部幂等回写）
        if (isLeftPage) ShowLeftPage();
        else ShowRightPage();
    }

    /// <summary>补建编辑名单多选组到 Content 节点（已建则跳过），上限 = 编队槽位数。</summary>
    private void EnsureEditToggleGroup()
    {
        if (editToggleGroup != null || teamEditContent == null) return;

        editToggleGroup = teamEditContent.GetComponent<MultiToggleGroup>();
        if (editToggleGroup == null) editToggleGroup = teamEditContent.gameObject.AddComponent<MultiToggleGroup>();
        editToggleGroup.MaxOnCount = FormationTeamData.TeamSlotCount;
        editToggleGroup.SelectionChanged += OnEditSelectionChanged;
    }

    /// <summary>
    /// 重建编辑名单：仓库快照合角色表行 → 编队中角色按槽位序排前八、其余保持仓库获得顺序 →
    /// 池化刷新列表项（入池先从多选组注销，出池静默置选中态再注册）。
    /// </summary>
    private void RefreshTeamEditList()
    {
        if (teamEditContent == null || editItemTemplate == null || characterTable == null) return;

        //取数：仓库快照合表行；表缺失行报错跳过，不阻断整个名单
        editDisplayList.Clear();
        foreach (CharacterEntry entry in CharacterWarehouseManager.Instance.Snapshot())
        {
            if (characterTable.TryGet(entry.unitId, out CharacterRow row)) editDisplayList.Add((entry, row));
            else Debug.LogError($"[FormationPanel] CharacterTable 无角色 {entry.unitId} 的行，已跳过");
        }

        //槽位映射：unitId → 编队槽位（编队中才进映射）
        string[] slots = FormationTeamManager.Instance.GetTeamSlots(currentTeamIndex);
        Dictionary<string, int> slotOfUnit = new Dictionary<string, int>(slots.Length);
        for (int i = 0; i < slots.Length; i++)
        {
            if (!string.IsNullOrEmpty(slots[i])) slotOfUnit[slots[i]] = i;
        }

        //排序：编队中按槽位序排前，其余保持仓库获得顺序（两轮插入天然稳定）
        Dictionary<string, (CharacterEntry entry, CharacterRow row)> byId =
            new Dictionary<string, (CharacterEntry, CharacterRow)>(editDisplayList.Count);
        foreach ((CharacterEntry entry, CharacterRow row) in editDisplayList) byId[entry.unitId] = (entry, row);

        List<(CharacterEntry entry, CharacterRow row)> ordered =
            new List<(CharacterEntry, CharacterRow)>(editDisplayList.Count);
        for (int i = 0; i < slots.Length; i++)
        {
            if (!string.IsNullOrEmpty(slots[i]) && byId.TryGetValue(slots[i], out var pair)) ordered.Add(pair);
        }
        foreach ((CharacterEntry entry, CharacterRow row) in editDisplayList)
        {
            if (!slotOfUnit.ContainsKey(entry.unitId)) ordered.Add((entry, row));
        }
        editDisplayList.Clear();
        editDisplayList.AddRange(ordered);

        //池化刷新：旧列表项入池（先从多选组注销），再按新顺序取出重绑——增删选中只重绑不销毁重建
        for (int i = teamEditContent.childCount - 1; i >= 0; i--)
        {
            TeamEditItemView cell = teamEditContent.GetChild(i).GetComponent<TeamEditItemView>();
            if (cell == null) continue;
            if (editToggleGroup != null && cell.toggle != null) editToggleGroup.Unregister(cell.toggle);
            ObjectsPool.Instance.Put(cell.gameObject);
        }
        foreach ((CharacterEntry entry, CharacterRow row) in editDisplayList)
        {
            GameObject go = ObjectsPool.Instance.Get(editItemTemplate, teamEditContent);
            if (go == null) continue;

            //挂载后归一变换：池的 Instantiate 在无父状态克隆，挂回画布链时尺度错位（CharacterListPanel 同口径）
            go.transform.localScale = Vector3.one;
            go.transform.localPosition = Vector3.zero;

            FillEditItem(go.GetComponent<TeamEditItemView>(), entry, row, slotOfUnit);
        }

        ApplyTeamEditSort();
        currentEditSlots = slots;
        _ = RefreshTeamEditLineupAsync(++editLineupRequest);
        if (string.IsNullOrEmpty(editMemberId) && editDisplayList.Count != 0)
            InspectTeamEditMember(editDisplayList[0].entry.unitId);
    }

    //填充单个编辑名单项：绑定数据、静默置选中态后注册进多选组、刷新角标与数字、异步头像。
    private void FillEditItem(TeamEditItemView cell, CharacterEntry entry, CharacterRow row, Dictionary<string, int> slotOfUnit)
    {
        if (cell == null) return;

        //绑定来源：池化复用下异步头像回包以此校验（改绑即丢弃）
        cell.unitId = entry.unitId;

        //选中态：先静默置位再注册（注册按当前 isOn 计入集合，绑定不触发选中回调）
        if (cell.toggle != null)
        {
            cell.toggle.SetIsOnWithoutNotify(slotOfUnit.ContainsKey(entry.unitId));
            cell.BindInspection(InspectTeamEditMember);
            if (editToggleGroup != null) editToggleGroup.Register(cell.toggle);
        }
        RefreshEditItemVisual(cell, slotOfUnit);

        //头像：单图按需（Collection 变体）；未命中保留默认图
        if (cell.iconImg != null)
        {
            cell.ResetAvatar();
            _ = FillEditAvatarAsync(cell, entry.unitId);
        }
    }

    /// <summary>编辑时先退出队伍编辑，再允许返回上一面板。</summary>
    public override void Reback()
    {
        if (editPopup != null && editPopup.activeInHierarchy) editPopup.SetActive(false);
        else if (editSortOptions != null && editSortOptions.activeInHierarchy) editSortOptions.SetActive(false);
        else if (teamEditPanelRoot != null && teamEditPanelRoot.activeInHierarchy) CloseTeamEdit();
        else base.Reback();
    }

    /// <summary>给预制体上已有的页签、卡片和弹层绑定交互。</summary>
    private void InitTeamEditView()
    {
        if (editPortrait == null) return;

        emptySlotSprite = editSlotFaces[0].sprite;
        editSortButton.onClick.AddListener(() => editSortOptions.SetActive(!editSortOptions.activeSelf));
        editPopupClose.onClick.AddListener(() => editPopup.SetActive(false));

        for (int i = 0; i < editTabs.Length; i++)
        {
            int index = i;
            editTabs[i].onClick.AddListener(() => ShowTeamEditPage(index));
        }
        for (int i = 0; i < editCards.Length; i++)
        {
            int index = i;
            editCards[i].interactable = false;
            editCards[i].onClick.AddListener(() =>
            {
                var detail = editCardDetails[index];
                if (string.IsNullOrEmpty(detail.title)) return;
                editPopupLabels[0].text = detail.title;
                editPopupLabels[1].text = detail.body;
                editSortOptions.SetActive(false);
                editPopup.SetActive(true);
            });
        }
        for (int i = 0; i < editSlotButtons.Length; i++)
        {
            int index = i;
            editSlotButtons[i].onClick.AddListener(() =>
            {
                if (index < currentEditSlots.Length) InspectTeamEditMember(currentEditSlots[index]);
            });
        }
        for (int i = 0; i < editSortChoices.Length; i++)
        {
            int index = i;
            string caption = editSortChoices[i].GetComponent<TMP_Text>().text;
            editSortChoices[i].onClick.AddListener(() =>
            {
                editSortMode = index;
                editSortLabel.text = $"Sort: {caption}   v";
                editSortOptions.SetActive(false);
                ApplyTeamEditSort();
            });
        }
    }

    /// <summary>切换已经序列化的技能页和装备页。</summary>
    private void ShowTeamEditPage(int page)
    {
        for (int i = 0; i < editPages.Length; i++)
        {
            editPages[i].SetActive(i == page);
            editTabs[i].GetComponent<TMP_Text>().color =
                i == page ? new Color32(10, 102, 173, 255) : new Color32(92, 122, 153, 255);
        }
    }

    /// <summary>只重排候选卡的显示层级，选中集合仍按存档槽位顺序注册。</summary>
    private void ApplyTeamEditSort()
    {
        var cells = new Dictionary<string, Transform>(teamEditContent.childCount);
        for (int i = 0; i < teamEditContent.childCount; i++)
        {
            var cell = teamEditContent.GetChild(i).GetComponent<TeamEditItemView>();
            if (cell != null && !string.IsNullOrEmpty(cell.unitId)) cells[cell.unitId] = cell.transform;
        }

        IEnumerable<(CharacterEntry entry, CharacterRow row)> ordered = editSortMode switch
        {
            1 => editDisplayList.OrderByDescending(member => member.entry.level),
            2 => editDisplayList.OrderByDescending(member => member.row.Rarity),
            3 => editDisplayList.OrderBy(member => member.row.Name, StringComparer.OrdinalIgnoreCase),
            _ => editDisplayList
        };
        foreach (var member in ordered)
            if (cells.TryGetValue(member.entry.unitId, out var cell)) cell.SetAsLastSibling();
    }

    /// <summary>将现有的八个固定槽绑定到存档顺序，空位复用战备空槽图。</summary>
    private async Task RefreshTeamEditLineupAsync(int request)
    {
        var scope = ResourceScope;
        if (scope == null || scope.IsDisposed) return;

        for (int i = 0; i < editSlotFaces.Length; i++)
        {
            bool occupied = i < currentEditSlots.Length && !string.IsNullOrEmpty(currentEditSlots[i]);
            editSlotButtons[i].interactable = occupied;
            editSlotFaces[i].sprite = occupied ? null : emptySlotSprite;
            editSlotFaces[i].enabled = !occupied;
        }

        var slots = currentEditSlots;
        var iconTasks = new Task<Sprite>[editSlotFaces.Length];
        for (int i = 0; i < iconTasks.Length; i++)
        {
            string unitId = i < slots.Length ? slots[i] : null;
            iconTasks[i] = string.IsNullOrEmpty(unitId)
                ? Task.FromResult(emptySlotSprite) : IconLibrary.GetCharacterAvatarAsync(IconLibrary.VariantSmall, unitId, scope);
        }
        try
        {
            Sprite[] icons = await Task.WhenAll(iconTasks);
            if (this == null || scope.IsDisposed || request != editLineupRequest) return;
            for (int i = 0; i < icons.Length; i++)
            {
                editSlotFaces[i].sprite = icons[i];
                editSlotFaces[i].enabled = icons[i] != null;
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[FormationPanel] 编辑槽头像加载失败：{e.Message}");
        }
    }

    /// <summary>从仓库和配置表填充编辑资料，不改变编队。</summary>
    private void InspectTeamEditMember(string unitId)
    {
        if (string.IsNullOrEmpty(unitId) || unitId == editMemberId || characterTable == null
            || !characterTable.TryGet(unitId, out var row)
            || !CharacterWarehouseManager.Instance.TryGetEntry(unitId, out var entry)) return;

        editMemberId = unitId;
        editMemberLabels[0].text = row.Name;
        editMemberLabels[1].text = $"Lv.{entry.level}";
        editMemberLabels[2].text = row.Archetype;
        editPortrait.enabled = false;
        editPopup.SetActive(false);
        for (int i = 0; i < editCards.Length; i++)
        {
            editCardLabels[i].text = editCards[i].name;
            editCards[i].interactable = false;
            editCardDetails[i] = default;
        }
        _ = LoadTeamEditMemberAsync(++editMemberRequest, entry);
    }

    /// <summary>填充角色头像、四个技能和已装备的物品，切换角色后丢弃旧结果。</summary>
    private async Task LoadTeamEditMemberAsync(int request, CharacterEntry entry)
    {
        var scope = ResourceScope;
        if (scope == null || scope.IsDisposed) return;

        try
        {
            var portrait = IconLibrary.GetCharacterAvatarAsync(IconLibrary.VariantCollection, entry.unitId, scope);
            var skills = SkillDataLibrary.EnsureLoadedAsync();
            var weapons = DataTableManager.Instance.LoadTableAsync<WeaponRow, string>("WeaponTable");
            var trinkets = DataTableManager.Instance.LoadTableAsync<TrinketRow, string>("TrinketTable");
            await Task.WhenAll(portrait, skills, weapons, trinkets);
            if (this == null || scope.IsDisposed || request != editMemberRequest) return;

            editPortrait.sprite = portrait.Result;
            editPortrait.enabled = portrait.Result != null;
            int[] levels = { entry.skillLevelNormal, entry.skillLevelTalent, entry.skillLevelE, entry.skillLevelQ };
            for (int i = 0; i < EditSkillTypes.Length; i++)
            {
                if (!SkillDataLibrary.TryGetSkillRow(entry.unitId, EditSkillTypes[i], out var row)) continue;
                int level = Mathf.Clamp(levels[i], 1, Mathf.Max(row.MaxLevel, 1));
                string caption = levels[i] == 0 ? "Locked" : $"Lv.{level}";
                SetTeamEditCard(i, row.Name, caption, SkillDataLibrary.FormatDesc(row, level));
            }

            int equipmentStart = EditSkillTypes.Length;
            if (weapons.Result != null && weapons.Result.TryGet(entry.unitId, out var weapon))
                SetTeamEditCard(equipmentStart, weapon.Name, $"Lv.{Math.Max(1, entry.weaponLevel)}", $"{weapon.Desc}\n\n{weapon.SpecialDesc}");
            var worn = TrinketManager.Instance.GetWornBy(entry.unitId);
            for (int i = 0; i < TrinketManager.MaxWornCount; i++)
            {
                int card = equipmentStart + 1 + i;
                if (i < worn.Count && trinkets.Result != null && trinkets.Result.TryGet(worn[i].itemId, out var item))
                    SetTeamEditCard(card, item.Name, $"Quality {item.Quality}", item.Desc);
                else editCardLabels[card].text = $"Trinket {i + 1}\n<size=80%>Empty</size>";
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[FormationPanel] 编辑角色资料加载失败：{e.Message}");
        }
    }

    /// <summary>更新已经存在的卡片文本和对应详情。</summary>
    private void SetTeamEditCard(int index, string title, string subtitle, string body)
    {
        editCardDetails[index] = (title, $"{subtitle}\n\n{body}");
        editCardLabels[index].text = $"{title}\n<size=80%>{subtitle}</size>";
        editCards[index].interactable = true;
    }

    //刷新单个列表项的编队标记：选中显示 Mark/NumBG/Num，Num 切对应槽位数字切片。
    private void RefreshEditItemVisual(TeamEditItemView cell, Dictionary<string, int> slotOfUnit)
    {
        //TryGet 失败时 slot 保持 -1（inTeam 为 false 不使用）
        int slot = -1;
        bool inTeam = !string.IsNullOrEmpty(cell.unitId) && slotOfUnit.TryGetValue(cell.unitId, out slot);

        if (cell.markImg != null) cell.markImg.gameObject.SetActive(inTeam);
        if (cell.numBgImg != null) cell.numBgImg.gameObject.SetActive(inTeam);
        if (cell.numImg == null) return;

        cell.numImg.gameObject.SetActive(inTeam);
        if (inTeam && cell.numSprites != null && slot >= 0 && slot < cell.numSprites.Length && cell.numSprites[slot] != null)
        {
            cell.numImg.sprite = cell.numSprites[slot];
        }
    }

    /// <summary>
    /// 编辑选中变化（多选组广播）：按选中顺序写回当前编队（新选中排尾、取消中间自动前移压缩），
    /// 即时保存；随后重排名单与主界面 8 槽（重绑静默置位，不再触发本回调）。
    /// </summary>
    private void OnEditSelectionChanged(IReadOnlyList<Toggle> onToggles)
    {
        List<string> unitIds = new List<string>(FormationTeamData.TeamSlotCount);
        for (int i = 0; i < onToggles.Count && i < FormationTeamData.TeamSlotCount; i++)
        {
            //Toggle 在 Icon 子节点上，视图在条目根上——必须向上找
            TeamEditItemView cell = onToggles[i].GetComponentInParent<TeamEditItemView>();
            if (cell != null && !string.IsNullOrEmpty(cell.unitId)) unitIds.Add(cell.unitId);
        }
        FormationTeamManager.Instance.SetTeam(currentTeamIndex, unitIds);

        RefreshTeamEditList();
        RefreshTeamSlots();
    }

    /// <summary>异步填充列表项头像；回包时列表项已改绑其他角色（池化复用）则丢弃结果。</summary>
    private async Task FillEditAvatarAsync(TeamEditItemView cell, string unitId)
    {
        Sprite avatar = await IconLibrary.GetCharacterAvatarAsync(IconLibrary.VariantCollection, unitId, ResourceScope);
        if (avatar == null || cell == null || cell.unitId != unitId) return;
        if (cell.iconImg != null) cell.iconImg.sprite = avatar;
    }

    #endregion

    #region 战斗流程

    /// <summary>
    /// 战斗按钮：校验编队并等待面板打开完成后进入战斗测试场景。
    /// </summary>
    private async void StartBattle()
    {
        if (startingBattle) return;
        List<string> roster = FormationTeamManager.Instance.GetTeamUnitIds(currentTeamIndex);
        if (roster.Count == 0)
        {
            EventCenter.Instance.SetEventTrigger(EventNames.NoticeRequested, "Team is empty");
            return;
        }

        startingBattle = true;
        CombatService combat = CombatService.Instance;
        string stageId = combat.PendingStageId;
        string[] unitIds = roster.ToArray();
        var request = new LoadingPanel.Request(
            () => combat.EnterSceneBattleAsync(stageId, unitIds),
            combat.ReturnToHomeAsync,
            combat.StartSceneBattle);
        while (PanelManager.Instance.HasPendingPanelOpens)
        {
            await Task.Yield();
            if (this == null) return;
        }

        if (!await LoadingPanel.TrySubmitAsync(request) && this != null) startingBattle = false;
    }

    #endregion

    #region 角色页切换

    /// <summary>布局从右向左排版，按画面从左到右缓存底部四张固定卡片。</summary>
    private void InitOtherTeamPreview()
    {
        if (teamOtherList == null) return;
        for (int index = 0; index < previewCards.Length && index < teamOtherList.childCount; index++)
        {
            Transform card = teamOtherList.GetChild(teamOtherList.childCount - 1 - index);
            Transform display = card.Find("Display");
            previewCards[index] = (
                display?.gameObject, card.Find("Empty")?.gameObject,
                display?.Find("AvatarBG/Avatar")?.GetComponent<Image>(),
                display?.Find("InfoBG/Level")?.GetComponent<TMP_Text>(),
                display?.Find("InfoBG/Star/Text (TMP)")?.GetComponent<TMP_Text>(),
                display?.Find("Labels/Icon")?.GetComponent<Image>(), null);
        }
    }

    /// <summary>刷新没有展示模型的另一组角色，空位只切换子节点。</summary>
    private void RefreshOtherTeamPreview()
    {
        string[] slots = FormationTeamManager.Instance.GetTeamSlots(currentTeamIndex);
        int offset = isLeftPage ? previewCards.Length : 0;
        for (int index = 0; index < previewCards.Length; index++)
        {
            var card = previewCards[index];
            if (card.display == null || card.empty == null) continue;

            string unitId = slots[offset + index];
            CharacterRow row = null;
            bool occupied = !string.IsNullOrEmpty(unitId) && characterTable != null && characterTable.TryGet(unitId, out row);
            card.display.SetActive(occupied);
            card.empty.SetActive(!occupied);
            if (occupied && card.level != null)
            {
                int level = CharacterWarehouseManager.Instance.TryGetEntry(unitId, out CharacterEntry entry) ? entry.level : 1;
                card.level.text = $"Lv.{level}";
            }
            if (occupied && card.stars != null) card.stars.text = $"{row.Rarity}";

            string boundId = occupied ? unitId : null;
            if (card.unitId == boundId) continue;
            previewCards[index].unitId = boundId;
            if (card.avatar != null) { card.avatar.sprite = null; card.avatar.enabled = false; }
            if (card.role != null) { card.role.sprite = null; card.role.enabled = false; }
            if (!occupied) continue;
            if (card.avatar != null) _ = FillOtherTeamAvatarAsync(index, unitId);
            if (card.role != null) _ = FillOtherTeamRoleAsync(index, unitId, row.Archetype);
        }
    }

    /// <summary>加载当前的预览头像，仅在角色绑定未变化时应用结果。</summary>
    private async Task FillOtherTeamAvatarAsync(int index, string unitId)
    {
        Sprite avatar = await IconLibrary.GetCharacterAvatarAsync(IconLibrary.VariantSmall, unitId, ResourceScope);
        if (this == null || previewCards[index].unitId != unitId || previewCards[index].avatar == null) return;
        previewCards[index].avatar.sprite = avatar;
        previewCards[index].avatar.enabled = avatar != null;
    }

    /// <summary>从既有 Tag 图集填入角色定位，异步回包不写入已换人的槽位。</summary>
    private async Task FillOtherTeamRoleAsync(int index, string unitId, string archetype)
    {
        ResourceScope scope = ResourceScope;
        if (scope == null || scope.IsDisposed) return;
        roleAtlasTask ??= LoadRoleAtlasAsync(scope);
        SpriteAtlas atlas = await roleAtlasTask;
        if (this == null || scope.IsDisposed || atlas == null || previewCards[index].unitId != unitId) return;

        string role = string.IsNullOrWhiteSpace(archetype) ? "DPS" : archetype.Trim();
        string spriteName = role.StartsWith("Tag_Small_", StringComparison.OrdinalIgnoreCase) ? role : $"Tag_Small_{role}";
        if (!roleSprites.TryGetValue(spriteName, out Sprite sprite))
        {
            sprite = atlas.GetSprite(spriteName);
            roleSprites.Add(spriteName, sprite);
        }
        Image icon = previewCards[index].role;
        if (icon == null) return;
        icon.sprite = sprite;
        icon.enabled = sprite != null;
    }

    /// <summary>获取随面板回收的定位图集租约。</summary>
    private async Task<SpriteAtlas> LoadRoleAtlasAsync(ResourceScope scope)
    {
        try
        {
            ResourceLease<SpriteAtlas> lease = await AddressableManager.Instance.AcquireAssetAsync<SpriteAtlas>("Tag", scope);
            if (!scope.IsDisposed) return lease?.Asset;
            lease?.Dispose();
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[FormationPanel] 定位图集加载失败：{e.Message}");
        }
        return null;
    }

    /// <summary>
    /// 左右角色页循环切换：左页时切到右页，右页时切回左页（wrap 模式）。
    /// </summary>
    private void SwitchCharacterPage()
    {
        //编辑期间两页槽位列表整根收起，翻页不生效（防止把编辑态收起的列表重新显出）
        if (teamEditPanelRoot != null && teamEditPanelRoot.activeSelf) return;
        if (isLeftPage) ShowRightPage();
        else ShowLeftPage();
    }

    /// <summary>
    /// 显示左页并隐藏右页（整页根节点开关）。
    /// </summary>
    private void ShowLeftPage()
    {
        leftInfoList.gameObject.SetActive(true);
        rightInfoList.gameObject.SetActive(false);
        isLeftPage = true;
        RefreshOtherTeamPreview();
        ReplayPageStatTimelines(0); //左页 4 槽
    }

    /// <summary>
    /// 显示右页并隐藏左页（整页根节点开关）。
    /// </summary>
    private void ShowRightPage()
    {
        leftInfoList.gameObject.SetActive(false);
        rightInfoList.gameObject.SetActive(true);
        isLeftPage = false;
        RefreshOtherTeamPreview();
        ReplayPageStatTimelines(FormationTeamData.TeamSlotCount / 2); //右页 4 槽
    }

    /// <summary>
    /// 对指定起始槽的半页模型重播 Stat 展示：PlayableDirector 随 GameObject 失活停止，
    /// 重激活不自动续播（playOnAwake 仅 Awake 起效一次），翻页/编辑开关恢复后需显式重播。
    /// </summary>
    /// <param name="startSlot">本页首槽下标（左页 0 / 右页 4）。</param>
    private void ReplayPageStatTimelines(int startSlot)
    {
        int end = startSlot + FormationTeamData.TeamSlotCount / 2;
        for (int i = startSlot; i < end && i < slotModelInstances.Length; i++)
        {
            GameObject instance = slotModelInstances[i];
            if (instance == null) continue; //空槽或在途加载（加载完成后 ShowSlotModelAsync 自播）
            CultivateModelDisplay display = instance.GetComponent<CultivateModelDisplay>();
            if (display != null) display.Play(0, null);
        }
    }

    #endregion

    #region 角色拖拽换位

    /// <summary>
    /// 记录拖拽起手命中的槽位信息栏；未从槽位上起拖时为空。
    /// </summary>
    public void OnBeginDrag(PointerEventData eventData)
    {
        dragSourceInfo = FindSlotInfo(eventData);
    }

    /// <summary>
    /// 拖拽过程不做跟随，松手时一次性判定换位。
    /// </summary>
    public void OnDrag(PointerEventData eventData)
    {
    }

    /// <summary>
    /// 松手时命中另一槽位则交换两者编队数据并整体重刷；落回原位或空处不处理。
    /// 换位走数据交换而非位置交换：CHList 布局组启用，位置改动会被布局覆盖。
    /// </summary>
    public void OnEndDrag(PointerEventData eventData)
    {
        //未从槽位上起拖则不处理
        CharacterInformation source = dragSourceInfo;
        dragSourceInfo = null;
        if (source == null) return;

        CharacterInformation target = FindSlotInfo(eventData);
        if (target == null || target == source) return;

        int sourceSlot = IndexOfSlotInfo(source);
        int targetSlot = IndexOfSlotInfo(target);
        if (sourceSlot < 0 || targetSlot < 0) return;

        FormationTeamManager.Instance.TrySwapSlots(currentTeamIndex, sourceSlot, targetSlot);
        RefreshTeamSlots();
    }

    /// <summary>
    /// 从拖拽事件位置射线检测 UI，向上查找首个带角色信息栏的槽位节点（以本面板为界不越界匹配）。
    /// </summary>
    private CharacterInformation FindSlotInfo(PointerEventData eventData)
    {
        raycastResults.Clear();
        EventSystem.current.RaycastAll(eventData, raycastResults);

        foreach (RaycastResult result in raycastResults)
        {
            Transform node = result.gameObject.transform;
            while (node != null && node != transform)
            {
                CharacterInformation info = node.GetComponent<CharacterInformation>();
                if (info != null) return info;
                node = node.parent;
            }
        }
        return null;
    }

    /// <summary>查信息栏对应的槽位下标；不属于本面板槽位返回 -1。</summary>
    private int IndexOfSlotInfo(CharacterInformation info)
    {
        for (int i = 0; i < slotInfos.Length; i++)
        {
            if (slotInfos[i] == info) return i;
        }
        return -1;
    }

    #endregion

}
