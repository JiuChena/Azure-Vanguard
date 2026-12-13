using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Core.Gear
{
    /// <summary>由预热条目的业务组件提供默认池名，预加载器无需维护业务键表。</summary>
    public interface IPoolPrewarm
    {
        string PrewarmPoolName { get; }
    }

    /// <summary>
    /// 对象池模块。缓存已实例化的 GameObject 避免重复 Instantiate/Destroy，支持基于资源依赖的自动清理。
    /// </summary>
    [XLua.LuaCallCSharp]
    public class ObjectsPool : MonoBehaviour
    {
        private static ObjectsPool instance;
        private static readonly object _lock = new();

        // 销毁面板时只向仍然存活的池归还，避免退出游戏时重新创建单例。
        internal static ObjectsPool Existing => instance != null ? instance : null;

        public static ObjectsPool Instance
        {
            get
            {
                if (instance == null)
                {
                    lock (_lock)
                    {
                        if(instance != null) return instance;
                        
                        GameObject obj = new GameObject("ObjectsPool");
                        instance = obj.AddComponent<ObjectsPool>();
                    }
                }

                return instance;
            }
        }

        // 每个业务池独立持有空闲队列、所属资源和自行加载的预制体租约。
        private sealed class Pool
        {
            internal readonly Queue<GameObject> Idle = new Queue<GameObject>();
            internal string Dependency;
            internal ResourceLease<GameObject> PrefabLease;
        }

        private readonly Dictionary<string, Pool> pools = new Dictionary<string, Pool>(System.StringComparer.Ordinal);

        // 延迟回池缓冲队列：存放等待延迟时间到期的回池对象
        private readonly Queue<BufferReturnObjectInfo> bufferQueue = new Queue<BufferReturnObjectInfo>();
        // 每个实例只承认最后一次计划，提前归还时作废票据。
        private readonly Dictionary<GameObject, ulong> timedReturns = new Dictionary<GameObject, ulong>();
        private ulong nextReturnTicket;

        private void Awake()
        {
            // 单例防重：若已存在同类型实例则销毁自身
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);

            // 订阅全局资源释放事件，依赖资源释放时自动清池
            AddressableManager.OnResourceReleased -= OnDependencyReleased;
            AddressableManager.OnResourceReleased += OnDependencyReleased;
        }

        private void OnDestroy()
        {
            // 取消事件订阅，防止静态事件持有已销毁实例的引用
            AddressableManager.OnResourceReleased -= OnDependencyReleased;
            ClearAll();
            bufferQueue.Clear();
            timedReturns.Clear();
            if (instance == this) instance = null;
        }

        private void Update()
        {
            // 缓冲队列为空时跳过，避免每帧无效轮询
            if (bufferQueue.Count == 0) return;

            double now = Time.timeAsDouble;
            int count = bufferQueue.Count;
            for (int i = 0; i < count && bufferQueue.Count > 0; i++)
            {
                BufferReturnObjectInfo pending = bufferQueue.Dequeue();
                if (!timedReturns.TryGetValue(pending.obj, out ulong ticket) || ticket != pending.ticket) continue;
                if (pending.obj == null) timedReturns.Remove(pending.obj);
                else if (pending.returnAt <= now) Put(pending.poolName, pending.obj);
                else bufferQueue.Enqueue(pending);
            }
        }

        /// <summary>池名决定实例归属，地址只用于获取预制体。清池后到达的加载结果立即归还。</summary>
        public async void Get(string poolName, string addressableKey, Transform parent = null,
            UnityAction<GameObject> callback = null)
        {
            Pool pool = GetPool(poolName);
            if (pool.PrefabLease == null)
            {
                ResourceLease<GameObject> lease;
                try
                {
                    lease = await AddressableManager.Instance.AcquireAssetAsync<GameObject>(addressableKey);
                }
                catch (System.Exception exception)
                {
                    Debug.LogException(exception);
                    return;
                }

                if (!pools.TryGetValue(poolName, out Pool current) || current != pool)
                {
                    lease.Dispose();
                    return;
                }
                if (pool.PrefabLease == null) pool.PrefabLease = lease;
                else lease.Dispose();
            }
            Get(poolName, pool.PrefabLease.Asset, parent: parent, callback: callback);
        }

        /// <summary>用业务传入的名称取实例。依赖地址只控制清理时机，面板之间可共用同一模板。</summary>
        public GameObject Get(string poolName, GameObject prefab, string dependencyKey = null, Transform parent = null,
            UnityAction<GameObject> callback = null, bool worldPositionStays = true)
        {
            if (prefab == null) return null;
            Pool pool = GetPool(poolName, dependencyKey);
            GameObject item = null;
            while (pool.Idle.Count > 0 && item == null) item = pool.Idle.Dequeue();
            if (item == null)
            {
                item = Instantiate(prefab);
                item.name = poolName;
            }
            item.transform.SetParent(parent, worldPositionStays);
            callback?.Invoke(item);
            item.SetActive(true);
            return item;
        }

        /// <summary>由调用者明确指定归还目标。已释放的池不接受迟到的实例。</summary>
        public void Put(string poolName, GameObject obj, UnityAction<GameObject> callback = null, bool worldPositionStays = true)
        {
            if (obj == null) return;
            timedReturns.Remove(obj);
            callback?.Invoke(obj);
            if (!pools.TryGetValue(poolName, out Pool pool))
            {
                Destroy(obj);
                return;
            }
            obj.transform.SetParent(transform, worldPositionStays);
            obj.SetActive(false);
            pool.Idle.Enqueue(obj);
        }

        /// <summary>延迟回收时保存调用方给出的池名，不依赖实例的显示名称。</summary>
        public void TimerPut(string poolName, GameObject obj, float delayTime)
        {
            if (obj == null) return;
            if (float.IsNaN(delayTime) || float.IsInfinity(delayTime))
                throw new System.ArgumentOutOfRangeException(nameof(delayTime));
            if (delayTime <= 0f)
            {
                Put(poolName, obj);
                return;
            }
            ulong ticket = ++nextReturnTicket;
            timedReturns[obj] = ticket;
            bufferQueue.Enqueue(new BufferReturnObjectInfo(poolName, obj, Time.timeAsDouble + delayTime, ticket));
        }

        /// <summary>按业务池名补足空闲实例，重复预热不重复创建。</summary>
        public void Prewarm(string poolName, GameObject prefab, int count, string dependencyKey = null)
        {
            if (prefab == null || count <= 0) return;
            Pool pool = GetPool(poolName, dependencyKey);
            for (int i = pool.Idle.Count; i < count; i++)
            {
                GameObject item = Instantiate(prefab, transform, false);
                item.name = poolName;
                item.SetActive(false);
                pool.Idle.Enqueue(item);
            }
        }

        /// <summary>仅清理指定业务池及其自行持有的租约。</summary>
        public void Clear(string poolName)
        {
            if (!pools.Remove(poolName, out Pool pool)) return;
            while (pool.Idle.Count > 0)
            {
                GameObject item = pool.Idle.Dequeue();
                if (item != null) Destroy(item);
            }
            int count = bufferQueue.Count;
            for (int i = 0; i < count; i++)
            {
                BufferReturnObjectInfo pending = bufferQueue.Dequeue();
                if (pending.poolName != poolName)
                {
                    bufferQueue.Enqueue(pending);
                    continue;
                }
                if (!timedReturns.TryGetValue(pending.obj, out ulong ticket) || ticket != pending.ticket) continue;
                timedReturns.Remove(pending.obj);
                if (pending.obj != null) Destroy(pending.obj);
            }
            pool.PrefabLease?.Dispose();
        }

        public void ClearAll()
        {
            foreach (string poolName in new List<string>(pools.Keys)) Clear(poolName);
        }

        private Pool GetPool(string poolName, string dependencyKey = null)
        {
            if (string.IsNullOrWhiteSpace(poolName)) throw new System.ArgumentException("需要指定对象池名称。", nameof(poolName));
            if (!pools.TryGetValue(poolName, out Pool pool))
            {
                pool = new Pool();
                pools.Add(poolName, pool);
            }
            // 预热后首次领取时绑定。面板名按 GameObject 地址处理，也可直接传租约的完整资源键。
            if (pool.Dependency == null && !string.IsNullOrWhiteSpace(dependencyKey))
                pool.Dependency = dependencyKey.Contains("::")
                    ? dependencyKey
                    : AddressableManager.BuildResourceKey<GameObject>(dependencyKey);
            return pool;
        }

        private void OnDependencyReleased(string resourceKey)
        {
            if (string.IsNullOrEmpty(resourceKey) || pools.Count == 0) return;
            List<string> expired = null;
            foreach (var pair in pools)
            {
                if (pair.Value.Dependency != resourceKey) continue;
                (expired ??= new List<string>()).Add(pair.Key);
            }
            if (expired == null) return;
            foreach (string poolName in expired) Clear(poolName);
        }
    }
}
