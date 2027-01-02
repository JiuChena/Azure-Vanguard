using Core.Base;
using System;
using UnityEngine;
using XLua;

namespace Integrations.Lua
{
    /// <summary>将 GameObject 的 Unity 生命周期转发给挂载的 Lua 脚本。</summary>
    [AddComponentMenu("Framework/Lua Behaviour")]
    public sealed class LuaBehaviour : MonoBehaviour
    {
        private enum Hook { Awake, OnEnable, Start, FixedUpdate, Update, LateUpdate, OnDisable, OnDestroy }

        // Unity 消息对应的 Lua 入口名，只在初始化时查找。
        private static readonly string[] HookNames = Enum.GetNames(typeof(Hook));

        // 由 Inspector 配置的脚本资源。
        [SerializeField, Tooltip("返回生命周期函数表的 Lua 脚本（.lua.txt）。每个组件拥有独立实例。")]
        private TextAsset script;

        // 当前组件的 Lua 实例和已解析的入口。
        private LuaTable instance;
        private LuaFunction[] callbacks;

        #region Unity 生命周期

        /// <summary>加载挂载脚本并一次性缓存存在的生命周期函数。</summary>
        private void Awake()
        {
            if (script == null) return;

            try
            {
                instance = LuaService.Instance.LoadInstance(script);
                instance.Set("gameObject", gameObject);
                instance.Set("transform", transform);
                callbacks = new LuaFunction[HookNames.Length];
                for (int index = 0; index < HookNames.Length; index++)
                    callbacks[index] = instance.Get<LuaFunction>(HookNames[index]);
            }
            catch (Exception exception)
            {
                ReleaseScript();
                Debug.LogError($"LuaBehaviour '{script.name}' 初始化失败：{exception}", this);
                return;
            }

            Dispatch(Hook.Awake);
        }

        /// <summary>转发启用消息。</summary>
        private void OnEnable() => Dispatch(Hook.OnEnable);

        /// <summary>转发首次启用后的 Start 消息。</summary>
        private void Start() => Dispatch(Hook.Start);

        /// <summary>转发固定步进时间。</summary>
        private void FixedUpdate() => Dispatch(Hook.FixedUpdate);

        /// <summary>转发当前帧的更新时间。</summary>
        private void Update() => Dispatch(Hook.Update);

        /// <summary>转发当前帧的末尾更新时间。</summary>
        private void LateUpdate() => Dispatch(Hook.LateUpdate);

        /// <summary>转发禁用消息，保留该组件的 Lua 状态以供下次启用。</summary>
        private void OnDisable() => Dispatch(Hook.OnDisable);

        /// <summary>转发销毁消息，然后释放 Lua 实例。</summary>
        private void OnDestroy()
        {
            Dispatch(Hook.OnDestroy);
            ReleaseScript();
        }

        #endregion

        /// <summary>调用缓存的 Lua 函数，并停用执行失败的入口。</summary>
        /// <param name="hook">待转发的生命周期消息。</param>
        private void Dispatch(Hook hook)
        {
            int index = (int)hook;
            LuaFunction callback = callbacks?[index];
            if (callback == null) return;

            try
            {
                if (hook == Hook.FixedUpdate) callback.Action(instance, Time.fixedDeltaTime);
                else if (hook == Hook.Update || hook == Hook.LateUpdate) callback.Action(instance, Time.deltaTime);
                else callback.Action(instance);
            }
            catch (Exception exception)
            {
                if (callbacks?[index] == callback)
                {
                    callbacks[index] = null;
                    callback.Dispose();
                }
                Debug.LogError($"LuaBehaviour '{script.name}.{HookNames[index]}' 执行失败：{exception}", this);
            }
        }

        /// <summary>释放当前组件持有的 Lua 引用。</summary>
        private void ReleaseScript()
        {
            if (callbacks != null)
                foreach (LuaFunction callback in callbacks) callback?.Dispose();
            callbacks = null;
            instance?.Dispose();
            instance = null;
        }
    }
}
