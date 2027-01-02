using System;

namespace Core.Base
{

    /// <summary>
    /// 保存事件签名和委托。监听变更时替换快照，派发期间可继续使用原快照。
    /// </summary>
    internal sealed class EventsContainer
    {
        private Delegate callbacks;

        public Type CallbackType { get; }
        public Delegate[] Snapshot { get; private set; }

        public EventsContainer(Type callbackType, Delegate callback)
        {
            CallbackType = callbackType;
            SetCallbacks(callback);
        }

        public void Add(Delegate callback) => SetCallbacks(Delegate.Combine(callbacks, callback));

        public void Remove(Delegate callback) => SetCallbacks(Delegate.Remove(callbacks, callback));

        private void SetCallbacks(Delegate value)
        {
            callbacks = value;
            Snapshot = value?.GetInvocationList() ?? Array.Empty<Delegate>();
        }
    }
}
