using Core.Gear;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>显示启动开场动画与加载进度，并在总进度达到完成时关闭。</summary>
public class PreloadPanel : PanelBase
{
    // 用于标题遮板溶解的材质，面板会写入其溶解度属性。
    [SerializeField, Tooltip("标题遮板使用的溶解材质，需包含 _DissolveAmount 属性。")]
    private Material dissolveMaterial;

    // 动画使用的溶解度，显示期间同步到材质。
    [Range(0f, 1f)]
    [SerializeField, Tooltip("标题遮板的溶解度，0 为完整显示，1 为完全消失。")]
    private float dissolveAmount;

    // 显示预热与场景加载合计进度的文本。
    [SerializeField, Tooltip("显示启动总进度的文本，范围为 0% 到 100%。")]
    private TMP_Text processText;

    // 记录是否已请求关闭，防止完成事件重复触发关闭流程。
    private bool loadFinished;

    // 记录本次显示的开场动画是否已播放完成。
    private bool displayAnimDone;

    // 首个有效动画状态的哈希，用于检测是否已经切出开场状态。
    private int displayStateHash;

    // 记录是否已捕获用于判断开场完成的动画状态。
    private bool displayStateCaptured;

    // 待通知的开场动画完成回调，执行后清空。
    private UnityAction displayFinished;

    // 缓存溶解度材质属性的标识，供逐帧更新使用。
    private static readonly int DissolveAmountId = Shader.PropertyToID("_DissolveAmount");

    /// <summary>
    /// 溶解度参数：0 完整显示，1 完全消失；赋值即写入溶解材质。
    /// </summary>
    public float DissolveAmount
    {
        get => dissolveAmount;
        set
        {
            dissolveAmount = Mathf.Clamp01(value);
            ApplyDissolve();
        }
    }

    #region 面板初始化与更新

    /// <summary>订阅启动进度汇总器广播的总进度事件。</summary>
    protected override void EventInit()
    {
        EventCenter.Instance.Register<float>(EventNames.PreloadProgressChanged, OnLoadProgressChanged);
    }

    /// <summary>初始化遮板材质的溶解度。</summary>
    protected override void ComponentInit()
    {
        ApplyDissolve();
    }

    /// <summary>同步动画驱动的溶解度，并在开场完成后通知监听者。</summary>
    protected override void OnUpdate()
    {
        ApplyDissolve();

        // 每次显示只通知一次开场完成，通知后释放回调引用。
        if (!displayAnimDone && IsDisplayAnimFinished())
        {
            displayAnimDone = true;
            displayFinished?.Invoke();
            displayFinished = null;
        }
    }

    #endregion

    #region 开场动画

    /// <summary>
    /// 注册开场完成回调，已标记开场完成时立即执行。
    /// </summary>
    /// <param name="action">开场完成后要执行的动作，为空时忽略。</param>
    public void AddDisplayFinishedListener(UnityAction action)
    {
        if (displayAnimDone) action?.Invoke();
        else displayFinished += action;
    }

    /// <summary>重置开场动画的完成判定，开场由 Animator 默认状态自动播放。</summary>
    public override void DisplayPanel()
    {
        displayAnimDone = false;
        displayStateCaptured = false;
    }

    /// <summary>
    /// 捕获首个有效动画状态并判断开场是否结束。
    /// </summary>
    /// <returns>无 Animator 或控制器、已切出开场状态或开场已播一遍时为真，其余情况为假。</returns>
    private bool IsDisplayAnimFinished()
    {
        if (animator == null || animator.runtimeAnimatorController == null) return true;

        AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);
        // 等待 Animator 进入首个有效状态，避免把初始化空状态当作开场。
        if (info.length <= 0f) return false;

        if (!displayStateCaptured)
        {
            displayStateHash = info.shortNameHash;
            displayStateCaptured = true;
            return false;
        }

        return info.shortNameHash != displayStateHash || info.normalizedTime >= 1f;
    }

    #endregion

    #region 面板退出

    /// <summary>保持启动面板由加载进度驱动关闭，忽略回退请求。</summary>
    public override void Reback() { }

    /// <summary>
    /// 销毁时取消进度订阅，解除事件中心对面板回调的引用。
    /// </summary>
    protected override void OnDestroy()
    {
        EventCenter.Instance.Unregister<float>(EventNames.PreloadProgressChanged, OnLoadProgressChanged);
        base.OnDestroy();
    }

    /// <summary>
    /// 刷新总进度文本，进度达到 100% 时请求关闭启动面板。
    /// </summary>
    /// <param name="progress">预热与场景加载加权后的进度，范围为 0 到 1。</param>
    private void OnLoadProgressChanged(float progress)
    {
        // 将汇总进度转成整数百分比显示。
        if (processText != null)
            processText.text = $"Loading: {Mathf.RoundToInt(Mathf.Clamp01(progress) * 100)}%";

        // 由面板管理器执行退出流程，场景加载完成后由启动服务打开大厅面板。
        if (progress >= 1f && !loadFinished)
        {
            loadFinished = true;
            PanelManager.Instance.ClosePanel(this);
        }
    }

    #endregion

    /// <summary>
    /// 在已绑定材质时将当前溶解度同步到该材质。
    /// </summary>
    private void ApplyDissolve()
    {
        if (dissolveMaterial == null) return;
        dissolveMaterial.SetFloat(DissolveAmountId, dissolveAmount);
    }
}
