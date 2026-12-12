using System;
using System.Collections.Generic;
using Core.Gear;
using UnityEngine;
using XLua;

namespace BehaviorEditor
{
    /// <summary>管理一次行为播放中由时间事件和 HitBox 共享的 Lua 实例。</summary>
    internal sealed class BehaviorLuaCallbacks : IDisposable
    {
        // 播放宿主，用于构建回调上下文及输出诊断。
        private readonly BehaviorExecutionContext playback;
        // 脚本资源到本次播放的实例表，空值表示脚本加载失败。
        private readonly Dictionary<TextAsset, LuaTable> instances = new Dictionary<TextAsset, LuaTable>();
        // 脚本和入口到函数的缓存，空值表示本次播放中该入口已禁用。
        private readonly Dictionary<(TextAsset, string), LuaFunction> callbacks =
            new Dictionary<(TextAsset, string), LuaFunction>();

        /// <summary>将 Lua 实例绑定到指定播放上下文。</summary>
        internal BehaviorLuaCallbacks(BehaviorExecutionContext playback)
        {
            this.playback = playback;
        }

        /// <summary>建立可在 Lua 中保留的触发现场快照。</summary>
        internal LuaTable CreateContext(Transform reference, string bone, Vector3 position,
            Quaternion rotation, Vector3 scale, float triggerTime, float elapsedTime)
        {
            LuaTable context = LuaScriptRuntime.Environment.NewTable();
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
        internal int SetHitTargets(LuaTable context, Collider[] colliders, int hitCount)
        {
            // 从查询缓冲区复制出连续的 1-based 对象列表。
            using LuaTable targets = LuaScriptRuntime.Environment.NewTable();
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
        internal void Invoke(TextAsset script, string entry, LuaTable context)
        {
            entry = string.IsNullOrWhiteSpace(entry) ? "execute" : entry.Trim();
            var key = (script, entry);
            callbacks.TryGetValue(key, out LuaFunction callback);
            try
            {
                if (!instances.TryGetValue(script, out LuaTable instance))
                {
                    instances.Add(script, null);
                    instance = LuaScriptRuntime.LoadInstance(script);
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
            LuaScriptRuntime.Environment.Tick();
        }
    }
}
