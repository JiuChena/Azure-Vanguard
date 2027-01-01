using Core.Base;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Business.UI
{
    /// <summary>显示启动开场动画和启动器传入的总进度。</summary>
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

        // 仅在整数百分比增加时刷新文本。
        private int displayedPercent = -1;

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

        /// <summary>启动进度由启动器直接传入，无需订阅全局事件。</summary>
        protected override void EventInit() { }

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
            displayedPercent = -1;
            SetProgress(0f);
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

        #region 启动进度

        /// <summary>启动器确认大厅场景激活后关闭面板，忽略回退请求。</summary>
        public override void Reback() { }

        /// <summary>刷新总进度文本，忽略重复或回退的百分比。</summary>
        /// <param name="progress">预热与场景加载加权后的进度，范围为 0 到 1。</param>
        internal void SetProgress(float progress)
        {
            int percent = Mathf.RoundToInt(Mathf.Clamp01(progress) * 100f);
            if (percent <= displayedPercent) return;
            displayedPercent = percent;
            if (processText != null) processText.text = $"Loading: {percent}%";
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
}
