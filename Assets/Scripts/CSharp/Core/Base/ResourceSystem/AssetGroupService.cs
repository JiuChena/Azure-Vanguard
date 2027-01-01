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
    /// <summary>统一将 Addressables 资源申请绑定到所属资源组。</summary>
    public static class AssetGroupService
    {
        #region 资源申请

        /// <summary>按唯一地址加载资源，并把本次申请的 Unity 引用交给资源组。</summary>
        /// <param name="key">非空的 Addressables 地址。</param>
        /// <param name="scope">负责归还的资源组，不能为空或已关闭。</param>
        /// <returns>加载成功的原生句柄，调用方通过 Result 使用资源，由组负责释放。</returns>
        public static Task<AsyncOperationHandle<T>> AcquireAssetAsync<T>(string key, ResourceScope scope) where T : Object
        {
            if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException("Addressable key 不能为空。", nameof(key));
            return LoadAsync<T>(key, key, scope);
        }

        /// <summary>用地址加全部指定标签定位唯一资源，再把本次 Unity 引用交给资源组。</summary>
        /// <param name="key">非空的 Addressables 地址。</param>
        /// <param name="requiredLabels">要求同时匹配的标签，空列表或空值时仅按地址加载。</param>
        /// <param name="scope">负责归还的资源组，不能为空或已关闭。</param>
        /// <returns>加载成功的原生句柄。命中零个或多个位置时抛出异常。</returns>
        public static async Task<AsyncOperationHandle<T>> AcquireAssetWithLabelsAsync<T>(string key,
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
        private static async Task<AsyncOperationHandle<T>> LoadAsync<T>(string key, object source, ResourceScope scope) where T : Object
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
    }
}
