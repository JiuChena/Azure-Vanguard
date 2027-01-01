using System;
using Core.Base;
using Business.Gameplay.Battle;
using UnityEngine;

namespace Business.UI
{
    /// <summary>
    /// 播放开场和结算横幅，播放结束后只通知本次请求的发起方。
    /// </summary>
    public class CombatStatePanel : PanelBase
    {
        private enum DisplayMode
        {
            None,
            Start,
            Victory,
            Defeat
        }

        [Header("View 分区")]
        [SerializeField] private CombatStatePanelView view;

        [Header("时序配置")]
        [Tooltip("进入战斗后播 Start 动画前的短暂缓冲（秒）。")]
        [SerializeField, Min(0f)] private float startBufferDelay = 0.08f;
        private static readonly int StartTriggerId = Animator.StringToHash("StartTrigger");
        private static readonly int VictoryTriggerId = Animator.StringToHash("VictoryTrigger");
        private static readonly int DefeatTriggerId = Animator.StringToHash("DefeatTrigger");
        private static readonly int IdleTriggerId = Animator.StringToHash("IdleTrigger");

        private static readonly int StartStateHash = Animator.StringToHash("CombatState_Start");
        private static readonly int VictoryStateHash = Animator.StringToHash("CombatState_Victory");
        private static readonly int DefeatStateHash = Animator.StringToHash("CombatState_Defeat");

        private DisplayMode currentMode = DisplayMode.None;
        private bool pendingStart;
        private float startWaitElapsed;
        private bool animationEntered;
        private bool closing;
        private Action onFinished;

        protected override void EventInit()
        {
            hideDelay = 0f;

            if (view == null) view = GetComponent<CombatStatePanelView>();
            if (view != null)
            {
                view.SetInputBlocked(false);
                view.SetActiveState(false, false, false);
            }
        }

        protected override void ComponentInit()
        {
        }

        /// <summary>
        /// Plays the start banner once the battle is revealed.
        /// </summary>
        public void ShowStart(Action completed)
        {
            if (currentMode != DisplayMode.None) return;
            onFinished = completed;
            currentMode = DisplayMode.Start;
            pendingStart = true;
            startWaitElapsed = 0f;
            if (view != null)
            {
                view.SetInputBlocked(false);
                view.SetActiveState(true, false, false);
            }
        }

        /// <summary>
        /// 播放结算横幅，胜负已决时覆盖尚未播完的开场。
        /// </summary>
        /// <param name="outcome">战斗胜负结果。</param>
        /// <param name="completed">播放完成回调。</param>
        public void ShowOutcome(BattleOutcome outcome, Action completed)
        {
            if (outcome == BattleOutcome.Ongoing || currentMode == DisplayMode.Victory || currentMode == DisplayMode.Defeat) return;

            onFinished = completed;
            pendingStart = false;
            animationEntered = false;
            closing = false;

            bool victory = outcome == BattleOutcome.Victory;
            currentMode = victory ? DisplayMode.Victory : DisplayMode.Defeat;
            if (view != null)
            {
                view.SetActiveState(false, victory, !victory);
                view.SetInputBlocked(true);
            }
            TriggerState(victory ? VictoryTriggerId : DefeatTriggerId);
        }

        protected override void OnUpdate()
        {
            if (closing || currentMode == DisplayMode.None) return;
            if (pendingStart)
            {
                startWaitElapsed += Time.unscaledDeltaTime;
                if (startWaitElapsed < startBufferDelay) return;

                pendingStart = false;
                TriggerState(StartTriggerId);
                return;
            }

            if (!TryGetComponent(out Animator bannerAnimator) || bannerAnimator.runtimeAnimatorController == null)
            {
                FinishBanner();
                return;
            }

            if (bannerAnimator.IsInTransition(0)) return;

            int stateHash = currentMode switch
            {
                DisplayMode.Victory => VictoryStateHash,
                DisplayMode.Defeat => DefeatStateHash,
                _ => StartStateHash
            };
            AnimatorStateInfo info = bannerAnimator.GetCurrentAnimatorStateInfo(0);
            if (info.shortNameHash == stateHash)
            {
                animationEntered = true;
                if (info.normalizedTime >= 1f) FinishBanner();
            }
            else if (animationEntered) FinishBanner();
        }

        public override void Reback() { }

        /// <summary>只通知一次播放完成，由战斗服务决定关闭或返回选关。</summary>
        private void FinishBanner()
        {
            closing = true;
            Action completed = onFinished;
            onFinished = null;
            completed?.Invoke();
        }

        private void TriggerState(int triggerId)
        {
            if (!TryGetComponent(out Animator bannerAnimator) || bannerAnimator.runtimeAnimatorController == null) return;
            animator.ResetTrigger(StartTriggerId);
            animator.ResetTrigger(VictoryTriggerId);
            animator.ResetTrigger(DefeatTriggerId);
            animator.ResetTrigger(IdleTriggerId);
            animator.SetTrigger(triggerId);
        }

    }
}
