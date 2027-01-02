using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Core.Base
{
    /// <summary>
    /// 集中管理面板生命周期与 Canvas 排序。
    /// </summary>
    public sealed class PanelManager
    {
        private static PanelManager instance;
        private static string canvasAddress;

        /// <summary>首次获取面板管理器之前，由项目启动入口指定共享画布地址。</summary>
        /// <param name="address">根节点带有画布组件的预制体地址。</param>
        public static void ConfigureCanvas(string address)
        {
            if (string.IsNullOrWhiteSpace(address)) throw new ArgumentException("画布地址不能为空。", nameof(address));
            if (instance != null && canvasAddress != address)
                throw new InvalidOperationException("面板管理器运行期间不能切换画布。");
            canvasAddress = address;
        }

        /// <summary>主线程首次取用时才加载根 Canvas、注册 ESC。仅查询排序不启动 UI。</summary>
        public static PanelManager Instance => instance ??= new PanelManager();

        // 已打开面板注册表：面板名 → 面板实例；用于去重与查询。
        private readonly Dictionary<string, PanelBase> panelsDic = new Dictionary<string, PanelBase>();
        // 共享 Canvas 的异步加载任务，首次打开面板时等待完成。
        private readonly Task<AsyncOperationHandle<GameObject>> canvasLoadTask;
        // 每次打开独占资源作用域。同名请求关闭后重开，旧请求只能释放自己的资源。
        private readonly Dictionary<string, ResourceScope> opening = new Dictionary<string, ResourceScope>();

        // 共享根 Canvas 负责渲染相机和屏幕适配。
        private Canvas canvas;

        private PanelManager()
        {
            // 预加载共享 Canvas 资源，并监听每帧输入以处理 ESC 回退。
            canvasLoadTask = AssetGroupService.AcquireAssetAsync<GameObject>(
                canvasAddress ?? throw new InvalidOperationException("请先调用 PanelManager.ConfigureCanvas 配置共享画布。"),
                ResourceScope.Persistent);
#if ENABLE_LEGACY_INPUT_MANAGER
            PublicMono.Instance.AddListener(HandleEscape);
#endif
        }

        /// <summary>
        /// 打开指定类型的面板：校验去重、确保 Canvas、加载资源、实例化到目标层级并注入资源作用域。
        /// </summary>
        /// <typeparam name="T">面板脚本类型。</typeparam>
        /// <param name="panelName">面板资源名与注册名。</param>
        /// <param name="layer">面板的 UI 大层级。</param>
        /// <param name="index">大层级内的排序偏移，范围为 0–999。</param>
        /// <param name="callback">面板打开完成后的回调。</param>
        /// <param name="rebackPanel">要返回的已打开面板；传入空值时使用默认目标。</param>
        public void OpenPanel<T>(string panelName, UILayer layer, int index, UnityAction<T> callback = null,
            PanelBase rebackPanel = null) where T : PanelBase
        {
            _ = OpenPanelAsync(panelName, layer, index, callback, rebackPanel);
        }

        /// <summary>只等待本次打开。重复、取消、返回目标已关闭或加载失败时返回空。</summary>
        public async Task<T> OpenPanelAsync<T>(string panelName, UILayer layer, int index,
            UnityAction<T> callback = null, PanelBase rebackPanel = null, CancellationToken cancellation = default)
            where T : PanelBase
        {
            if (string.IsNullOrWhiteSpace(panelName) || cancellation.IsCancellationRequested ||
                panelsDic.ContainsKey(panelName) || opening.ContainsKey(panelName)) return null;

            var panelScope = new ResourceScope($"Panel:{panelName}");
            opening.Add(panelName, panelScope);
            GameObject obj = null;
            T panelScript = null;
            bool delivered = false;
            bool Cancelled() => panelScope.IsDisposed || cancellation.IsCancellationRequested ||
                (!ReferenceEquals(rebackPanel, null) && !IsOpen(rebackPanel));

            try
            {
                int sortingOrder = GetSortingOrder(layer, index);
                await EnsureCanvasLoaded();
                if (Cancelled()) return null;

                var panelHandle = await AssetGroupService
                    .AcquireAssetAsync<GameObject>(panelName, panelScope);
                if (Cancelled()) return null;

                // 直接挂到共享 Canvas，使用面板自己的根 Canvas 排序。
                obj = GameObject.Instantiate(panelHandle.Result, canvas.transform);
                obj.name = panelName;
                Canvas panelCanvas = obj.GetComponent<Canvas>();
                if (panelCanvas == null) throw new InvalidOperationException($"{panelName} requires a root Canvas.");
                panelCanvas.worldCamera = canvas.worldCamera;
                panelCanvas.sortingLayerID = canvas.sortingLayerID;
                panelCanvas.overrideSorting = true;
                panelCanvas.sortingOrder = sortingOrder;

                // 注入面板作用域和导航目标，再注册面板实例。
                panelScript = obj.GetComponent<T>();
                if (panelScript == null) throw new InvalidOperationException($"{panelName} 缺少 {typeof(T).Name} 组件。");
                if (Cancelled()) return null;
                panelScript.PanelCanvas = panelCanvas;
                panelScript.ResourceScope = panelScope;
                panelScript.PanelName = panelName;
                panelScript.RebackPanel = rebackPanel;
                opening.Remove(panelName);
                panelsDic.Add(panelName, panelScript);

                panelScript.DisplayPanel();
                if (IsOpen(panelScript)) callback?.Invoke(panelScript);
                delivered = true;
                return IsOpen(panelScript) ? panelScript : null;
            }
            catch (OperationCanceledException) when (Cancelled())
            {
                return null;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                return null;
            }
            finally
            {
                if (!delivered)
                {
                    if (opening.TryGetValue(panelName, out ResourceScope pending) && pending == panelScope)
                        opening.Remove(panelName);
                    if (IsOpen(panelScript)) panelsDic.Remove(panelName);
                    if (obj != null) GameObject.Destroy(obj);
                    // 已交给面板的作用域由 OnDestroy 释放，即使打开回调抛错也先回收业务条目。
                    if (panelScript == null || panelScript.ResourceScope != panelScope) panelScope.Dispose();
                }
            }
        }
        
        /// <summary>
        /// 先执行回调，再撤销同名打开请求并关闭已注册实例。
        /// </summary>
        /// <param name="panelName">需要关闭的面板注册名。</param>
        /// <param name="callback">关闭流程开始时执行的回调。</param>
        public void ClosePanel(string panelName, UnityAction callback = null)
        {
            callback?.Invoke();
            if (opening.Remove(panelName, out ResourceScope pending)) pending.Dispose();
            panelsDic.TryGetValue(panelName, out PanelBase panel);
            ClosePanel(panel);
        }

        /// <summary>
        /// 关闭指定面板实例：播放退出动画，按非缩放时间延迟销毁并释放资源。
        /// 面板不在字典中（正在关闭/已关闭/非管理器打开）则忽略，避免重复关闭。
        /// </summary>
        public void ClosePanel(PanelBase panel, UnityAction callback = null)
        {
            callback?.Invoke();
            if (IsOpen(panel))
            {
                // 从注册表移除后再播退出动画。
                panelsDic.Remove(panel.PanelName);
                panel.RebackPanel = null;
                panel.HidePanel();

                // Destroy 在帧末生效，作用域由 PanelBase.OnDestroy 在业务回收条目后释放。
                UnityAction destroyAndRelease = () =>
                {
                    if (panel == null) return;
                    panel.DestroyPanel();
                };

                // 关闭倒计时与 UI 动画一样使用非缩放时间。
                if (panel.CloseDelay > 0f) Timer.Instance.AddUnscaledTimerEvent(panel.CloseDelay, destroyAndRelease, panel);
                else destroyAndRelease();
            }
        }

        /// <summary>检查该面板实例是否仍在注册表中，正在关闭的实例不算已打开。</summary>
        public bool IsOpen(PanelBase panel)
        {
            return panel != null && !string.IsNullOrEmpty(panel.PanelName)
                && panelsDic.TryGetValue(panel.PanelName, out PanelBase registered) && registered == panel;
        }

        /// <summary>从当前面板返回，不重新加载目标面板。</summary>
        internal void Reback(PanelBase source)
        {
            if (!IsOpen(source)) return;

            PanelBase target = source.RebackPanel;
            if (!IsOpen(target))
            {
                target = null;
                foreach (PanelBase panel in panelsDic.Values)
                {
                    if (panel == null || !panel.IsDefaultRebackPanel) continue;

                    target = panel;
                    break;
                }
            }
            if (target == null || target == source) return;

            if (!target.gameObject.activeSelf) target.gameObject.SetActive(true);
            ClosePanel(source);
        }

        /// <summary>
        /// 按面板名获取已打开的面板实例。
        /// </summary>
        /// <typeparam name="T">面板脚本类型。</typeparam>
        /// <param name="panelName">面板注册名。</param>
        /// <returns>找到时返回面板实例，否则返回 null 并记录警告。</returns>
        public T GetPanel<T>(string panelName) where T : PanelBase
        {
            if(panelsDic.ContainsKey(panelName)) return panelsDic[panelName] as T;
            else
            {
                Debug.LogWarning($"[{panelName}]面板不存在");
                return null;
            }
        }

        /// <summary>
        /// 计算大层级基值与层内索引之和。
        /// </summary>
        internal static int GetSortingOrder(UILayer layer, int index)
        {
            if (layer != UILayer.Bot && layer != UILayer.Mid && layer != UILayer.Top && layer != UILayer.System)
            {
                throw new ArgumentOutOfRangeException(nameof(layer), layer, "Unknown UI layer.");
            }
            if (index < 0 || index >= 1000)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index, "UI layer index must be 0–999.");
            }
            return (int)layer + index;
        }

        /// <summary>
        /// 确保共享 Canvas 已实例化；仅首次打开时执行加载。
        /// </summary>
        private async Task EnsureCanvasLoaded()
        {
            // 已加载则直接返回。
            if (canvas != null) return;

            // 等待 Canvas 资源异步加载完成。
            var canvasHandle = await canvasLoadTask;
            if (canvas != null) return;

            // 加载失败时抛出异常由调用方捕获。
            if (canvasHandle.Result == null) throw new Exception("Canvas load failed.");

            // 实例化 Canvas 并设为不随场景销毁。
            GameObject obj = GameObject.Instantiate(canvasHandle.Result);
            canvas = obj.GetComponent<Canvas>();
            canvas.worldCamera = CameraManager.Instance.Get(CameraType.UI);
            GameObject.DontDestroyOnLoad(obj);
        }

#if ENABLE_LEGACY_INPUT_MANAGER
        /// <summary>旧输入系统的返回快捷键。</summary>
        private void HandleEscape()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) RebackTopPanel();
        }
#endif

        /// <summary>将返回操作交给最前方的活动面板，供自定义输入系统调用。</summary>
        public void RebackTopPanel()
        {
            PanelBase panel = FindEscapeTarget();
            if (panel != null) panel.Reback();
        }

        /// <summary>按 Canvas 排序查找最前方可接收 ESC 的活动面板。</summary>
        private PanelBase FindEscapeTarget()
        {
            PanelBase target = null;
            foreach (PanelBase panel in panelsDic.Values)
            {
                if (panel == null || !panel.isActiveAndEnabled || !panel.ReceivesEscape
                    || !panel.PanelCanvas.isActiveAndEnabled) continue;

                if (target == null || panel.PanelCanvas.sortingOrder > target.PanelCanvas.sortingOrder
                    || (panel.PanelCanvas.sortingOrder == target.PanelCanvas.sortingOrder
                        && panel.PanelCanvas.renderOrder > target.PanelCanvas.renderOrder))
                {
                    target = panel;
                }
            }
            return target;
        }
    }
}
