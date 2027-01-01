using Business.Combat;
using Business.Gameplay.Unit;
using Business.UI;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Core.Base;
using Business.Gameplay.GAS;
using Business.Gameplay.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Business.Gameplay.Battle
{
    public sealed partial class CombatService
    {
        // Maximum time allowed for scene setup or lobby panel initialization.
        private const int TransitionTimeoutMs = 30000;

        // Suppresses the direct-play setup path while loading from FormationPanel.
        private bool loadingFromFormation;

        // Scene and stage owned by the current runtime session.
        private Scene battleScene;
        private string sceneStageId;
        private int[] sceneRankThresholds;

        // Resource leases and panels owned by the runtime session.
        private ResourceScope unitConfigScope;
        private CombatPanel combatPanel;
        private StatPanel statPanel;
        private CombatStatePanel statePanel;

        // True after reveal and until the runtime battle session is reset.
        private bool sceneBattleRunning;

        /// <summary>Supports playing the combat scene directly without creating a service object.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RegisterDirectScenePlay()
        {
            SceneManager.sceneLoaded -= HandleCombatSceneLoaded;
            SceneManager.sceneLoaded += HandleCombatSceneLoaded;
        }

        /// <summary>将本次出击封装成一个加载任务。返回值只表示加载面板是否已接收。</summary>
        public Task<bool> RequestSceneBattleAsync(string stageId, string[] unitIds)
        {
            if (loadingFromFormation || IsBattlePreparingOrActive || string.IsNullOrWhiteSpace(stageId)
                || unitIds == null || unitIds.Length == 0) return Task.FromResult(false);

            return LoadingPanel.TrySubmitAsync(new LoadingPanel.Request(
                () => EnterSceneBattleAsync(stageId, unitIds),
                () => RecoverLobbyAsync("Could not enter battle"), StartSceneBattle));
        }

        private async Task<bool> EnterSceneBattleAsync(string stageId, string[] unitIds)
        {
            if (loadingFromFormation || string.IsNullOrEmpty(stageId)
                || unitIds == null || unitIds.Length == 0) return false;

            loadingFromFormation = true;
            try
            {
                // 加载动画已遮住大厅，此时才结束本次选关和战备流程。
                PanelManager panels = PanelManager.Instance;
                panels.ClosePanel(UIPath.TEAMEDITPANEL);
                panels.ClosePanel(UIPath.FORMATIONPANEL);
                panels.ClosePanel(UIPath.COMBATSELECTPANEL);
                panels.ClosePanel(UIPath.HOMEPANEL);

                // 从关卡表读取场景、波次表和评级阈值。
                DataTable<StageRow, string> stageTable =
                    await ConfigLoader.Instance.LoadTableAsync<StageRow, string>("StageTable");
                if (!stageTable.TryGet(stageId, out StageRow stage)
                    || string.IsNullOrWhiteSpace(stage.SceneName)
                    || string.IsNullOrWhiteSpace(stage.WaveTable)
                    || !stage.TryGetRankThresholds(out int[] thresholds))
                {
                    Debug.LogError($"[CombatService] 关卡表配置无效：{stageId}");
                    return false;
                }

                if (!await LoadSceneAsync(stage.SceneName)) return false;

                Scene scene = SceneManager.GetActiveScene();
                CombatBattleConfig config = ReadSceneConfig(scene);
                if (config == null) return false;
                config.StageId = stageId;
                config.WaveTable = stage.WaveTable;
                config.RankThresholds = thresholds;
                config.DeployUnitIds = unitIds;
                return await RunWithDeadlineAsync("Battle initialization",
                    cancellation => PrepareSceneBattleAsync(scene, config, preloadAssets: true, cancellation));
            }
            finally
            {
                loadingFromFormation = false;
            }
        }

        /// <summary>进战失败或结算返回时，复用同一条大厅加载路径。</summary>
        private async Task<bool> OpenLobbyAsync(bool showStages)
        {
            Reset();
            if (SceneManager.GetActiveScene().name != SceneNames.Home && !await LoadSceneAsync(SceneNames.Home))
                return false;

            PanelManager panels = PanelManager.Instance;
            return await RunWithDeadlineAsync("Lobby initialization", async cancellation =>
            {
                HomePanel home = await panels.OpenPanelAsync<HomePanel>(UIPath.HOMEPANEL, UILayer.Bot, 1,
                    cancellation: cancellation);
                if (home == null) return false;
                if (!showStages) return true;

                CombatSelectPanel stages = await panels.OpenPanelAsync<CombatSelectPanel>(
                    UIPath.COMBATSELECTPANEL, UILayer.Mid, 1, rebackPanel: home, cancellation: cancellation);
                if (stages == null) return false;
                stages.EnterMainStagePage();
                return true;
            });
        }

        private async Task RecoverLobbyAsync(string message)
        {
            // 超时可能发生在大厅已打开、选关仍在等待的阶段。
            PanelManager panels = PanelManager.Instance;
            panels.ClosePanel(UIPath.COMBATSELECTPANEL);
            panels.ClosePanel(UIPath.HOMEPANEL);
            bool ready = await OpenLobbyAsync(false);
            EventCenter.Instance.SetEventTrigger(EventNames.NoticeRequested,
                ready ? message : "Could not return to the lobby");
        }

        /// <summary>加载面板收起后才允许战斗推进。</summary>
        private void StartSceneBattle()
        {
            if (isolated || sceneBattleRunning || !IsBattleActive || !battleScene.isLoaded
                || combatPanel == null || statPanel == null || statePanel == null) return;
            sceneBattleRunning = true;
            OutcomeDecided += HandleSceneOutcome;
            enabled = true;
            CombatStatePanel start = statePanel;
            start.ShowStart(() =>
            {
                if (statePanel != start) return;
                PanelManager.Instance.ClosePanel(start);
                statePanel = null;
            });
        }

        /// <summary>Prepares a battle for direct scene play; formation entry prepares it explicitly.</summary>
        /// <param name="scene">Loaded scene.</param>
        /// <param name="mode">Unity load mode.</param>
        private static async void HandleCombatSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
            CombatService service = Instance;
            if (service.loadingFromFormation) return;

            CombatBattleConfig config = TryReadSceneConfig(scene);
            if (config == null) return;
            if (!await ApplyStageTableDataAsync(config)) return;
            if (await RunWithDeadlineAsync("Debug battle initialization",
                cancellation => service.PrepareSceneBattleAsync(scene, config, preloadAssets: false, cancellation)))
                service.StartSceneBattle();
            else if (service.battleScene == scene)
                service.Reset();
        }

        /// <summary>为直启动战斗补齐关卡表中的波次和评级数据。</summary>
        /// <param name="config">场景绑定生成的战斗配置。</param>
        /// <returns>关卡表数据完整时返回 true。</returns>
        private static async Task<bool> ApplyStageTableDataAsync(CombatBattleConfig config)
        {
            if (config == null || string.IsNullOrWhiteSpace(config.StageId)) return false;

            DataTable<StageRow, string> stageTable =
                await ConfigLoader.Instance.LoadTableAsync<StageRow, string>("StageTable");
            if (!stageTable.TryGet(config.StageId, out StageRow stage)
                || string.IsNullOrWhiteSpace(stage.WaveTable)
                || !stage.TryGetRankThresholds(out int[] thresholds))
            {
                Debug.LogError($"[CombatService] 直启动关卡未找到有效表数据：{config.StageId}");
                return false;
            }

            config.WaveTable = stage.WaveTable;
            config.RankThresholds = thresholds;
            return true;
        }

        /// <summary>查找场景中的战斗绑定；没有战斗绑定时返回空值。</summary>
        /// <param name="scene">Loaded combat scene.</param>
        /// <returns>Configuration, or null if the scene does not have active bindings.</returns>
        private static CombatBattleConfig ReadSceneConfig(Scene scene)
        {
            CombatBattleConfig config = TryReadSceneConfig(scene);
            if (config != null) return config;
            Debug.LogError($"[CombatService] Scene '{scene.name}' is missing active combat bindings.");
            return null;
        }

        /// <summary>查找场景中的战斗绑定，不对普通场景记录错误。</summary>
        /// <param name="scene">需要查找的场景。</param>
        /// <returns>找到有效绑定时返回战斗配置，否则返回空值。</returns>
        private static CombatBattleConfig TryReadSceneConfig(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                CombatSceneBindings bindings = root.GetComponentInChildren<CombatSceneBindings>();
                if (bindings != null && bindings.isActiveAndEnabled) return bindings.BuildBattleConfig();
            }
            return null;
        }

        /// <summary>Assembles a runtime session and opens its battle UI.</summary>
        /// <param name="scene">Scene the session belongs to.</param>
        /// <param name="config">Battle configuration.</param>
        /// <param name="preloadAssets">Whether to check and preload the required unit assets.</param>
        /// <param name="cancellation">Transition deadline or application exit.</param>
        /// <returns>Whether this session is ready to start.</returns>
        private async Task<bool> PrepareSceneBattleAsync(Scene scene, CombatBattleConfig config, bool preloadAssets,
            CancellationToken cancellation)
        {
            int session = await BeginBattleAsync(config);
            if (session == 0) return false;
            if (session != BattleSessionId || !scene.isLoaded || cancellation.IsCancellationRequested)
            {
                EndBattle(session);
                return false;
            }

            battleScene = scene;
            sceneStageId = config.StageId;
            sceneRankThresholds = config.RankThresholds;
            SceneManager.sceneUnloaded += HandleBattleSceneUnloaded;
            if (preloadAssets && !await PreloadUnitAssetsAsync(config, cancellation)) return false;
            if (session != BattleSessionId || cancellation.IsCancellationRequested) return false;

            PanelManager panels = PanelManager.Instance;
            Task<CombatPanel> hud = panels.OpenPanelAsync<CombatPanel>(UIPath.COMBATPANEL, UILayer.Mid, 3,
                cancellation: cancellation);
            Task<StatPanel> stats = panels.OpenPanelAsync<StatPanel>(UIPath.STATPANEL, UILayer.Bot, 2,
                cancellation: cancellation);
            Task<CombatStatePanel> banner = panels.OpenPanelAsync<CombatStatePanel>(UIPath.COMBATSTATEPANEL, UILayer.Top, 2,
                cancellation: cancellation);
            await Task.WhenAll(hud, stats, banner);
            if (session != BattleSessionId || cancellation.IsCancellationRequested) return false;
            combatPanel = await hud;
            statPanel = await stats;
            statePanel = await banner;
            return combatPanel != null && statPanel != null && statePanel != null;
        }

        /// <summary>Preloads unit views and verifies the selected units' configuration and idle behavior.</summary>
        /// <param name="config">Battle configuration and formation snapshot.</param>
        /// <param name="cancellation">Transition deadline or application exit.</param>
        /// <returns>Whether the required assets exist.</returns>
        private async Task<bool> PreloadUnitAssetsAsync(CombatBattleConfig config, CancellationToken cancellation)
        {
            CombatViewService views = Views;
            var scope = new ResourceScope($"Battle:{config.StageId}:UnitConfigs");
            unitConfigScope = scope;
            var viewIds = new HashSet<string>(config.DeployUnitIds);
            foreach (WaveGroup group in BattleDataModule.GetWaveGroups(config.StageId))
            foreach (WaveRow row in group.Rows)
            foreach (WaveSpawnEntry point in row.TimePoints)
            foreach (var enemy in point.Units)
                viewIds.Add(enemy.EnemyId);

            var pending = new List<Task<bool>>(viewIds.Count + config.DeployUnitIds.Length);
            foreach (string unitId in viewIds) pending.Add(PreloadViewAsync(unitId));
            foreach (string unitId in config.DeployUnitIds) pending.Add(PreloadConfigAsync(unitId));

            while (pending.Count > 0 && !cancellation.IsCancellationRequested)
            {
                Task<bool> completed = await Task.WhenAny(pending);
                pending.Remove(completed);
                if (await completed) continue;
                ObserveLateFailure(Task.WhenAll(pending));
                return false;
            }
            if (pending.Count > 0) ObserveLateFailure(Task.WhenAll(pending));
            return !cancellation.IsCancellationRequested && unitConfigScope == scope;

            async Task<bool> PreloadViewAsync(string unitId) => await views.LoadViewPrefabAsync(unitId) != null;

            async Task<bool> PreloadConfigAsync(string unitId)
            {
                UnitConfig unitConfig = await UnitConfigLibrary.GetAsync(unitId, scope);
                if (cancellation.IsCancellationRequested || unitConfigScope != scope) return false;
                if (unitConfig != null && unitConfig.TryGetBehaviorClip("NormalIdle", out _)) return true;
                Debug.LogError($"[CombatService] '{unitId}' is missing its unit configuration or NormalIdle behavior.");
                return false;
            }
        }

        /// <summary>Advances the battle and handles its debug panel shortcut.</summary>
        private void Update()
        {
            if (!sceneBattleRunning) return;

            if (Input.GetKeyDown(KeyCode.F5))
            {
                PanelManager panels = PanelManager.Instance;
                if (panels.GetPanel<HsmDebugPanel>(UIPath.HSMDEBUGPANEL) != null) panels.ClosePanel(UIPath.HSMDEBUGPANEL);
                else panels.OpenPanel<HsmDebugPanel>(UIPath.HSMDEBUGPANEL, UILayer.Top, 1);
            }
            Tick(Time.deltaTime);
        }

        /// <summary>Releases the active session when its scene is unloaded.</summary>
        /// <param name="scene">Unloaded scene.</param>
        private void HandleBattleSceneUnloaded(Scene scene)
        {
            if (scene == battleScene) Reset();
        }

        /// <summary>写入通关结果，横幅播放完成后由战斗服务发起返回选关的加载任务。</summary>
        private async void HandleSceneOutcome(BattleOutcome outcome)
        {
            if (!sceneBattleRunning || outcome == BattleOutcome.Ongoing) return;
            int session = BattleSessionId;
            bool saved = true;
            if (outcome == BattleOutcome.Victory)
            {
                try
                {
                    StageRank rank = StageProgressManager.EvaluateRank(GuardHp, GuardMaxHp, sceneRankThresholds);
                    StageProgressManager.Instance.RecordClear(sceneStageId, rank);
                }
                catch (Exception exception)
                {
                    saved = false;
                    Debug.LogError($"[CombatService] 关卡 '{sceneStageId}' 结算保存失败：{exception}");
                }
            }

            CombatStatePanel banner = statePanel;
            if (banner == null)
                banner = await PanelManager.Instance.OpenPanelAsync<CombatStatePanel>(
                    UIPath.COMBATSTATEPANEL, UILayer.Top, 2);
            if (session != BattleSessionId) return;
            statePanel = banner;
            if (banner == null) ReturnToStages(session, saved);
            else banner.ShowOutcome(outcome, () => ReturnToStages(session, saved));
        }

        private async void ReturnToStages(int session, bool saved)
        {
            if (session != BattleSessionId || !sceneBattleRunning) return;
            var request = new LoadingPanel.Request(
                () => OpenLobbyAsync(true),
                () => RecoverLobbyAsync("Could not open stage selection"),
                () =>
                {
                    if (!saved) EventCenter.Instance.SetEventTrigger(EventNames.NoticeRequested,
                        "Could not save battle results");
                });
            if (!await LoadingPanel.TrySubmitAsync(request) && session == BattleSessionId)
            {
                Debug.LogError("[CombatService] 无法打开结算过渡面板。");
                await RecoverLobbyAsync("Could not open stage selection");
            }
        }

        /// <summary>Unregisters runtime callbacks and releases scene-owned panels and leases.</summary>
        private void StopSceneBattle()
        {
            sceneBattleRunning = false;
            enabled = false;
            OutcomeDecided -= HandleSceneOutcome;
            // sceneUnloaded 回调时场景可能已失效，仍需撤销本次订阅和在途面板。
            bool hadScene = battleScene != default;
            if (hadScene) SceneManager.sceneUnloaded -= HandleBattleSceneUnloaded;
            battleScene = default;
            sceneStageId = null;
            sceneRankThresholds = null;

            if (Application.isPlaying && !isolated && (hadScene || combatPanel != null || statPanel != null || statePanel != null))
            {
                // 按名关闭本次战斗拥有的面板，尚在加载的同名请求也一并取消。
                PanelManager panels = PanelManager.Instance;
                panels.ClosePanel(UIPath.HSMDEBUGPANEL);
                panels.ClosePanel(UIPath.COMBATSTATEPANEL);
                panels.ClosePanel(UIPath.COMBATPANEL);
                panels.ClosePanel(UIPath.STATPANEL);
            }
            combatPanel = null;
            statPanel = null;
            statePanel = null;
            unitConfigScope?.Dispose();
            unitConfigScope = null;
        }

        /// <summary>等待 Unity 加载并激活目标场景。</summary>
        /// <param name="sceneName">构建设置中的场景名。</param>
        /// <returns>目标场景已激活时返回 true。</returns>
        private static async Task<bool> LoadSceneAsync(string sceneName)
        {
            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError($"[CombatService] Scene '{sceneName}' is not available.");
                return false;
            }

            AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);
            if (operation == null) return false;

            while (!operation.isDone)
                await Task.Yield();

            return SceneManager.GetActiveScene().name == sceneName;
        }

        /// <summary>Runs transition work with a deadline and converts exceptions into a failed result.</summary>
        /// <param name="operationName">Label for timeout diagnostics.</param>
        /// <param name="run">Transition work receiving cancellation.</param>
        /// <returns>Whether the operation completed successfully.</returns>
        private static async Task<bool> RunWithDeadlineAsync(string operationName, Func<CancellationToken, Task<bool>> run)
        {
            using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(Application.exitCancellationToken);
            try
            {
                Task timeout = Task.Delay(TransitionTimeoutMs, cancellation.Token);
                Task<bool> operation = run(cancellation.Token);
                if (await Task.WhenAny(operation, timeout) == operation) return await operation;
                if (!cancellation.IsCancellationRequested) Debug.LogError($"[CombatService] {operationName} timed out.");
                ObserveLateFailure(operation);
                return false;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                return false;
            }
            finally
            {
                cancellation.Cancel();
            }
        }

        /// <summary>Observes work that may finish after cancellation or an early failure.</summary>
        /// <param name="operation">Outstanding task.</param>
        private static async void ObserveLateFailure(Task operation)
        {
            try
            {
                await operation;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }
    }
}
