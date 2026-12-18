using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.ResourceManagement.AsyncOperations;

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

        /// <summary>保存单个业务池的实例和资源归属。</summary>
        private sealed class Pool
        {
            // 等待再次取用的空闲实例。
            internal readonly Queue<GameObject> Idle = new Queue<GameObject>();
            // 所属资源的释放事件名，未绑定依赖时为空。
            internal string ReleaseEvent;
            // 当前池的清理回调，清池时用于退订。
            internal UnityAction ReleaseListener;
            // 按地址取对象时，由该池的资源组保活模板。
            internal ResourceScope PrefabScope;
            // 该池的模板获取任务，供同时取对象的业务复用。
            internal Task<AsyncOperationHandle<GameObject>> PrefabLoad;
        }

        private readonly Dictionary<string, Pool> pools = new Dictionary<string, Pool>(System.StringComparer.Ordinal);

        // 延迟回池缓冲队列：存放等待延迟时间到期的回池对象
        private readonly Queue<BufferReturnObjectInfo> bufferQueue = new Queue<BufferReturnObjectInfo>();
        // 每个实例只承认最后一次计划，提前归还时作废票据。
        private readonly Dictionary<GameObject, ulong> timedReturns = new Dictionary<GameObject, ulong>();
        private ulong nextReturnTicket;

        /// <summary>建立唯一的跨场景对象池实例。</summary>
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
        }

        /// <summary>清理所有池及其监听，移除定时回收记录。</summary>
        private void OnDestroy()
        {
            // 清池时退订每个池的资源释放监听，再移除剩余回收记录。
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
        /// <param name="poolName">要取对象的业务池名。</param>
        /// <param name="addressableKey">池使用的预制体地址。</param>
        /// <param name="parent">实例的父节点，为空时挂到场景根。</param>
        /// <param name="callback">取到实例后的回调，为空时跳过。</param>
        public async void Get(string poolName, string addressableKey, Transform parent = null,
            UnityAction<GameObject> callback = null)
        {
            Pool pool = GetPool(poolName);
            ResourceScope scope = pool.PrefabScope ??= new ResourceScope($"Pool:{poolName}");
            Task<AsyncOperationHandle<GameObject>> load = null;
            AsyncOperationHandle<GameObject> handle;
            try
            {
                load = pool.PrefabLoad ??= AddressableManager.Instance.AcquireAssetAsync<GameObject>(addressableKey, scope);
                handle = await load;
            }
            catch (System.OperationCanceledException) when (scope.IsDisposed) { return; }
            catch (System.Exception exception)
            {
                if (pool.PrefabLoad == load) pool.PrefabLoad = null;
                Debug.LogException(exception);
                return;
            }

            // 旧池的在途任务即使完成，也不能给同名新池创建实例。
            if (scope.IsDisposed) return;
            Get(poolName, handle.Result, parent: parent, callback: callback);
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
        /// <param name="poolName">取用实例时指定的池名。</param>
        /// <param name="obj">要归还的实例，为空时跳过。</param>
        /// <param name="callback">归还前清理实例的动作，为空时跳过。</param>
        /// <param name="worldPositionStays">挂回池节点时是否保留世界变换。</param>
        /// <param name="dependencyKey">可选的 GameObject 地址或完整资源键，用于给尚未绑定依赖的池登记释放监听。</param>
        public void Put(string poolName, GameObject obj, UnityAction<GameObject> callback = null,
            bool worldPositionStays = true, string dependencyKey = null)
        {
            if (obj == null) return;
            pools.TryGetValue(poolName, out Pool pool);

            // 先执行归还清理，回调期间原池被移除时直接销毁实例。
            timedReturns.Remove(obj);
            callback?.Invoke(obj);
            if (pool == null || !pools.TryGetValue(poolName, out Pool current) || current != pool)
            {
                Destroy(obj);
                return;
            }
            BindDependency(poolName, pool, dependencyKey);
            obj.transform.SetParent(transform, worldPositionStays);
            obj.SetActive(false);

            // 挂回或禁用对象会触发 Unity 回调，资源可能在回调里释放。
            if (pools.TryGetValue(poolName, out current) && current == pool) pool.Idle.Enqueue(obj);
            else Destroy(obj);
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

        /// <summary>清理指定业务池的回收对象和释放订阅，并关闭模板资源组。</summary>
        /// <param name="poolName">要移除的池名，已移除时直接返回。</param>
        public void Clear(string poolName)
        {
            if (!pools.Remove(poolName, out Pool pool)) return;

            // 先取消本代池的监听，再销毁空闲实例和等待回收的实例。
            if (pool.ReleaseListener != null)
                EventCenter.Instance.Unregister(pool.ReleaseEvent, pool.ReleaseListener);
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
            pool.PrefabScope?.Dispose();
        }

        public void ClearAll()
        {
            foreach (string poolName in new List<string>(pools.Keys)) Clear(poolName);
        }

        /// <summary>取得现有池或创建新池，并登记首次声明的资源依赖。</summary>
        /// <param name="poolName">非空的业务池名。</param>
        /// <param name="dependencyKey">资源依赖，为空时暂不订阅释放事件。</param>
        /// <returns>当前业务池。</returns>
        private Pool GetPool(string poolName, string dependencyKey = null)
        {
            if (string.IsNullOrWhiteSpace(poolName)) throw new System.ArgumentException("需要指定对象池名称。", nameof(poolName));
            if (!pools.TryGetValue(poolName, out Pool pool))
            {
                pool = new Pool();
                pools.Add(poolName, pool);
            }
            BindDependency(poolName, pool, dependencyKey);
            return pool;
        }

        /// <summary>为当前业务池登记一次资源释放监听，依赖释放时只清理本代池。</summary>
        /// <param name="poolName">当前池的业务名称。</param>
        /// <param name="pool">要绑定的池实例。</param>
        /// <param name="dependencyKey">资源依赖，为空时省略，普通地址按 GameObject 类型定位。</param>
        private void BindDependency(string poolName, Pool pool, string dependencyKey)
        {
            if (pool.ReleaseListener != null || string.IsNullOrWhiteSpace(dependencyKey)) return;

            // 按完整键订阅，避免同地址的另一种资源类型误清当前池。
            string resourceKey = dependencyKey.Contains("::")
                ? dependencyKey
                : AddressableManager.BuildResourceKey<GameObject>(dependencyKey);
            pool.ReleaseEvent = EventNames.ResourceReleased(resourceKey);
            pool.ReleaseListener = () =>
            {
                if (pools.TryGetValue(poolName, out Pool current) && current == pool) Clear(poolName);
            };
            EventCenter.Instance.Register(pool.ReleaseEvent, pool.ReleaseListener);
        }
    }
}
