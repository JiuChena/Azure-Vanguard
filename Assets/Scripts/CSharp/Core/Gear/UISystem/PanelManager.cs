using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Events;

namespace Core.Gear
{
    /// <summary>
    /// 集中管理面板生命周期与 Canvas 排序。
    /// </summary>
    public class PanelManager
    {
        // 单例实例，静态只读保证首次访问时创建。
        private static readonly PanelManager instance = new PanelManager();
        /// <summary>获取面板管理器单例。</summary>
        public static PanelManager Instance => instance;

        // 已打开面板注册表：面板名 → 面板实例；用于去重与查询。
        private readonly Dictionary<string, PanelBase> panelsDic = new Dictionary<string, PanelBase>();
        // 共享 Canvas 的异步加载任务，首次打开面板时等待完成。
        private readonly Task<ResourceLease<GameObject>> canvasLoadTask;
        private int pendingPanelOpens;

        /// <summary>是否仍有面板打开请求正在执行。</summary>
        public bool HasPendingPanelOpens => pendingPanelOpens > 0;

        // 共享根 Canvas 负责渲染相机和屏幕适配。
        private Canvas canvas;

        public PanelManager()
        {
            // 预加载共享 Canvas 资源，并监听每帧输入以处理 ESC 回退。
            canvasLoadTask = AddressableManager.Instance.AcquirePersistentAssetAsync<GameObject>(CorePathDependencies.Addressable_UISystem_Canvas);
            PublicMono.Instance.AddListener(HandleEscape);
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
        public async void OpenPanel<T>(string panelName, UILayer layer, int index, UnityAction<T> callback = null,
            PanelBase rebackPanel = null) where T : PanelBase
        {
            ResourceScope panelScope = null;
            GameObject obj = null;
            bool registered = false;
            try
            {
                // 校验排序范围及面板注册状态，防止索引跨越大层级。
                int sortingOrder = GetSortingOrder(layer, index);
                if (panelsDic.ContainsKey(panelName)) return;

                // 为字典加入面板实例并校验 CanvasRoot 是否加载完毕。
                panelsDic.Add(panelName, null);
                registered = true;
                pendingPanelOpens++;
                await EnsureCanvasLoaded();

                // 创建资源作用域，面板资源随作用域统一释放。
                panelScope = new ResourceScope($"Panel:{panelName}");

                // 加载面板资源。
                ResourceLease<GameObject> panelLease = await AddressableManager.Instance.AcquireAssetAsync<GameObject>(panelName, panelScope);

                // 直接挂到共享 Canvas，使用面板自己的根 Canvas 排序。
                obj = GameObject.Instantiate(panelLease.Asset, canvas.transform);
                obj.name = panelName;
                Canvas panelCanvas = obj.GetComponent<Canvas>();
                if (panelCanvas == null) throw new InvalidOperationException($"{panelName} requires a root Canvas.");
                panelCanvas.worldCamera = canvas.worldCamera;
                panelCanvas.sortingLayerID = canvas.sortingLayerID;
                panelCanvas.overrideSorting = true;
                panelCanvas.sortingOrder = sortingOrder;

                // 注入面板作用域和导航目标，再注册面板实例。
                T panelScript = obj.GetComponent<T>();
                panelScript.PanelCanvas = panelCanvas;
                panelScript.ResourceScope = panelScope;
                panelScript.PanelName = panelName;
                panelScript.RebackPanel = rebackPanel;
                panelsDic[panelName] = panelScript;

                panelScript.DisplayPanel();
                callback?.Invoke(panelScript);
            }
            catch (Exception exception)
            {
                // 打开失败时回滚注册并释放资源作用域。
                Debug.LogException(exception);
                if (registered) panelsDic.Remove(panelName);
                if (obj != null) GameObject.Destroy(obj);
                panelScope?.Dispose();
            }
            finally
            {
                if (registered) pendingPanelOpens--;
            }
        }
        
        /// <summary>
        /// 按面板名关闭面板：先查字典找到实例，再转交实例关闭流程。
        /// </summary>
        /// <param name="panelName">需要关闭的面板注册名。</param>
        /// <param name="callback">关闭完成后的回调。</param>
        public void ClosePanel(string panelName, UnityAction callback = null)
        {
            panelsDic.TryGetValue(panelName, out PanelBase panel);
            ClosePanel(panel, callback);
        }

        /// <summary>
        /// 关闭指定面板实例：播退出动画，退出动画放完后由 Timer 延迟统一执行销毁与资源释放。
        /// 面板不在字典中（正在关闭/已关闭/非管理器打开）则忽略，避免重复关闭。
        /// </summary>
        public void ClosePanel(PanelBase panel, UnityAction callback = null)
        {
            if (IsOpen(panel))
            {
                // 从注册表移除后再播退出动画。
                panelsDic.Remove(panel.PanelName);
                panel.RebackPanel = null;
                panel.HidePanel();

                // 面板资源释放与销毁：先销毁 GameObject 再释放资源作用域。
                UnityAction destroyAndRelease = () =>
                {
                    if (panel == null) return;
                    panel.DestroyPanel();
                    panel.ResourceScope?.Dispose();
                };

                // 延迟销毁以留出退出动画时间；延迟为 0 时立即销毁。
                if (panel.CloseDelay > 0f) Timer.Instance.AddTimerEvent(panel.CloseDelay, destroyAndRelease);
                else destroyAndRelease();
            }

            callback?.Invoke();
        }

        /// <summary>
        /// 关闭当前已打开的非常驻面板，不触发回退。
        /// </summary>
        public void CloseAllPanels()
        {
            var openPanels = new List<PanelBase>(panelsDic.Values);
            foreach (PanelBase panel in openPanels)
            {
                if (panel != null && !panel.ResidentPanel) ClosePanel(panel);
            }
        }

        /// <summary>检查该面板实例是否仍在注册表中，正在关闭的实例不算已打开。</summary>
        internal bool IsOpen(PanelBase panel)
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
            ResourceLease<GameObject> canvasLease = await canvasLoadTask;
            if (canvas != null) return;

            // 加载失败时抛出异常由调用方捕获。
            if (canvasLease == null || canvasLease.Asset == null) throw new Exception("Canvas load failed.");

            // 实例化 Canvas 并设为不随场景销毁。
            GameObject obj = GameObject.Instantiate(canvasLease.Asset);
            canvas = obj.GetComponent<Canvas>();
            canvas.worldCamera = CameraManager.Instance.Get(CameraType.UI);
            GameObject.DontDestroyOnLoad(obj);
        }

        /// <summary>
        /// 将 ESC 按键交给最前方可接收该按键的活动面板。
        /// </summary>
        private void HandleEscape()
        {
            if (!Input.GetKeyDown(KeyCode.Escape)) return;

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
