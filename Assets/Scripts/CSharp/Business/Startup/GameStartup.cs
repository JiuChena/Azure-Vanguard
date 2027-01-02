using Business.UI;
using Core.Base;
using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Business.Startup
{
    /// <summary>按场景配置运行启动步骤，管理引导面板、进度和大厅交接。</summary>
    public sealed class GameStartup : MonoBehaviour
    {
        // 启动步骤资产，按 Inspector 列表顺序执行。
        [SerializeField, Tooltip("拖入启动配置资产，按列表从上到下执行。")]
        private PreloadStepDefinitionSO[] steps = Array.Empty<PreloadStepDefinitionSO>();

        // 从列表开头取出在显示启动面板前执行的步骤数。
        [SerializeField, Min(0), Tooltip("打开启动面板前执行的步骤数。有效范围为 0 到列表长度。")]
        private int stepsBeforePanel = 2;

        // 面板显示期间的预热占前 20%，剩余进度由大厅场景加载推进。
        private const float WarmupWeight = 0.2f;

        #region 启动流程

        /// <summary>
        /// 初始化启动依赖，执行配置中的步骤，并在开场动画和预热都完成后开始加载大厅。
        /// </summary>
        private async void Start()
        {
            try
            {
                // 先初始化地址资源，再执行依赖它的步骤。
                PanelManager.ConfigureCanvas(CorePathDependencies.CanvasAddress);
                AudioDataManager.ConfigureStorage(CorePathDependencies.AudioFolder, CorePathDependencies.AudioFile);
                await PreloaderService.InitializeAddressablesAsync();
                var preloader = new PreloaderService(steps);

                // 完成面板打开前的步骤，再启用全局提示面板。
                int panelStep = Mathf.Clamp(stepsBeforePanel, 0, steps.Length);
                await preloader.RunStepsAsync(0, panelStep);
                PanelManager.Instance.OpenPanel<NoticePanel>(UIPath.NOTICEPANEL, UILayer.System, 2);

                PreloadPanel panel = await PanelManager.Instance.OpenPanelAsync<PreloadPanel>(
                    UIPath.PRELOADERPANEL, UILayer.Top, 3);
                if (panel == null) throw new InvalidOperationException("启动面板打开失败。");

                // 剩余步骤在开场动画播放期间运行，两者完成后才切换场景。
                var displayFinished = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                panel.AddDisplayFinishedListener(() => displayFinished.TrySetResult(true));
                await Task.WhenAll(displayFinished.Task, preloader.RunStepsAsync(panelStep, steps.Length,
                    value =>
                    {
                        if (panel != null) panel.SetProgress(value * WarmupWeight);
                    }));

                await LoadHomeSceneAsync(panel);
            }
            catch (Exception exception)
            {
                Debug.LogError($"[GameStartup] 启动失败：{exception}", this);
            }
        }

        #endregion

        #region 场景进度与大厅交接

        /// <summary>加载大厅并上报场景进度，场景激活后打开大厅面板。</summary>
        /// <param name="panel">跨场景保留的启动面板，由启动器直接刷新进度。</param>
        /// <returns>大厅场景激活并提交开板请求后完成的任务。</returns>
        private static async Task LoadHomeSceneAsync(PreloadPanel panel)
        {
            AsyncOperation operation = SceneManager.LoadSceneAsync(SceneNames.Home);
            if (operation == null) throw new InvalidOperationException("无法发起大厅场景加载。");

            while (!operation.isDone)
            {
                if (panel != null) panel.SetProgress(Mathf.Lerp(WarmupWeight, 1f, operation.progress));
                await Task.Yield();
            }

            if (SceneManager.GetActiveScene().name != SceneNames.Home)
                throw new InvalidOperationException("大厅场景未激活。");

            // 引导场景卸载后，由独立于组件的异步流程完成大厅交接。
            if (panel != null)
            {
                panel.SetProgress(1f);
                PanelManager.Instance.ClosePanel(panel);
            }
            PanelManager.Instance.OpenPanel<HomePanel>(UIPath.HOMEPANEL, UILayer.Bot, 1);
        }

        #endregion
    }
}
