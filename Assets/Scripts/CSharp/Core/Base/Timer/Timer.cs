using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Core.Base
{
    /// <summary>使用 Unity 的缩放和非缩放时钟调度定时回调。</summary>
    public class Timer : MonoBehaviour
    {
        private static Timer instance;
        private readonly List<TimerEvent> scaledActions = new List<TimerEvent>();
        private readonly List<TimerEvent> unscaledActions = new List<TimerEvent>();

        /// <summary>首次使用时创建跨场景的计时器。</summary>
        public static Timer Instance
        {
            get
            {
                if (instance == null)
                    instance = new GameObject("TimerEventManager").AddComponent<Timer>();

                return instance;
            }
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);
        }

        /// <summary>按游戏时间执行一次，暂停游戏时停止计时。</summary>
        public TimerEvent AddTimerEvent(float interval, UnityAction action, Object owner = null)
        {
            return AddTimerEvent(interval, 1, action, owner);
        }

        /// <summary>按游戏时间重复执行，暂停游戏时停止计时。</summary>
        /// <param name="interval">间隔秒数，必须大于零。</param>
        /// <param name="triggerCount">执行次数，-1 表示无限循环。</param>
        /// <param name="action">到期执行的回调。</param>
        /// <param name="owner">可选的所属对象，闭包应显式传入。对象销毁后取消任务。</param>
        /// <returns>可调用 Cancel 的任务，参数无效时返回空。</returns>
        public TimerEvent AddTimerEvent(float interval, int triggerCount, UnityAction action, Object owner = null)
        {
            return Register(scaledActions, Time.timeAsDouble, interval, triggerCount, action, owner);
        }

        /// <summary>按非缩放时间执行一次，暂停游戏时仍然计时。</summary>
        public TimerEvent AddUnscaledTimerEvent(float interval, UnityAction action, Object owner = null)
        {
            return AddUnscaledTimerEvent(interval, 1, action, owner);
        }

        /// <summary>按非缩放时间重复执行，暂停游戏时仍然计时。</summary>
        /// <param name="interval">间隔秒数，必须大于零。</param>
        /// <param name="triggerCount">执行次数，-1 表示无限循环。</param>
        /// <param name="action">到期执行的回调。</param>
        /// <param name="owner">可选的所属对象，闭包应显式传入。对象销毁后取消任务。</param>
        /// <returns>可调用 Cancel 的任务，参数无效时返回空。</returns>
        public TimerEvent AddUnscaledTimerEvent(float interval, int triggerCount, UnityAction action, Object owner = null)
        {
            return Register(unscaledActions, Time.unscaledTimeAsDouble, interval, triggerCount, action, owner);
        }

        private static TimerEvent Register(List<TimerEvent> events, double now, float interval,
            int triggerCount, UnityAction action, Object owner)
        {
            if (!(interval > 0f) || float.IsInfinity(interval))
            {
                Debug.LogError("TimerEvent interval must be finite and greater than 0.");
                return null;
            }

            if (triggerCount == 0 || triggerCount < -1)
            {
                Debug.LogError("TimerEvent triggerCount must be -1 or greater than 0.");
                return null;
            }

            if (action == null)
            {
                Debug.LogError("TimerEvent action can not be null.");
                return null;
            }

            var task = new TimerEvent(interval, triggerCount, action, now, owner);
            events.Add(task);
            return task;
        }

        private void Update()
        {
            Dispatch(scaledActions, Time.timeAsDouble);
            Dispatch(unscaledActions, Time.unscaledTimeAsDouble);
        }

        // 仅由调度器删除列表项，回调中取消自己、取消其他任务或追加任务都不会改变待处理的下标。
        private static void Dispatch(List<TimerEvent> events, double now)
        {
            for (int i = events.Count - 1; i >= 0; i--)
            {
                TimerEvent task = events[i];
                task.Tick(now);
                if (!task.IsActive) events.RemoveAt(i);
            }
        }
    }
}
