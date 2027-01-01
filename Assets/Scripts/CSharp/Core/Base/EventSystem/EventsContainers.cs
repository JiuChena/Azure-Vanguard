using System;
using UnityEngine.Events;

namespace Core.Base
{
#if UNITY_EDITOR
    // 仅供 xLua 生成事件订阅和对象池回调的委托桥，业务名称由脚本自行定义。
    internal static class LuaEventDelegates
    {
        [XLua.CSharpCallLua]
        public static System.Type[] Callbacks => new[] { typeof(UnityAction), typeof(UnityAction<UnityEngine.GameObject>) };
    }
#endif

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
