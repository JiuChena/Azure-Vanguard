using Core.Gear;
using Framework.Gameplay.Battle;
using UnityEngine;

/// <summary>
/// Plays combat banners and automatically returns to the lobby after the result banner.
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
    public void ShowStart()
    {
        if (currentMode != DisplayMode.None) return;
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
    /// Plays the result banner before returning to the stage list.
    /// </summary>
    /// <param name="outcome">战斗胜负结果。</param>
    public void ShowOutcome(BattleOutcome outcome)
    {
        if (outcome == BattleOutcome.Ongoing || currentMode == DisplayMode.Victory || currentMode == DisplayMode.Defeat) return;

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

    /// <summary>Closes the start banner or returns to the stage list after a result.</summary>
    private void FinishBanner()
    {
        closing = true;
        if (currentMode == DisplayMode.Start)
        {
            PanelManager.Instance.ClosePanel(this);
            return;
        }

        PanelManager.Instance.CloseAllPanels();
        LoadSceneManager.Instance.LoadSceneAsync(SceneNames.Home, () =>
        {
            PanelManager.Instance.OpenPanel<HomePanel>(UIPath.HOMEPANEL, UILayer.Bot, 1, home =>
            {
                PanelManager.Instance.OpenPanel<CombatSelectPanel>(UIPath.COMBATSELECTPANEL, UILayer.Mid, 1,
                    panel => panel.EnterMainStagePage(), rebackPanel: home);
            });
        });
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
