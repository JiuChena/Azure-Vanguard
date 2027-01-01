using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace Business.UI
{
    /// <summary>为原生 Toggle 提供可配置的交互反馈。</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Toggle), typeof(Animator))]
    public sealed class ToggleExpand : InteractionFeedback, IPointerDownHandler, IPointerClickHandler, ISubmitHandler
    {
        // 已选中时的动画。
        [Header("开关动画")]
        [Tooltip("开关处于选中状态时播放。")]
        public AnimationClip selected;
        // 未选中时的动画。
        [Tooltip("开关处于未选中状态时播放。")]
        public AnimationClip unselected;
        // 按下时播放的动画。
        [FormerlySerializedAs("press")]
        [Tooltip("鼠标左键按下或键盘提交时播放一次，播完按开关的实际状态恢复。")]
        public AnimationClip pressed;

        // 启动时取得同物体的 Toggle。
        private Toggle toggle;
        // 仅在扩展与原生开关均可用时播放交互反馈。
        private bool CanInteract => isActiveAndEnabled && toggle != null && toggle.IsActive() && toggle.IsInteractable();

        private void Start()
        {
            toggle = GetComponent<Toggle>();
            InitializeFeedback(toggle, toggle.onValueChanged);
            if (selected != null && unselected != null && toggle.graphic != null)
            {
                toggle.graphic.canvasRenderer.SetAlpha(1f);
                toggle.graphic = null;
            }
            toggle.onValueChanged.AddListener(HandleValueChanged);
            RefreshState();
        }

        private void OnEnable()
        {
            RefreshState();
        }

        /// <summary>静默修改 Toggle 状态后，显式同步当前表现。</summary>
        public void RefreshState()
        {
            if (toggle != null && isActiveAndEnabled) RestoreFeedback();
        }

        /// <summary>在鼠标左键按下时立即播放反馈，不切换开关值。</summary>
        /// <param name="eventData">指针按下事件。</param>
        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left && CanInteract) PlayPress(pressed);
        }

        /// <summary>点击确认时播放尚未由持久化事件负责的音效。</summary>
        /// <param name="eventData">指针点击事件。</param>
        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left && CanInteract && !HasPersistentAudio) PlayAudio();
        }

        /// <summary>为键盘或手柄提交保留按下反馈及音效。</summary>
        /// <param name="eventData">原生控件的提交事件。</param>
        public void OnSubmit(BaseEventData eventData)
        {
            if (!CanInteract) return;

            if (!HasPersistentAudio) PlayAudio();
            PlayPress(pressed);
        }

        /// <summary>兼容已迁移的 Toggle 音效持久化事件。</summary>
        public void PlayAudio(bool isOn) => base.PlayAudio();

        /// <summary>按原生 Toggle 的实际状态恢复表现；取消选中时不等待按下动画。</summary>
        protected override void RestoreFeedback()
        {
            bool isOn = toggle.isOn;
            PlayState(isOn ? selected : unselected, interruptPress: !isOn);
        }

        private void HandleValueChanged(bool isOn)
        {
            RefreshState();
        }
    }
}
