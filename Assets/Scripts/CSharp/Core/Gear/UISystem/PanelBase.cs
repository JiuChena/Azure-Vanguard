using UnityEngine;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine.U2D;
using UnityEngine.UI;

namespace Core.Gear
{
    /// <summary>
    /// UI 面板抽象基类。生命周期：EventInit（Awake）→ ComponentInit（Start）→ OnUpdate（Update）。
    /// 关闭时由 PanelManager 通过 Timer 延迟销毁，给退出动画留出播放时间。
    /// </summary>
    [RequireComponent(typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster))]
    public abstract class PanelBase : MonoBehaviour
    {
        /// <summary>
        /// 隐藏面板后延迟销毁的时间（秒）。
        /// </summary>
        [SerializeField, Tooltip("隐藏面板后延迟销毁的时间（秒），给 Animator 退出动画留出播放时间。")]
        protected float hideDelay = 2f;

        /// <summary>
        /// 面板关闭延迟（秒）。PanelManager 使用非缩放时间推进倒计时。
        /// </summary>
        public float CloseDelay => hideDelay;

        /// <summary>
        /// 面板上的 Animator 组件（延迟缓存，首次访问时 GetComponent）。
        /// </summary>
        protected Animator animator
        {
            get
            {
                if (_animator == null)
                {
                    _animator = GetComponent<Animator>();
                    _animator.updateMode = AnimatorUpdateMode.UnscaledTime;
                }
                return _animator;
            }
        }
        // 延迟缓存的 Animator 组件引用，避免每次访问都查找组件。
        private Animator _animator;

        /// <summary>
        /// 面板资源作用域,由 PanelManager 在打开时注入。面板用它加载自己的业务资源,
        /// 面板组统一在 <see cref="OnDestroy"/> 关闭。
        /// </summary>
        public ResourceScope ResourceScope { get; internal set; }

        // 单图由资源组持有，图集生成的切片由本面板持有。用到时再创建字典。
        private Dictionary<string, Task<Sprite>> spriteLoads;
        private Dictionary<(SpriteAtlas atlas, string name), Sprite> atlasSprites;

        /// <summary>在本面板内复用同名的单图请求，加载失败后允许刷新重试。</summary>
        /// <param name="spriteName">业务选定的图片地址，子资源名与地址相同。</param>
        /// <returns>当前面板资源组持有的图片，组已关闭或加载失败时为空。</returns>
        internal Task<Sprite> LoadSpriteAsync(string spriteName)
        {
            if (this == null || ResourceScope == null || ResourceScope.IsDisposed || string.IsNullOrWhiteSpace(spriteName))
                return Task.FromResult<Sprite>(null);
            spriteLoads ??= new Dictionary<string, Task<Sprite>>();
            if (spriteLoads.TryGetValue(spriteName, out var load)
                && (!load.IsCompleted || (load.IsCompletedSuccessfully && load.Result != null))) return load;

            return spriteLoads[spriteName] = ResourceScope.TryLoadAssetAsync<Sprite>($"{spriteName}[{spriteName}]");
        }

        /// <summary>复用图集生成的切片，使用方只借用，不单独销毁。</summary>
        /// <param name="atlas">本面板加载的图集。</param>
        /// <param name="spriteName">切片名。</param>
        /// <returns>随面板销毁的切片，找不到时为空。</returns>
        internal Sprite GetAtlasSprite(SpriteAtlas atlas, string spriteName)
        {
            if (this == null || ResourceScope == null || ResourceScope.IsDisposed || atlas == null
                || string.IsNullOrEmpty(spriteName)) return null;
            atlasSprites ??= new Dictionary<(SpriteAtlas, string), Sprite>();
            if (!atlasSprites.TryGetValue((atlas, spriteName), out Sprite sprite))
                atlasSprites[(atlas, spriteName)] = sprite = atlas.GetSprite(spriteName);
            return sprite;
        }

        /// <summary>
        /// 面板在 PanelManager 中注册的名字（即 OpenPanel 的 panelName），由管理器在打开时注入。
        /// </summary>
        public string PanelName { get; internal set; }

        /// <summary>根 Canvas，由面板管理器在打开时缓存，用于排序和输入。</summary>
        internal Canvas PanelCanvas { get; set; }

        /// <summary>打开方指定的返回目标；未指定时使用默认目标。</summary>
        public PanelBase RebackPanel { get; internal set; }

        /// <summary>是否作为默认返回目标。</summary>
        internal virtual bool IsDefaultRebackPanel => false;

        /// <summary>是否接收 ESC 按键。</summary>
        public virtual bool ReceivesEscape => true;

        private void Awake() { EventInit(); }
        private void Start() { ComponentInit(); }
        private void Update() { OnUpdate(); }

        /// <summary>
        /// 面板销毁时关闭资源组，统一归还名下的原生句柄。
        /// 任何销毁路径(管理器关闭、场景卸载、直接 Destroy)都会在此兜住。
        /// </summary>
        protected virtual void OnDestroy()
        {
            spriteLoads = null;
            if (atlasSprites != null)
            {
                foreach (Sprite sprite in atlasSprites.Values)
                    if (sprite != null) Destroy(sprite);
                atlasSprites = null;
            }
            if (ResourceScope == null) return;

            ResourceScope.Dispose();
            ResourceScope = null;
        }

        /// <summary>
        /// 面板显示时由 PanelManager 调用。子类可覆写以播放入场动画。
        /// </summary>
        public virtual void DisplayPanel() { }

        /// <summary>
        /// 面板隐藏时由 PanelManager 调用，只负责播退出动画。销毁与资源释放
        /// 由 PanelManager 读取 <see cref="CloseDelay"/> 后通过 Timer 延迟统一编排，
        /// 面板自身不再自毁。
        /// </summary>
        public virtual void HidePanel()
        {
            // 仅触发退出动画（子类覆写时在此播放 Animator），销毁由 PanelManager 的 Timer 回调处理。
        }

        /// <summary>
        /// 立即销毁当前面板 GameObject。
        /// </summary>
        /// <param name="delay">延迟秒数，0 表示立即销毁</param>
        public void DestroyPanel(float delay = 0f)
        {
            Destroy(gameObject, delay);
        }

        /// <summary>
        /// Awake 时调用，子类在此注册事件监听（EventCenter.Register），此时管理器尚未注入面板作用域。
        /// </summary>
        protected abstract void EventInit();

        /// <summary>
        /// Start 时调用，子类在此查找组件引用（GetComponent、Find），此时子物体已就绪。
        /// </summary>
        protected abstract void ComponentInit();

        /// <summary>
        /// Update 时调用，子类按需覆写以执行逐帧刷新。
        /// </summary>
        protected virtual void OnUpdate() { }

        /// <summary>
        /// 返回指定面板或默认面板。子类可重写此方法，优先处理面板内的页面切换，或禁止返回。
        /// </summary>
        public virtual void Reback()
        {
            PanelManager.Instance.Reback(this);
        }
    }
}
