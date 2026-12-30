using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Core.Gear
{
    /// <summary>可选的实例生命周期，由所属池在出池后和回池前调用。</summary>
    public interface IPoolable
    {
        void OnRent();
        void OnReturn();
    }

    /// <summary>允许启动步骤通过预制体组件预热其类型的首用池。</summary>
    public interface IPoolPrewarm
    {
        void Prewarm(int count);
    }

    /// <summary>提供默认生命周期和一次性的预热池交接，运行时由使用方持有池。</summary>
    public abstract class Poolable<T> : MonoBehaviour, IPoolable, IPoolPrewarm where T : Poolable<T>
    {
        private static Pool<T> prewarmed;

        /// <summary>领取与指定模板匹配的预热池，或创建一个归当前调用方所有的池。</summary>
        public static Pool<T> CreatePool(T template)
        {
            if (prewarmed == null || !prewarmed.HasStorage || prewarmed.Template != template)
                return new Pool<T>();
            Pool<T> pool = prewarmed;
            prewarmed = null;
            return pool;
        }

        void IPoolPrewarm.Prewarm(int count)
        {
            if (prewarmed != null && (prewarmed.Template != this || !prewarmed.HasStorage))
            {
                prewarmed.Dispose();
                prewarmed = null;
            }
            prewarmed ??= new Pool<T>();
            prewarmed.Prewarm((T)this, count);
        }

        void IPoolable.OnRent() => OnGet();
        void IPoolable.OnReturn() => OnPut();

        protected virtual void OnGet() { }
        protected virtual void OnPut() { }
    }

    /// <summary>由单个使用方持有的实例池，每个池使用一个模板。</summary>
    public sealed class Pool<T> : IDisposable where T : Object
    {
        private readonly Queue<T> idle = new Queue<T>();
        private readonly HashSet<T> rented = new HashSet<T>();
        private Dictionary<T, double> deadlines;
        private List<T> expired;
        private Transform storage;
        private ResourceScope resourceScope;
        private string address;
        private Task<T> loading;
        private bool disposed;

        internal T Template { get; private set; }
        internal bool HasStorage => storage != null;

        /// <summary>异步加载模板。同一池并发准备时共享申请，释放池时同时归还句柄。</summary>
        public async Task<T> LoadAsync(string templateAddress)
        {
            if (disposed) throw new ObjectDisposedException(nameof(Pool<T>));
            if (string.IsNullOrWhiteSpace(templateAddress))
                throw new ArgumentException("模板地址不能为空。", nameof(templateAddress));
            if ((address != null && address != templateAddress) || (address == null && Template != null))
                throw new InvalidOperationException("一个池只允许使用一个模板。");

            address = templateAddress;
            resourceScope ??= new ResourceScope($"Pool:{templateAddress}");
            Task<T> request = loading ??= LoadTemplateAsync(templateAddress, resourceScope);
            try
            {
                T template = await request;
                if (disposed) throw new ObjectDisposedException(nameof(Pool<T>));
                return Template = template;
            }
            catch
            {
                if (loading == request)
                {
                    loading = null;
                    resourceScope.Dispose();
                    resourceScope = null;
                }
                throw;
            }
        }

        private static async Task<T> LoadTemplateAsync(string templateAddress, ResourceScope scope)
        {
            var handle = await AssetGroupService.AcquireAssetAsync<GameObject>(templateAddress, scope);
            if (handle.Result is T asset) return asset;
            if (handle.Result.GetComponent(typeof(T)) is T component) return component;
            throw new InvalidOperationException($"资源 {templateAddress} 缺少 {typeof(T).Name}。");
        }

        /// <summary>从指定模板借出实例，在激活前设置父节点并执行初始化。</summary>
        public T Rent(T template, Transform parent = null, Action<T> initialize = null, bool worldPositionStays = false)
        {
            if (template == null || disposed) return null;
            SetTemplate(template);
            T item = null;
            while (idle.Count > 0 && item == null) item = idle.Dequeue();
            if (item == null) item = CreateInstance();

            rented.Add(item);
            GameObject instance = GetGameObject(item);
            try
            {
                instance.transform.SetParent(parent, worldPositionStays);
                if (!rented.Contains(item) || item == null) return null;
                initialize?.Invoke(item);
                if (!rented.Contains(item) || item == null) return null;
                instance.SetActive(true);
                if (!rented.Contains(item) || item == null) return null;
                (item as IPoolable)?.OnRent();
                return rented.Contains(item) ? item : null;
            }
            catch
            {
                if (rented.Remove(item)) DestroyInstance(item);
                deadlines?.Remove(item);
                throw;
            }
        }

        /// <summary>归还仍属于当前池的借用实例，重复或跨池归还直接忽略。</summary>
        public void Return(T item)
        {
            if (disposed || ReferenceEquals(item, null) || !rented.Remove(item)) return;
            deadlines?.Remove(item);
            if (item == null) return;
            try
            {
                (item as IPoolable)?.OnReturn();
                if (item == null) return;
                GameObject instance = GetGameObject(item);
                instance.SetActive(false);
                if (disposed) DestroyInstance(item);
                else
                {
                    instance.transform.SetParent(GetStorage(), false);
                    if (disposed) DestroyInstance(item);
                    else idle.Enqueue(item);
                }
            }
            catch
            {
                DestroyInstance(item);
                throw;
            }
        }

        /// <summary>为本次借用登记缩放时间的回收期限。</summary>
        public void ReturnAfter(T item, float seconds)
        {
            if (disposed || item == null || !rented.Contains(item)) return;
            if (float.IsNaN(seconds) || float.IsInfinity(seconds))
                throw new ArgumentOutOfRangeException(nameof(seconds));
            if (seconds <= 0f) Return(item);
            else
            {
                deadlines ??= new Dictionary<T, double>();
                deadlines[item] = Time.timeAsDouble + seconds;
            }
        }

        /// <summary>由池的持有者驱动延迟回收。</summary>
        public void Tick()
        {
            if (deadlines == null || deadlines.Count == 0) return;
            double now = Time.timeAsDouble;
            expired ??= new List<T>();
            expired.Clear();
            foreach (var entry in deadlines)
                if (entry.Key == null || entry.Value <= now) expired.Add(entry.Key);

            for (int i = 0; i < expired.Count; i++)
            {
                T item = expired[i];
                if (deadlines.TryGetValue(item, out double deadline) && (item == null || deadline <= now))
                    Return(item);
            }
        }

        internal void Prewarm(T template, int count)
        {
            SetTemplate(template);
            // 启动场景切换后，首个面板仍能领取预热实例。
            Object.DontDestroyOnLoad(GetStorage().gameObject);
            while (idle.Count < count) idle.Enqueue(CreateInstance());
        }

        /// <summary>关闭池，销毁借出及空闲实例，再归还池持有的模板句柄。</summary>
        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            foreach (T item in rented)
            {
                if (item == null) continue;
                try { (item as IPoolable)?.OnReturn(); }
                catch (Exception exception) { Debug.LogException(exception); }
                DestroyInstance(item);
            }
            rented.Clear();
            idle.Clear();
            deadlines?.Clear();
            expired?.Clear();
            if (storage != null) Object.Destroy(storage.gameObject);
            Template = null;
            loading = null;
            resourceScope?.Dispose();
        }

        private void SetTemplate(T template)
        {
            if ((Template != null || address != null) && Template != template)
                throw new InvalidOperationException("一个池只允许使用一个模板。");
            Template = template;
        }

        private Transform GetStorage()
        {
            if (storage != null) return storage;
            var root = new GameObject($"{Template.name} Pool");
            root.SetActive(false);
            return storage = root.transform;
        }

        private T CreateInstance()
        {
            T item = Object.Instantiate(Template, GetStorage(), false);
            GetGameObject(item).SetActive(false);
            return item;
        }

        private static GameObject GetGameObject(T item) =>
            item is GameObject instance ? instance : ((Component)(Object)item).gameObject;

        private static void DestroyInstance(T item)
        {
            if (item == null) return;
            GameObject instance = GetGameObject(item);
            instance.SetActive(false);
            Object.Destroy(instance);
        }
    }
}
