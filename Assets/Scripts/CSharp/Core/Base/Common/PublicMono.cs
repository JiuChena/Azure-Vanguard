using System;
using UnityEngine;
using UnityEngine.Events;

namespace Core.Gear
{
    /// <summary>
    /// 公共 MonoBehaviour，将外部委托统一聚合到 Update 中执行，避免每个模块各自创建 MonoBehaviour。
    /// </summary>
    public class PublicMono : MonoBehaviour
    {
        private static PublicMono instance;

        public static PublicMono Instance
        {
            get
            {
                if (instance == null)
                {
                    GameObject obj = new GameObject("PublicMono");
                    instance = obj.AddComponent<PublicMono>();
                    DontDestroyOnLoad(obj);
                }
                return instance;
            }
        }

        private UnityAction actions;
        // 仅监听列表变化时重建快照，回调内增删监听从下一帧生效。
        private Delegate[] snapshot = Array.Empty<Delegate>();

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

        private void Update()
        {
            foreach (UnityAction action in snapshot)
            {
                try { action(); }
                catch (Exception exception)
                {
                    Debug.LogException(exception, action.Target as UnityEngine.Object);
                }
            }
        }

        /// <summary>
        /// 向 Mono Update 注册一个每帧回调。
        /// </summary>
        /// <param name="action">要注册的回调委托</param>
        public void AddListener(UnityAction action)
        {
            actions += action;
            snapshot = actions?.GetInvocationList() ?? Array.Empty<Delegate>();
        }

        /// <summary>
        /// 从 Mono Update 中移除一个回调。
        /// </summary>
        /// <param name="action">要移除的回调委托</param>
        public void RemoveListener(UnityAction action)
        {
            actions -= action;
            snapshot = actions?.GetInvocationList() ?? Array.Empty<Delegate>();
        }

        /// <summary>
        /// 清空所有已注册的 Update 回调。
        /// </summary>
        public void ClearListeners()
        {
            actions = null;
            snapshot = Array.Empty<Delegate>();
        }
    }
}
