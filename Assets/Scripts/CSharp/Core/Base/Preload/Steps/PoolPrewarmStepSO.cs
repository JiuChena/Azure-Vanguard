using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Core.Base
{
    /// <summary>配置要预热的池化预制体与数量。</summary>
    [CreateAssetMenu(fileName = "PoolPrewarm", menuName = "Framework/Preload/Pool Prewarm")]
    public sealed class PoolPrewarmStepSO : PreloadStepDefinitionSO
    {
        /// <summary>描述单个对象池的预热配置。</summary>
        [Serializable]
        private sealed class Entry
        {
            // 提供对象模板和池名的预制体。
            [Tooltip("预热用的预制体，根物体需有实现 IPoolPrewarm 的组件。")]
            public GameObject prefab;

            // 该对象池的预热目标数量。
            [Tooltip("对象池的预热目标实例数，单位为个。小于或等于 0 时跳过。")]
            public int count = 8;
        }

        // 按列表顺序处理的对象池预热条目。
        [SerializeField, Tooltip("填写启动时要预热的预制体和各自的目标数量。")]
        private Entry[] poolPrewarms = Array.Empty<Entry>();

        /// <summary>按预制体声明的池名执行对象池预热。</summary>
        /// <param name="reportProgress">启动服务传入的进度回调，本步骤由启动服务在执行完毕后统一上报。</param>
        /// <returns>列表处理完毕后返回已完成的任务。</returns>
        public override Task RunAsync(Action<float> reportProgress)
        {
            // 跳过空项及无效数量，缺少池名声明时记录错误并继续处理后续条目。
            foreach (Entry entry in poolPrewarms)
            {
                if (entry == null || entry.prefab == null || entry.count <= 0) continue;
                if (entry.prefab.TryGetComponent(out IPoolPrewarm item))
                    ObjectsPool.Instance.Prewarm(item.PrewarmPoolName, entry.prefab, entry.count);
                else
                    Debug.LogError($"[PoolPrewarm] 预制体未声明池名：{entry.prefab.name}", this);
            }

            return Task.CompletedTask;
        }
    }
}
