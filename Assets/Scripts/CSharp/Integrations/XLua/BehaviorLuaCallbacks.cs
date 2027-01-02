using System;
using System.Collections.Generic;
using BehaviorEditor;
using UnityEngine;
using XLua;

namespace Integrations.Lua
{
    /// <summary>管理一次行为播放中由时间事件和 HitBox 共享的 Lua 实例。</summary>
    internal sealed class BehaviorLuaCallbacks : IBehaviorScriptCallbacks
    {
        // 播放宿主，用于构建回调上下文及输出诊断。
        private readonly BehaviorExecutionContext playback;
        // 脚本资源到本次播放的实例表，空值表示脚本加载失败。
        private readonly Dictionary<TextAsset, LuaTable> instances = new Dictionary<TextAsset, LuaTable>();
        // 脚本和入口到函数的缓存，空值表示本次播放中该入口已禁用。
        private readonly Dictionary<(TextAsset, string), LuaFunction> callbacks =
            new Dictionary<(TextAsset, string), LuaFunction>();

        /// <summary>编辑器预览和运行时共用同一适配器，注册时不创建虚拟机。</summary>
#if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
#endif
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register() => BehaviorExecutionContext.CreateCallbacks = context => new BehaviorLuaCallbacks(context);

        /// <inheritdoc/>
        public void OnEvent(BehaviorEvent data, Transform reference, Vector3 position, Quaternion rotation, float elapsedTime)
        {
            using var context = CreateContext(reference, data.referenceBone, position, rotation,
                data.scaleOffset, data.time, elapsedTime);
            Invoke(data.luaScript, data.luaEntry, context);
        }

        /// <inheritdoc/>
        public int OnHit(HitboxDef data, Transform reference, Vector3 center, Quaternion rotation, Vector3 size,
            float elapsedTime, Collider[] colliders, int hitCount)
        {
            using var context = CreateContext(reference, data.referenceBone, center, rotation,
                data.scaleOffset, data.startTime, elapsedTime);
            context.Set("hitboxName", data.name);
            context.Set("size", size);
            int count = SetHitTargets(context, colliders, hitCount);
            Invoke(data.luaScript, data.luaEntry, context);
            return count;
        }

        /// <summary>将 Lua 实例绑定到指定播放上下文。</summary>
        private BehaviorLuaCallbacks(BehaviorExecutionContext playback)
        {
            this.playback = playback;
        }

        /// <summary>建立可在 Lua 中保留的触发现场快照。</summary>
        private LuaTable CreateContext(Transform reference, string bone, Vector3 position,
            Quaternion rotation, Vector3 scale, float triggerTime, float elapsedTime)
        {
            LuaTable context = LuaService.Instance.NewTable();
            context.Set("owner", playback.OwnerGameObject);
            context.Set("ownerTransform", playback.OwnerTransform);
            context.Set("ownerContext", playback.OwnerContext);
            context.Set("referenceTransform", reference);
            context.Set("referenceBone", bone);
            context.Set("position", position);
            context.Set("rotation", rotation);
            context.Set("scale", scale);
            context.Set("triggerTime", triggerTime);
            context.Set("elapsedTime", elapsedTime);
            return context;
        }

        /// <summary>将原始物理命中复制到独立的 Lua 列表，施法者通过 owner 单独访问。</summary>
        private int SetHitTargets(LuaTable context, Collider[] colliders, int hitCount)
        {
            // 从查询缓冲区复制出连续的 1-based 对象列表。
            using LuaTable targets = LuaService.Instance.NewTable();
            int targetCount = 0;
            for (int index = 0; index < hitCount; index++)
            {
                Collider collider = colliders[index];
                if (collider != null) targets.Set(++targetCount, collider.gameObject);
            }

            context.Set("targets", targets);
            return targetCount;
        }

        /// <summary>按需加载脚本并调用指定入口，错误入口在本轮播放中只记录一次。</summary>
        private void Invoke(TextAsset script, string entry, LuaTable context)
        {
            entry = string.IsNullOrWhiteSpace(entry) ? "execute" : entry.Trim();
            var key = (script, entry);
            callbacks.TryGetValue(key, out LuaFunction callback);
            try
            {
                if (!instances.TryGetValue(script, out LuaTable instance))
                {
                    instances.Add(script, null);
                    instance = LuaService.Instance.LoadInstance(script);
                    instances[script] = instance;
                }

                if (instance == null) return;
                if (callback == null)
                {
                    if (callbacks.ContainsKey(key)) return;
                    callback = instance.Get<LuaFunction>(entry);
                    if (callback == null) throw new InvalidOperationException($"返回表缺少函数 '{entry}'。");
                    callbacks.Add(key, callback);
                }

                callback.Action(instance, context);
            }
            catch (Exception exception)
            {
                callback?.Dispose();
                callbacks[key] = null;
                Debug.LogError($"Behavior Lua '{script.name}.{entry}' 执行失败：{exception}", playback.OwnerGameObject);
            }
        }

        /// <summary>清理本次播放的函数和脚本引用。</summary>
        public void Dispose()
        {
            foreach (LuaFunction callback in callbacks.Values) callback?.Dispose();
            foreach (LuaTable instance in instances.Values) instance?.Dispose();
            callbacks.Clear();
            instances.Clear();
        }
    }
}
