using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace Business.UI
{
    /// <summary>为原生 Button 提供可配置的交互反馈。</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Button), typeof(Animator))]
    public sealed class ButtonExpand : InteractionFeedback, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, ISubmitHandler
    {
        // 鼠标不在按钮上时的动画。
        [Header("按钮动画")]
        [Tooltip("默认状态和鼠标移出时播放。")]
        public AnimationClip normal;
        // 鼠标停在可交互按钮上时的动画。
        [Tooltip("鼠标悬浮在可交互按钮上时播放。")]
        public AnimationClip hover;
        // 按下时播放的动画。
        [FormerlySerializedAs("press")]
        [Tooltip("鼠标左键按下或键盘提交时播放一次，播完回到悬浮或默认状态。")]
        public AnimationClip pressed;

        // 启动时取得同物体的 Button。
        private Button button;
        // 按下动画结束后据此恢复悬浮或默认状态。
        private bool pointerInside;
        // 仅在扩展与原生按钮均可用时播放交互反馈。
        private bool CanInteract => isActiveAndEnabled && button != null && button.IsActive() && button.IsInteractable();

        private void Start()
        {
            button = GetComponent<Button>();
            InitializeFeedback(button, button.onClick);
            if (!HasPersistentAudio) button.onClick.AddListener(PlayAudio);
            RestoreFeedback();
        }

        private void OnEnable()
        {
            if (button != null) RestoreFeedback();
        }

        protected override void OnDisable()
        {
            pointerInside = false;
            base.OnDisable();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            pointerInside = true;
            if (button != null) RestoreFeedback();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            pointerInside = false;
            if (button != null) RestoreFeedback();
        }

        /// <summary>在鼠标左键按下时立即播放反馈。</summary>
        /// <param name="eventData">指针按下事件。</param>
        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left && CanInteract) PlayPress(pressed);
        }

        /// <summary>为键盘或手柄提交保留按下反馈。</summary>
        /// <param name="eventData">原生控件的提交事件。</param>
        public void OnSubmit(BaseEventData eventData)
        {
            if (CanInteract) PlayPress(pressed);
        }

        protected override void RestoreFeedback()
        {
            PlayState(pointerInside && button.IsInteractable() && hover != null ? hover : normal);
        }

        /// <summary>仅在点击确认时播放音效，兼容已迁移的持久化事件。</summary>
        public override void PlayAudio()
        {
            if (CanInteract) base.PlayAudio();
        }
    }
}
