using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Core.Base;
using Business.Gameplay.Battle;
using Business.Gameplay.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Business.UI
{
    /// <summary>
    /// 出击/战斗选择面板控制层（MVC 的 C）：
    /// - 统筹主页面（MainPage）与主关卡页面（MainStagePage）的分页展示与切换；
    /// - 动态根据玩家主城大厅头像展示角色 3D 模型（自 Prefab-Unit-Character-CombateSelect 组加载，带 CombatSelect 标签）；
    /// - 控制角色自律状态机（Idle 常态待机、随机定时 Walk 漫步、被点击播放 Reaction 反馈）；
    /// - 动态刷新主关卡列表（经 ObjectsPool 池化复用 LevelItem 关卡条目）；
    /// - 动态维护 GearBar 返回回调：主关卡页返回到主页面，主页面返回则关闭面板。
    /// </summary>
    public class CombatSelectPanel : PanelBase
    {
        private const string LevelPool = nameof(CombatSelectPanel) + "_LevelItem";

        private bool closing;
        [Header("View 视图分区")]
        // 面板根视图（持有 GearBar、MainPage、MainStagePage）
        [SerializeField] private CombatSelectPanelView view;
        // 顶部状态栏分区（返回、货币展示、加号、设置等）
        [SerializeField] private GearBar gearBar;
        // 关卡条目预制体（LevelItem）：经 ObjectsPool 池化出池入池
        [SerializeField] private GameObject levelItemPrefab;

        // 模型加载标签约束：必须同时携带 CombatSelect 标签，防止与 Cultivate 面板同单位 ID 的展示模型交集串载
        private static readonly string[] ModelLabels = { "CombatSelect" };

        // 当前展示模型的资源组，切换角色或销毁面板时关闭。
        private ResourceScope characterModelScope;
        // 当前实例化的角色模型 GameObject
        private GameObject characterModelInstance;
        // 角色模型上的动画与行为控制代理组件
        private CombatSelectCharacterAgent characterAgent;
        // 当前已加载模型的角色 ID（防重复加载）
        private string loadedModelUnitId;

        // 当前页面下标：0 = MainPage（出击主页），1 = MainStagePage（主关卡页）
        private int currentPageIndex;

        // 直接使用本次选关读取的表行，关卡顺序与源表一致。
        private readonly List<StageRow> stageList = new List<StageRow>();

        #region PanelBase 生命周期

        /// <summary>
        /// 组件与引用初始化：缓存 View 与 GearBar，设置初始展示主页面，异步拉取大厅角色并装载关卡列表。
        /// </summary>
        protected override void ComponentInit()
        {
            // 查找并缓存 View 引用
            if (view == null)
            {
                view = GetComponent<CombatSelectPanelView>() ?? GetComponentInChildren<CombatSelectPanelView>(true);
            }
            if (view != null) view.EnsureBindings();

            // 查找并缓存 GearBar 引用
            if (gearBar == null)
            {
                gearBar = view != null && view.gearBar != null ? view.gearBar : GetComponentInChildren<GearBar>(true);
            }

            // 若预制体未直接关联 levelItemPrefab，尝试从 view 中获取
            if (levelItemPrefab == null && view != null && view.mainStagePage != null)
            {
                levelItemPrefab = view.mainStagePage.levelItemPrefab;
            }

            if (gearBar != null) gearBar.RegisterReback(Reback);
            ShowPage(currentPageIndex);

            // 异步加载并展示玩家大厅选择的角色 3D 模型
            _ = LoadMainPageCharacterAsync();

            // 读一次 StageTable 构造关卡条目（不建主键缓存，面板关闭即丢）
            _ = LoadStageListAsync();
        }

        /// <summary>
        /// 按需读取 StageTable 行列表并构造关卡条目；遍历构造，不做主键查询。
        /// </summary>
        private async Task LoadStageListAsync()
        {
            IReadOnlyList<StageRow> rows = Array.Empty<StageRow>();
            try
            {
                rows = await ConfigLoader.Instance.LoadRowsAsync<StageRow>("StageTable");
            }
            catch (Exception exception)
            {
                Debug.LogError($"[CombatSelectPanel] 关卡表加载失败：{exception.Message}");
            }

            // 面板可能在 await 期间关闭
            if (this == null || closing) return;

            stageList.Clear();
            for (int i = 0; i < rows.Count; i++)
            {
                StageRow row = rows[i];
                if (row == null) continue;
                stageList.Add(row);
            }
            InitMainStagePage();
        }

        /// <summary>
        /// 绑定出击菜单按钮和角色点击交互。
        /// </summary>
        protected override void EventInit()
        {
            if (view == null || view.mainPage == null) return;
            CombatSelectMainPageView main = view.mainPage;

            // 主关卡入口：点击切换至 MainStagePage
            if (main.mainLevelsButton != null)
            {
                main.mainLevelsButton.onClick.AddListener(EnterMainStagePage);
            }

            // 角色点击交互：转发至自律代理播放 Reaction 反应动作
            if (main.characterClickButton != null)
            {
                main.characterClickButton.onClick.AddListener(OnCharacterClicked);
            }

            // 副本入口（目前未开放，点击弹出 Notice 提示）
            BindComingSoonButton(main.challengeButton, "Challenge Dungeon");
            BindComingSoonButton(main.tideButton, "Tide Dungeon");
            BindComingSoonButton(main.moreLeftButton, "Special Dungeon");
            BindComingSoonButton(main.expDungeonButton, "EXP Material Dungeon");
            BindComingSoonButton(main.normalDungeonButton, "Normal Material Dungeon");
            BindComingSoonButton(main.bossDungeonButton, "Boss Material Dungeon");
            BindComingSoonButton(main.weeklyDungeonButton, "Weekly Material Dungeon");
            BindComingSoonButton(main.morwRightButton, "Material Dungeon");
        }

        /// <summary>
        /// 面板销毁时清理模型实例并关闭模型组。
        /// </summary>
        protected override void OnDestroy()
        {
            if (!closing && view != null) ReturnStageItems(view.mainStagePage);
            ObjectsPool.Existing?.Clear(LevelPool);
            ReleaseCharacterModel();
            base.OnDestroy();
        }

        public override void HidePanel()
        {
            closing = true;
            if (view != null) ReturnStageItems(view.mainStagePage);
            base.HidePanel();
        }

        #endregion

        #region 页面流转与 GearBar 控制

        /// <summary>
        /// 切换当前展示页面。
        /// </summary>
        /// <param name="pageIndex">页面下标：0 = MainPage，1 = MainStagePage。</param>
        private void ShowPage(int pageIndex)
        {
            currentPageIndex = pageIndex;

            if (view != null)
            {
                if (view.mainPage != null)
                {
                    view.mainPage.gameObject.SetActive(pageIndex == 0);
                }
                if (view.mainStagePage != null)
                {
                    view.mainStagePage.gameObject.SetActive(pageIndex == 1);
                }
            }
        }

        /// <summary>
        /// 打开主关卡列表，战斗结算后返回选关时也使用此入口。
        /// </summary>
        public void EnterMainStagePage()
        {
            ShowPage(1);
        }

        /// <summary>
        /// 在关卡列表中先返回出击主页；在出击主页再退出面板。
        /// </summary>
        public override void Reback()
        {
            if (!PanelManager.Instance.IsOpen(this)) return;

            if (currentPageIndex == 1)
            {
                ShowPage(0);
                return;
            }
            base.Reback();
        }

        /// <summary>绑定未开放功能的提示按钮。</summary>
        private void BindComingSoonButton(Button btn, string functionName)
        {
            if (btn == null) return;
            btn.onClick.AddListener(() =>
            {
                EventCenter.Instance.SetEventTrigger(EventNames.NoticeRequested, "Coming soon");
                Debug.Log($"[CombatSelectPanel] 功能暂未开放: {functionName}");
            });
        }

        #endregion

        #region 角色模型加载与交互

        /// <summary>
        /// 加载并展示主城大厅当前使用的角色 3D 模型。
        /// </summary>
        private async System.Threading.Tasks.Task LoadMainPageCharacterAsync()
        {
            // 获取玩家大厅当前配置的头像名称，并解析对应角色 ID（如 "CH0221"）
            string avatarName = PlayerInfoManager.Instance.Data != null ? PlayerInfoManager.Instance.Data.avatarName : null;
            string unitId = GetUnitIdFromAvatar(avatarName);
            if (string.IsNullOrEmpty(unitId)) unitId = "CH0221";

            // 已加载同角色则无需重复加载
            if (closing || loadedModelUnitId == unitId) return;

            // 卸载并释放先前的模型
            ReleaseCharacterModel();
            loadedModelUnitId = unitId;

            // 角色切换会关闭此前的组，旧加载结果随请求归还。
            var scope = new ResourceScope("CombatSelectModel");
            characterModelScope = scope;
            GameObject prefab;
            try
            {
                var handle = await AssetGroupService.AcquireAssetWithLabelsAsync<GameObject>(unitId, ModelLabels, scope);
                if (scope.IsDisposed) return;
                prefab = handle.Result;
            }
            catch (OperationCanceledException) when (scope.IsDisposed)
            {
                return;
            }
            catch (Exception ex)
            {
                if (scope.IsDisposed) return;
                ReleaseCharacterModel();
                Debug.LogWarning($"[CombatSelectPanel] 角色展示模型加载失败: {unitId} (标签: CombatSelect), 异常: {ex.Message}");
                return;
            }

            // 关板期间丢弃迟到的模型。
            if (closing)
            {
                ReleaseCharacterModel();
                return;
            }

            // 挂载至 MainPage 锚点
            Transform anchor = view != null && view.mainPage != null ? view.mainPage.characterPos : null;
            if (anchor == null || prefab == null)
            {
                Debug.LogWarning("[CombatSelectPanel] 角色挂载锚点缺失或模型资产为空");
                ReleaseCharacterModel();
                return;
            }

            characterModelInstance = Instantiate(prefab, anchor);
            characterModelInstance.transform.localPosition = Vector3.zero;
            characterModelInstance.transform.localRotation = Quaternion.identity;
            characterModelInstance.transform.localScale = Vector3.one;

            // 获取或装配角色自律动画控制代理
            characterAgent = characterModelInstance.GetComponent<CombatSelectCharacterAgent>();
            if (characterAgent == null)
            {
                characterAgent = characterModelInstance.AddComponent<CombatSelectCharacterAgent>();
            }
        }

        /// <summary>
        /// 销毁当前模型实例并关闭对应的资源组。
        /// </summary>
        private void ReleaseCharacterModel()
        {
            if (characterModelInstance != null)
            {
                Destroy(characterModelInstance);
                characterModelInstance = null;
            }

            characterAgent = null;

            characterModelScope?.Dispose();
            characterModelScope = null;

            loadedModelUnitId = null;
        }

        /// <summary>
        /// 响应角色展示区点击：触发角色的 Reaction 反馈动作。
        /// </summary>
        private void OnCharacterClicked()
        {
            if (characterAgent != null)
            {
                characterAgent.TriggerReaction();
            }
        }

        /// <summary>
        /// 从头像名称解析角色 ID（如 "CHAvatar_PlayerAvatar_CH0221" → "CH0221"）。
        /// </summary>
        private static string GetUnitIdFromAvatar(string avatarName)
        {
            if (string.IsNullOrEmpty(avatarName)) return "CH0221";

            const string prefix = "CHAvatar_PlayerAvatar_";
            if (avatarName.StartsWith(prefix))
            {
                return avatarName.Substring(prefix.Length);
            }

            return avatarName;
        }

        #endregion

        #region 主关卡页面数据与列表刷新

        /// <summary>
        /// 初始化主关卡页面的章节信息及关卡滚动列表。
        /// </summary>
        private void InitMainStagePage()
        {
            if (view == null || view.mainStagePage == null) return;
            CombatSelectMainStagePageView stagePage = view.mainStagePage;

            // 章节标题与通关进度
            if (stagePage.titleText != null)
            {
                stagePage.titleText.text = "Chapter 01 - Operation Vanguard";
            }
            // 进度文字统计 S 评级，完成章只要求全部通关，包含无评级通关。
            int sRanks = 0;
            bool complete = stageList.Count > 0;
            StageProgressManager progress = StageProgressManager.Instance;
            foreach (StageRow stage in stageList)
            {
                if (!progress.IsCleared(stage.Id)) complete = false;
                else if (progress.GetBestRank(stage.Id) == StageRank.S) sRanks++;
            }
            if (stagePage.processText != null)
            {
                // 保留预制体内冒号前的富文本标题。
                string text = stagePage.processText.text;
                string prefix = text.Substring(0, text.LastIndexOf(':') + 1);
                stagePage.processText.text = $"{prefix} {sRanks} / {stageList.Count}";
            }
            if (stagePage.completeMark != null) stagePage.completeMark.gameObject.SetActive(complete);

            // 刷新关卡条目列表
            RefreshStageList(stagePage);
        }

        /// <summary>
        /// 经由 ObjectsPool 池化复用刷新关卡条目列表。
        /// </summary>
        private void RefreshStageList(CombatSelectMainStagePageView stagePage)
        {
            if (closing || stagePage.stageContent == null || levelItemPrefab == null) return;
            RectTransform content = stagePage.stageContent;

            ReturnStageItems(stagePage);

            // 生成关卡列表项
            for (int i = 0; i < stageList.Count; i++)
            {
                StageRow stage = stageList[i];
                GameObject itemGo = ObjectsPool.Instance.Get(LevelPool, levelItemPrefab, content, worldPositionStays: false);
                if (itemGo == null) continue;

                CombatSelectLevelItemView itemView = itemGo.GetComponent<CombatSelectLevelItemView>();
                itemView.EnsureBindings();

                // 填充关卡信息
                if (itemView.levelNameText != null)
                {
                    itemView.levelNameText.text = stage.Name;
                }
                if (itemView.enterButtonText != null)
                {
                    itemView.enterButtonText.text = "Battle";
                }
                itemView.SetRank(StageProgressManager.Instance.GetBestRank(stage.Id));

                // 绑定进入关卡点击事件
                if (itemView.enterButton != null)
                {
                    bool unlocked = i == 0 || StageProgressManager.Instance.IsCleared(stageList[i - 1].Id);
                    itemView.enterButton.interactable = unlocked;
                    if (unlocked)
                    {
                        itemView.enterAction = () => OnStageEnterClicked(stage);
                        itemView.enterButton.onClick.AddListener(itemView.enterAction);
                    }
                }
            }
        }

        private static void ReturnStageItems(CombatSelectMainStagePageView stagePage)
        {
            if (stagePage == null || stagePage.stageContent == null) return;
            RectTransform content = stagePage.stageContent;
            for (int i = content.childCount - 1; i >= 0; i--)
            {
                Transform child = content.GetChild(i);
                if (!child.TryGetComponent(out CombatSelectLevelItemView item)) continue;
                if (item.enterButton != null && item.enterAction != null)
                    item.enterButton.onClick.RemoveListener(item.enterAction);
                item.enterAction = null;
                item.SetRank(StageRank.None);
                ObjectsPool.Existing?.Put(LevelPool, child.gameObject, worldPositionStays: false);
            }
        }

        /// <summary>
        /// 打开战备并传递关卡 ID，具体场景由战斗服务查表。
        /// </summary>
        private void OnStageEnterClicked(StageRow stage)
        {
            Debug.Log($"[CombatSelectPanel] 进入关卡: {stage.Name} (ID={stage.Id})");
            PanelManager.Instance.OpenPanel<FormationPanel>(UIPath.FORMATIONPANEL, UILayer.Mid, 5,
                panel => panel.Initialize(stage.Id), rebackPanel: this);
        }

        #endregion
    }
}
