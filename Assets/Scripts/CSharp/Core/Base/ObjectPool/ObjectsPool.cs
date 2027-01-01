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
    /// 按业务池名复用 GameObject，清池时机由调用方决定。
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

        /// <summary>保存单个业务池的空闲实例。</summary>
        private sealed class Pool
        {
            // 等待再次取用的空闲实例。
            internal readonly Queue<GameObject> Idle = new Queue<GameObject>();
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

        /// <summary>销毁管理器时移除所有池和定时回收记录。</summary>
        private void OnDestroy()
        {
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

        /// <summary>按池名取实例，空池时使用调用方提供的预制体创建实例。</summary>
        public GameObject Get(string poolName, GameObject prefab, Transform parent = null,
            UnityAction<GameObject> callback = null, bool worldPositionStays = true)
        {
            if (prefab == null) return null;
            Pool pool = GetPool(poolName);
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
        public void Put(string poolName, GameObject obj, UnityAction<GameObject> callback = null,
            bool worldPositionStays = true)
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
            obj.transform.SetParent(transform, worldPositionStays);
            obj.SetActive(false);

            // 挂回或禁用对象会触发 Unity 回调，业务可能在回调里主动清池。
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
        public void Prewarm(string poolName, GameObject prefab, int count)
        {
            if (prefab == null || count <= 0) return;
            Pool pool = GetPool(poolName);
            for (int i = pool.Idle.Count; i < count; i++)
            {
                GameObject item = Instantiate(prefab, transform, false);
                item.name = poolName;
                item.SetActive(false);
                pool.Idle.Enqueue(item);
            }
        }

        /// <summary>清理指定业务池的空闲实例和等待定时回收的实例。</summary>
        /// <param name="poolName">要移除的池名，已移除时直接返回。</param>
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
        }

        public void ClearAll()
        {
            foreach (string poolName in new List<string>(pools.Keys)) Clear(poolName);
        }

        /// <summary>按业务池名取得现有池或创建新池。</summary>
        /// <param name="poolName">非空的业务池名。</param>
        /// <returns>当前业务池。</returns>
        private Pool GetPool(string poolName)
        {
            if (string.IsNullOrWhiteSpace(poolName)) throw new System.ArgumentException("需要指定对象池名称。", nameof(poolName));
            if (!pools.TryGetValue(poolName, out Pool pool))
            {
                pool = new Pool();
                pools.Add(poolName, pool);
            }
            return pool;
        }
    }
}
