using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Core.Gear
{
    /// <summary>持有一组 Addressables 引用，并在所属生命周期结束时一起归还。</summary>
    public sealed class ResourceScope : IDisposable
    {
        // 持有全局 Canvas 等跨场景资源，业务不关闭此组。
        public static ResourceScope Persistent { get; } = new ResourceScope("Persistent");

        // 每个元素对应一次独立申请。相等的原生句柄仍各自占用一份引用。
        private List<AsyncOperationHandle> handles = new List<AsyncOperationHandle>(4);

        // 用于错误日志定位组的使用者。
        public string Name { get; }

        // 组关闭后，后续加载结果由原申请归还。
        public bool IsDisposed => handles == null;

        /// <summary>创建资源所有者独立持有的组。</summary>
        /// <param name="name">日志中的组名，空值时使用默认名称。</param>
        public ResourceScope(string name = null)
        {
            Name = string.IsNullOrWhiteSpace(name) ? "UnnamedScope" : name;
        }

        #region 资源登记

        /// <summary>组已关闭时终止本次申请。</summary>
        internal void ThrowIfDisposed()
        {
            if (IsDisposed) throw new OperationCanceledException($"资源作用域已关闭：{Name}");
        }

        /// <summary>接管本次成功申请的引用，由关组统一归还。</summary>
        /// <param name="handle">本次申请取得的原生句柄。</param>
        internal void Register(AsyncOperationHandle handle)
        {
            ThrowIfDisposed();
            handles.Add(handle);
        }

        /// <summary>通过统一入口申请资产，由本组持有引用。</summary>
        /// <param name="key">要加载的 Addressables 地址。</param>
        /// <returns>加载到的资源。组已关闭或加载失败时返回空。</returns>
        public async Task<T> TryLoadAssetAsync<T>(string key) where T : UnityEngine.Object
        {
            if (IsDisposed) return null;
            try
            {
                var handle = await AddressableManager.Instance.AcquireAssetAsync<T>(key, this);
                return IsDisposed ? null : handle.Result;
            }
            catch (OperationCanceledException) when (IsDisposed)
            {
                return null;
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[{Name}] 资源加载失败：{key}（{typeof(T).Name}）：{exception.Message}");
                return null;
            }
        }

        #endregion

        /// <summary>先关组，再按登记顺序倒序归还本组持有的全部引用。</summary>
        public void Dispose()
        {
            if (IsDisposed) return;
            List<AsyncOperationHandle> pendingRelease = handles;
            handles = null;

            for (int i = pendingRelease.Count - 1; i >= 0; i--)
                Addressables.Release(pendingRelease[i]);
        }
    }
}
