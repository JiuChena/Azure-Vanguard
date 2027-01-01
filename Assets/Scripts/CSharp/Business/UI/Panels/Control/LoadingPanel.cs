using System;
using System.Threading.Tasks;
using Core.Base;
using UnityEngine;

namespace Business.UI
{
    /// <summary>Plays a loading transition around a submitted asynchronous operation.</summary>
    [RequireComponent(typeof(Animator))]
    public sealed class LoadingPanel : PanelBase
    {
        public sealed class Request
        {
            public Request(Func<Task<bool>> load, Func<Task> recover = null, Action onRevealed = null)
            {
                Load = load ?? throw new ArgumentNullException(nameof(load));
                Recover = recover;
                OnRevealed = onRevealed;
            }

            public Func<Task<bool>> Load { get; }
            public Func<Task> Recover { get; }
            public Action OnRevealed { get; }
        }

        // Animator states on the prefab's base layer.
        private static readonly int EnterState = Animator.StringToHash("Base Layer.Loading_Enter");
        private static readonly int LoopState = Animator.StringToHash("Base Layer.Loading_Loop");
        private static readonly int ExitState = Animator.StringToHash("Base Layer.Loading_Exit");
        private Request request;
        private bool running;
        private bool exiting;
        private bool succeeded;

        /// <summary>打开系统层加载面板，并将任务直接交给新实例。</summary>
        /// <param name="next">尚未执行的加载请求。</param>
        /// <returns>是否接收请求，不代表任务执行结果。</returns>
        public static async Task<bool> TrySubmitAsync(Request next)
        {
            if (next == null) throw new ArgumentNullException(nameof(next));

            LoadingPanel panel = await PanelManager.Instance.OpenPanelAsync<LoadingPanel>(
                UIPath.LOADINGPANEL, UILayer.System, 1);
            return panel != null && panel.TryAcceptRequest(next);
        }

        /// <summary>加载请求直接传入，不订阅事件。</summary>
        protected override void EventInit() { }

        /// <summary>The prefab owns all presentation bindings.</summary>
        protected override void ComponentInit() { }

        /// <summary>加载过渡期间拦截 ESC，不执行回退。</summary>
        public override void Reback() { }

        /// <summary>接收一次请求并播放开场，暂不执行任务。</summary>
        /// <param name="next">尚未执行的加载请求。</param>
        /// <returns>空请求、已有任务或正在收场时返回 false。</returns>
        private bool TryAcceptRequest(Request next)
        {
            if (next == null || request != null || exiting) return false;
            request = next;
            animator.Play(EnterState, 0, 0f);
            return true;
        }

        /// <summary>Plays the exit state before the panel manager destroys this instance.</summary>
        public override void HidePanel()
        {
            if (exiting) return;
            exiting = true;
            animator.Play(ExitState, 0, 0f);
        }

        protected override void OnUpdate()
        {
            if (request == null) return;

            AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
            if (exiting)
            {
                if (state.fullPathHash != ExitState || state.normalizedTime < 1f) return;
                Action onRevealed = succeeded ? request.OnRevealed : null;
                request = null;
                hideDelay = 0f;
                PanelManager.Instance.ClosePanel(this);
                onRevealed?.Invoke();
                return;
            }

            if (running || state.fullPathHash != EnterState || state.normalizedTime < 1f) return;
            running = true;
            animator.Play(LoopState, 0, 0f);
            RunAsync(request);
        }

        private async void RunAsync(Request current)
        {
            try
            {
                succeeded = await current.Load();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }

            if (this == null || exiting) return;
            if (!succeeded && current.Recover != null)
            {
                try
                {
                    await current.Recover();
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                }
            }

            if (this != null) HidePanel();
        }

    }
}
