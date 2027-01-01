using UnityEngine;
using UnityEngine.Events;

namespace Core.Gear
{
    /// <summary>一次注册对应一个定时任务，由注册方持有并按需取消。</summary>
    public sealed class TimerEvent
    {
        /// <summary>触发间隔，单位为秒。</summary>
        public readonly double Interval;

        /// <summary>计划执行次数，-1 表示无限循环。</summary>
        public readonly int TriggerCount;

        /// <summary>已经开始执行的次数，包含抛出异常的那一次。</summary>
        public int ExecutedCount { get; private set; }

        /// <summary>任务是否仍等待调度。</summary>
        public bool IsActive => action != null;

        private double recordTime;
        private UnityAction action;
        private Object owner;

        internal TimerEvent(float interval, int triggerCount, UnityAction action, double now, Object owner)
        {
            Interval = interval;
            TriggerCount = triggerCount;
            this.action = action;
            recordTime = now;
            this.owner = owner;
        }

        /// <summary>立即解除回调和所属对象的引用。重复取消或取消已结束的任务均无副作用。</summary>
        public void Cancel()
        {
            action = null;
            owner = null;
        }

        internal void Tick(double now)
        {
            if (!IsActive) return;

            // Unity 已销毁的对象仍有托管引用。显式所属对象和直接绑定的实例方法都要检查。
            if ((!ReferenceEquals(owner, null) && owner == null) ||
                (action.Target is Object target && target == null))
            {
                Cancel();
                return;
            }

            double elapsed = now - recordTime;
            if (elapsed < Interval) return;

            // 一帧最多执行一次。跳过错过的时间点，保留不足一个间隔的余量。
            recordTime = now - elapsed % Interval;
            UnityAction callback = action;
            ExecutedCount++;
            if (ExecutedCount == TriggerCount) Cancel();

            try
            {
                callback();
            }
            catch (System.Exception exception)
            {
                Cancel();
                Debug.LogException(exception);
            }
        }
    }
}
