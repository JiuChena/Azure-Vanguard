using System.Collections;
using Core.Base;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Events;
using UnityEngine.Playables;
using UnityEngine.UI;

namespace Business.UI
{
    /// <summary>播放 UI 控件共享的动画与点击音效。</summary>
    public abstract class InteractionFeedback : MonoBehaviour
    {
        // 有效点击时播放的音效。
        [Tooltip("有效点击时播放的音效，留空不播放。")]
        public AudioClip audioClip;

        // 动画输出与当前片段，共享同一个播放图。
        private PlayableGraph graph;
        private AnimationPlayableOutput output;
        private AnimationClipPlayable playable;

        // 用于合并重复的常态刷新。
        private AnimationClip currentClip;
        // 非空时按下动画优先，播完再恢复常态。
        private Coroutine pressRoutine;
        // 旧预制体已绑定音效时，不重复播放。
        protected bool HasPersistentAudio { get; private set; }
        private Animator feedbackAnimator;

        protected void InitializeFeedback(Selectable control, UnityEventBase interactionEvent)
        {
            control.transition = Selectable.Transition.None;
            if (!TryGetComponent(out feedbackAnimator)) feedbackAnimator = gameObject.AddComponent<Animator>();

            for (int index = 0; index < interactionEvent.GetPersistentEventCount(); index++)
            {
                if (interactionEvent.GetPersistentListenerState(index) != UnityEventCallState.Off
                    && interactionEvent.GetPersistentTarget(index) is InteractionFeedback
                    && interactionEvent.GetPersistentMethodName(index) == nameof(PlayAudio))
                {
                    HasPersistentAudio = true;
                    break;
                }
            }
        }

        public virtual void PlayAudio()
        {
            if (audioClip != null) AudioManager.Instance.AudioPlay(audioClip, Core.Base.AudioType.Sound, null);
        }

        /// <summary>播放常态动画，必要时打断尚未结束的按下动画。</summary>
        /// <param name="clip">常态片段；未配置则保持当前播放。</param>
        /// <param name="interruptPress">是否允许常态打断按下动画。</param>
        protected void PlayState(AnimationClip clip, bool interruptPress = false)
        {
            if (clip == null) return;
            if (pressRoutine != null)
            {
                if (!interruptPress) return;
                StopCoroutine(pressRoutine);
                pressRoutine = null;
                currentClip = null;
            }
            if (clip != currentClip) PlayClip(clip);
        }

        protected void PlayPress(AnimationClip clip)
        {
            if (clip == null) return;

            // 连点时重播按下动画，旧的等待不再回写状态。
            if (pressRoutine != null) StopCoroutine(pressRoutine);
            PlayClip(clip);
            pressRoutine = StartCoroutine(FinishPress(clip.length));
        }

        protected abstract void RestoreFeedback();

        private IEnumerator FinishPress(float duration)
        {
            yield return new WaitForSecondsRealtime(duration);
            pressRoutine = null;
            playable.Pause();
            currentClip = null;
            RestoreFeedback();
        }

        private void PlayClip(AnimationClip clip)
        {
            if (clip == null) return;

            // 只有配置了动画的控件才创建播放图。
            if (!graph.IsValid())
            {
                graph = PlayableGraph.Create(GetType().Name);
                graph.SetTimeUpdateMode(DirectorUpdateMode.UnscaledGameTime);
                output = AnimationPlayableOutput.Create(graph, "Feedback", feedbackAnimator);
            }

            // 替换当前片段，不需要为每个控件制作 Animator Controller。
            if (playable.IsValid()) graph.DestroyPlayable(playable);
            playable = AnimationClipPlayable.Create(graph, clip);
            output.SetSourcePlayable(playable);
            currentClip = clip;
            graph.Play();
        }

        protected virtual void OnDisable()
        {
            // 回池或隐藏时停止旧反馈，重新启用后从当前状态开始。
            if (pressRoutine != null) StopCoroutine(pressRoutine);
            pressRoutine = null;
            currentClip = null;
            if (graph.IsValid()) graph.Destroy();
        }
    }
}
