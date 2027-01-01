using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Core.Base
{
    /// <summary>
    /// 事件中心，全局发布-订阅系统。支持无参、一参、二参三种事件类型。
    /// 事件名由业务提供。同一事件的订阅、触发和退订需使用相同的参数类型。
    /// </summary>
    [XLua.LuaCallCSharp]
    public class EventCenter
    {
        private static readonly EventCenter instance = new EventCenter();
        public static EventCenter Instance => instance;

        private EventCenter() { }

        private readonly Dictionary<string, EventsContainer> events = new Dictionary<string, EventsContainer>();

        #region 添加事件监听

        /// <summary>
        /// 添加无参事件监听。
        /// </summary>
        /// <param name="eventName">调用方约定的事件名</param>
        /// <param name="action">回调委托</param>
        public void Register(string eventName, UnityAction action) => AddListener(eventName, action);

        /// <summary>
        /// 添加一参事件监听。
        /// </summary>
        /// <typeparam name="T">事件参数类型</typeparam>
        /// <param name="eventName">调用方约定的事件名</param>
        /// <param name="action">回调委托</param>
        public void Register<T>(string eventName, UnityAction<T> action) => AddListener(eventName, action);

        /// <summary>
        /// 添加二参事件监听。
        /// </summary>
        /// <typeparam name="T">第一个参数类型</typeparam>
        /// <typeparam name="K">第二个参数类型</typeparam>
        /// <param name="eventName">调用方约定的事件名</param>
        /// <param name="action">回调委托</param>
        public void Register<T, K>(string eventName, UnityAction<T, K> action) => AddListener(eventName, action);

        private void AddListener<TAction>(string eventName, TAction action) where TAction : Delegate
        {
            if (events.TryGetValue(eventName, out var container))
            {
                if (CheckSignature(eventName, container.CallbackType, typeof(TAction)))
                    container.Add(action);
            }
            else
            {
                events.Add(eventName, new EventsContainer(typeof(TAction), action));
            }
        }

        #endregion

        #region 移除事件监听

        /// <summary>
        /// 移除无参事件监听。
        /// </summary>
        public void Unregister(string eventName, UnityAction action) => RemoveListener(eventName, action);

        /// <summary>
        /// 移除一参事件监听。
        /// </summary>
        public void Unregister<T>(string eventName, UnityAction<T> action) => RemoveListener(eventName, action);

        /// <summary>
        /// 移除二参事件监听。
        /// </summary>
        public void Unregister<T, K>(string eventName, UnityAction<T, K> action) => RemoveListener(eventName, action);

        private void RemoveListener<TAction>(string eventName, TAction action) where TAction : Delegate
        {
            if (!events.TryGetValue(eventName, out var container) || container.CallbackType != typeof(TAction)) return;
            container.Remove(action);
            if (container.Snapshot.Length == 0) events.Remove(eventName);
        }

        #endregion

        #region 触发事件

        /// <summary>
        /// 触发无参事件。
        /// </summary>
        public void SetEventTrigger(string eventName)
        {
            foreach (UnityAction action in GetSnapshot(eventName, typeof(UnityAction)))
            {
                try { action(); }
                catch (Exception exception) { LogListenerException(eventName, action, exception); }
            }
        }

        /// <summary>
        /// 触发一参事件。
        /// </summary>
        /// <typeparam name="T">事件参数类型</typeparam>
        /// <param name="eventName">事件名称</param>
        /// <param name="info">事件参数</param>
        public void SetEventTrigger<T>(string eventName, T info)
        {
            foreach (UnityAction<T> action in GetSnapshot(eventName, typeof(UnityAction<T>)))
            {
                try { action(info); }
                catch (Exception exception) { LogListenerException(eventName, action, exception); }
            }
        }

        /// <summary>
        /// 触发二参事件。
        /// </summary>
        public void SetEventTrigger<T, K>(string eventName, T info1, K info2)
        {
            foreach (UnityAction<T, K> action in GetSnapshot(eventName, typeof(UnityAction<T, K>)))
            {
                try { action(info1, info2); }
                catch (Exception exception) { LogListenerException(eventName, action, exception); }
            }
        }

        private Delegate[] GetSnapshot(string eventName, Type callbackType)
        {
            if (events.TryGetValue(eventName, out var container) &&
                CheckSignature(eventName, container.CallbackType, callbackType))
                return container.Snapshot;

            return Array.Empty<Delegate>();
        }

        private static bool CheckSignature(string eventName, Type expected, Type actual)
        {
            if (expected == actual) return true;

            Debug.LogError($"事件 [{eventName}] 参数签名不匹配，期望 {FormatSignature(expected)}，实际 {FormatSignature(actual)}。");
            return false;
        }

        private static string FormatSignature(Type callbackType) =>
            $"({string.Join(", ", Array.ConvertAll(callbackType.GetGenericArguments(), type => type.FullName))})";

        private static void LogListenerException(string eventName, Delegate action, Exception exception) =>
            Debug.LogError($"事件 [{eventName}] 的回调 {action.Method.DeclaringType?.FullName}.{action.Method.Name} 执行失败。\n{exception}");

        #endregion

        /// <summary>
        /// 清空事件中心中所有事件监听。
        /// </summary>
        public void EventDicClear()
        {
            events.Clear();
        }
    }
}
