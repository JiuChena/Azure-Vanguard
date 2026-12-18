using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceLocations;
using Object = UnityEngine.Object;

namespace Core.Gear
{
    /// <summary>统一申请 Addressables 句柄，并转发 Unity 操作的归零释放通知。</summary>
    public sealed class AddressableManager
    {
        // 全局资源申请入口。
        public static AddressableManager Instance { get; } = new AddressableManager();

        // 事件名 → 涉及的原生操作及本轮是否有成功加载的操作释放，仅用于归零通知。
        private readonly Dictionary<string, (List<AsyncOperationHandle> Operations, bool ReleasedAsset)> releaseEvents = new();

        /// <summary>由项目持有唯一的资源加载入口。</summary>
        private AddressableManager() { }

        #region 资源申请

        /// <summary>按唯一地址加载资源，并把本次申请的 Unity 引用交给资源组。</summary>
        /// <param name="key">非空的 Addressables 地址。</param>
        /// <param name="scope">负责归还的资源组，不能为空或已关闭。</param>
        /// <returns>加载成功的原生句柄，调用方通过 Result 使用资源，由组负责释放。</returns>
        public Task<AsyncOperationHandle<T>> AcquireAssetAsync<T>(string key, ResourceScope scope) where T : Object
        {
            if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException("Addressable key 不能为空。", nameof(key));
            return LoadAsync<T>(key, key, scope);
        }

        /// <summary>用地址加全部指定标签定位唯一资源，再把本次 Unity 引用交给资源组。</summary>
        /// <param name="key">非空的 Addressables 地址。</param>
        /// <param name="requiredLabels">要求同时匹配的标签，空列表或空值时仅按地址加载。</param>
        /// <param name="scope">负责归还的资源组，不能为空或已关闭。</param>
        /// <returns>加载成功的原生句柄。命中零个或多个位置时抛出异常。</returns>
        public async Task<AsyncOperationHandle<T>> AcquireAssetWithLabelsAsync<T>(string key,
            IList<string> requiredLabels, ResourceScope scope) where T : Object
        {
            if (requiredLabels == null || requiredLabels.Count == 0) return await AcquireAssetAsync<T>(key, scope);
            if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException("Addressable key 不能为空。", nameof(key));
            if (scope == null) throw new ArgumentNullException(nameof(scope));
            scope.ThrowIfDisposed();

            // 先查目录位置。相同地址的不同预制体由标签区分。
            var keys = new List<object>(requiredLabels.Count + 1) { key };
            foreach (string label in requiredLabels)
            {
                if (string.IsNullOrWhiteSpace(label)) throw new ArgumentException("资源标签不能为空。", nameof(requiredLabels));
                keys.Add(label);
            }

            IResourceLocation location;
            var lookup = Addressables.LoadResourceLocationsAsync((IEnumerable)keys, Addressables.MergeMode.Intersection, typeof(T));
            try
            {
                var matches = await lookup.Task;
                scope.ThrowIfDisposed();
                if (lookup.Status != AsyncOperationStatus.Succeeded || matches == null || matches.Count != 1)
                    throw new InvalidOperationException(
                        $"资源定位需要唯一结果：{key}（{typeof(T).Name}），标签 [{string.Join(", ", requiredLabels)}]，命中 {matches?.Count ?? 0} 项。",
                        lookup.OperationException);
                location = matches[0];
            }
            finally
            {
                Addressables.Release(lookup);
            }

            return await LoadAsync<T>(key, location, scope);
        }

        /// <summary>直接向 Unity 取得一份引用，加载完成后交给发起请求的组。</summary>
        /// <param name="key">业务提供的资源地址。</param>
        /// <param name="source">资源地址或已解析的唯一位置。</param>
        /// <param name="scope">本次申请原先所属的资源组。</param>
        /// <returns>加载完成并已登记到原组的句柄。</returns>
        private async Task<AsyncOperationHandle<T>> LoadAsync<T>(string key, object source, ResourceScope scope) where T : Object
        {
            if (scope == null) throw new ArgumentNullException(nameof(scope));
            scope.ThrowIfDisposed();

            // 每次调用都从 Unity 获得自己的引用，原生操作的复用由 Unity 负责。
            var location = source as IResourceLocation;
            var handle = location == null
                ? Addressables.LoadAssetAsync<T>(source)
                : Addressables.LoadAssetAsync<T>(location);
            bool registered = false;
            try
            {
                // 在等待前登记释放事件，让仍在途的同名操作也参与归零判断。
                string identity = string.IsNullOrEmpty(location?.InternalId) ? key : location.InternalId;
                string name = string.IsNullOrEmpty(location?.PrimaryKey) ? identity : location.PrimaryKey;
                ObserveRelease(handle, EventNames.ResourceReleased(BuildResourceKey<T>(identity)));
                ObserveRelease(handle, EventNames.ResourceReleased(name));

                await handle.Task;
                scope.ThrowIfDisposed();
                if (handle.Status != AsyncOperationStatus.Succeeded || handle.Result == null)
                    throw new InvalidOperationException($"Addressable 资源加载失败：{key}（{typeof(T).Name}）。", handle.OperationException);

                scope.Register(handle);
                registered = true;
                return handle;
            }
            finally
            {
                // 失败或原组已关闭时，本次请求仍持有引用，由它负责归还。
                if (!registered) Addressables.Release(handle);
            }
        }

        #endregion

        #region 释放通知

        /// <summary>为某个释放事件登记涉及的原生操作，相等的句柄只登记一次。</summary>
        /// <param name="handle">用于观察 Unity 归零的有效操作句柄。</param>
        /// <param name="eventName">精确资源键或资源地址对应的事件名。</param>
        private void ObserveRelease(AsyncOperationHandle handle, string eventName)
        {
            if (!releaseEvents.TryGetValue(eventName, out var entry))
            {
                entry = (new List<AsyncOperationHandle>(1), false);
                releaseEvents.Add(eventName, entry);
            }

            // 使用原生操作的相等判定，位置名不同的句柄也可能指向同一个操作。
            foreach (AsyncOperationHandle operation in entry.Operations)
                if (operation.Equals(handle)) return;
            entry.Operations.Add(handle);
            handle.Destroyed += destroyed => PublishReleaseAsync(destroyed, eventName);
        }

        /// <summary>等 Unity 完成销毁，再在该事件名下最后一个操作退出时广播。</summary>
        /// <param name="handle">当前引用归零的操作句柄。</param>
        /// <param name="eventName">这次操作对应的释放事件名。</param>
        private async void PublishReleaseAsync(AsyncOperationHandle handle, string eventName)
        {
            bool loaded = handle.Status == AsyncOperationStatus.Succeeded && handle.Result is Object asset && asset != null;
            // Destroyed 发生在 Unity 从内部缓存移除当前操作之前。
            await Task.Yield();

            var entry = releaseEvents[eventName];
            entry.Operations.RemoveAll(operation => operation.Equals(handle));
            if (entry.Operations.Count != 0)
            {
                releaseEvents[eventName] = (entry.Operations, entry.ReleasedAsset || loaded);
                return;
            }

            releaseEvents.Remove(eventName);
            if (entry.ReleasedAsset || loaded) EventCenter.Instance.SetEventTriggerSafely(eventName);
        }

        /// <summary>构建供资源依赖使用的精确事件键。</summary>
        /// <param name="key">直接加载的地址或标签定位得到的内部路径。</param>
        /// <returns>包含 Unity 资源类型的键。</returns>
        internal static string BuildResourceKey<T>(string key) where T : Object => typeof(T).FullName + "::" + key;

        #endregion
    }
}
