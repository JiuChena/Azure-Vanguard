using Business.UI;
using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.SceneManagement;

namespace Core.Base
{
    /// <summary>按场景配置运行启动步骤，管理引导面板、进度和大厅交接。</summary>
    public sealed class PreloaderService : MonoBehaviour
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
                await InitializeAddressablesAsync();

                // 完成面板打开前的步骤，再启用全局提示面板。
                int panelStep = Mathf.Clamp(stepsBeforePanel, 0, steps.Length);
                await RunStepsAsync(0, panelStep);
                PanelManager.Instance.OpenPanel<NoticePanel>(UIPath.NOTICEPANEL, UILayer.System, 2);

                PreloadPanel panel = await PanelManager.Instance.OpenPanelAsync<PreloadPanel>(
                    UIPath.PRELOADERPANEL, UILayer.Top, 3);
                if (panel == null) throw new InvalidOperationException("启动面板打开失败。");

                // 剩余步骤在开场动画播放期间运行，两者完成后才切换场景。
                var displayFinished = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                panel.AddDisplayFinishedListener(() => displayFinished.TrySetResult(true));
                await Task.WhenAll(displayFinished.Task, RunStepsAsync(panelStep, steps.Length,
                    value =>
                    {
                        if (panel != null) panel.SetProgress(value * WarmupWeight);
                    }));

                await LoadHomeSceneAsync(panel);
            }
            catch (Exception exception)
            {
                Debug.LogError($"[PreloaderService] 启动失败：{exception}", this);
            }
        }

        /// <summary>
        /// 等待 Addressables 初始化并校验结果，结束后释放本次初始化句柄。
        /// </summary>
        /// <returns>初始化成功时完成的任务，初始化失败时传播异常。</returns>
        private static async Task InitializeAddressablesAsync()
        {
            var initialization = Addressables.InitializeAsync(false);
            try
            {
                await initialization.Task;
                if (initialization.Status != AsyncOperationStatus.Succeeded)
                    throw initialization.OperationException ?? new InvalidOperationException("Addressables 初始化失败。");
            }
            finally
            {
                if (initialization.IsValid()) Addressables.Release(initialization);
            }
        }

        /// <summary>
        /// 顺序运行指定区间的启动步骤，把每个步骤的局部进度折算成当前区间的进度。
        /// </summary>
        /// <param name="start">第一个步骤的索引，可以等于结束索引。</param>
        /// <param name="end">区间的结束索引，不包含该索引对应的步骤。</param>
        /// <param name="reportProgress">接收 0 到 1 的区间进度，为空时省略上报。</param>
        /// <returns>区间执行完毕时完成的任务，步骤抛出的异常交给启动入口记录。</returns>
        private async Task RunStepsAsync(int start, int end, Action<float> reportProgress = null)
        {
            // 给区间内每个列表位置分配相同的进度份额，跳过未配置的步骤。
            int count = end - start;
            for (int i = start; i < end; i++)
            {
                PreloadStepDefinitionSO definition = steps[i];
                if (definition == null) continue;

                int index = i - start;
                await definition.RunAsync(
                    fraction => reportProgress?.Invoke((index + Mathf.Clamp01(fraction)) / count));
                reportProgress?.Invoke((index + 1f) / count);
            }

            // 空区间或末尾存在空项时也补报区间完成。
            reportProgress?.Invoke(1f);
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
