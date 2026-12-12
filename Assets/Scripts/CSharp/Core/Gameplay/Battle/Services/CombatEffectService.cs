using System;
using System.Collections.Generic;
using Framework.Gameplay.Abilities.Buff;

namespace Framework.Gameplay.Battle
{
    /// <summary>战斗效果宿主，按单位实例持有容器并驱动模拟生命周期。</summary>
    public sealed class CombatEffectService : ICombatSubservice
    {
        // 运行期准备代次，保证内容计时状态不跨战斗复用。
        private static int nextEpoch;
        // 单位实例 → 唯一效果容器。
        private readonly Dictionary<BattleUnitState, BuffRuntimeData> containers = new Dictionary<BattleUnitState, BuffRuntimeData>();
        // 缓存容器列表，Tick中不枚举可能变更的字典。
        private readonly List<BuffRuntimeData> ordered = new List<BuffRuntimeData>();
        // 当前所属战斗。
        private CombatService service;
        // 清理期间禁止获取容器。
        private bool stopping;
        // 服务Tick回调重入深度，遍历期间移除容器只清空槽位。
        private int iterationDepth;

        public float Elapsed { get; private set; }
        public int Epoch { get; private set; }
        public int ContainerCount => containers.Count;

        /// <summary>绑定战斗生命周期事件。</summary>
        /// <param name="combatService">所属战斗。</param>
        public void Begin(CombatService combatService)
        {
            Reset();
            service = combatService ?? throw new ArgumentNullException(nameof(combatService));
            Epoch = ++nextEpoch;
            service.UnitSpawned += OnSpawned;
            service.UnitDowned += OnDowned;
            service.EnemyRemoved += OnRemoved;
        }

        /// <summary>取得单位唯一容器，不按UnitId混同实例。</summary>
        /// <param name="unit">具体单位。</param>
        /// <returns>该单位容器。</returns>
        public BuffRuntimeData GetOrCreate(BattleUnitState unit)
        {
            if (stopping) throw new InvalidOperationException("战斗效果正在清理");
            if (!containers.TryGetValue(unit, out BuffRuntimeData data))
            {
                data = new BuffRuntimeData(unit, service);
                containers.Add(unit, data);
                ordered.Add(data);
            }
            return data;
        }

        /// <summary>查询已存在容器，不触发创建。</summary>
        /// <param name="unit">单位。</param>
        /// <param name="data">容器。</param>
        /// <returns>存在为真。</returns>
        public bool TryGet(BattleUnitState unit, out BuffRuntimeData data) => containers.TryGetValue(unit, out data);

        /// <summary>BE或命中触发，具体目标编排交给内容模块。</summary>
        /// <param name="effectId">配置ID。</param>
        /// <param name="source">来源。</param>
        /// <param name="target">显式命中目标。</param>
        /// <param name="level">参数等级，零时按技能槽读取。</param>
        public void Execute(int effectId, BattleUnitState source, BattleUnitState target = null, int level = 0)
        {
            if (stopping || service == null || !service.IsBattleActive || source == null || !source.IsAlive || source.Hp <= 0) return;
            EffectContentCatalog.Activate(new EffectActivationContext(effectId, service, source, target, level));
        }

        /// <summary>Advances effect lifetimes using the battle clock.</summary>
        /// <param name="deltaTime">有效模拟秒数。</param>
        /// <param name="runGameplay">Whether to advance the combat clock and invoke periodic gameplay callbacks.</param>
        public void Tick(float deltaTime, bool runGameplay = true)
        {
            if (deltaTime <= 0f || float.IsNaN(deltaTime) || float.IsInfinity(deltaTime)) return;
            if (runGameplay)
            {
                Elapsed += deltaTime;
                EffectContentCatalog.TickLua(deltaTime);
            }
            int count = ordered.Count;
            iterationDepth++;
            try
            {
                // 移除和Reset都保留空槽，新增容器从下一拍开始推进。
                for (int i = 0; i < count; i++)
                {
                    BuffRuntimeData data = ordered[i];
                    if (data != null && data.Unit.IsAlive && data.Unit.Hp > 0) data.Tick(deltaTime, runGameplay);
                }
            }
            finally
            {
                iterationDepth--;
                if (iterationDepth == 0) Compact();
            }
        }

        /// <summary>先停止事件与Tick，再清实例资源，最后解除容器和内容准备引用。</summary>
        public void Reset()
        {
            if (stopping) return;
            stopping = true;
            try
            {
                if (service != null)
                {
                    service.UnitSpawned -= OnSpawned;
                    service.UnitDowned -= OnDowned;
                    service.EnemyRemoved -= OnRemoved;
                }
                for (int i = ordered.Count - 1; i >= 0; i--)
                {
                    BuffRuntimeData data = ordered[i];
                    ordered[i] = null;
                    data?.Reset();
                }
                if (iterationDepth == 0) ordered.Clear();
                containers.Clear();
                Elapsed = 0f;
                service = null;
            }
            finally { stopping = false; }
        }

        /// <summary>登记新单位容器，先于具体内容接收出生事件。</summary>
        /// <param name="unit">新单位。</param>
        private void OnSpawned(BattleUnitState unit) => GetOrCreate(unit);
        /// <summary>倒地时注销全部实例，天赋根内容自动撤回自身分发的效果。</summary>
        /// <param name="unit">倒地单位。</param>
        private void OnDowned(BattleUnitState unit)
        {
            if (containers.TryGetValue(unit, out BuffRuntimeData data)) data.Reset();
        }
        /// <summary>敌人出表时清理并解除单位引用。</summary>
        /// <param name="unit">出表单位。</param>
        private void OnRemoved(BattleUnitState unit)
        {
            if (!containers.TryGetValue(unit, out BuffRuntimeData data)) return;
            data.Reset();
            containers.Remove(unit);
            int index = ordered.IndexOf(data);
            if (index >= 0) ordered[index] = null;
            if (iterationDepth == 0) Compact();
        }

        /// <summary>最外层Tick结束后清理已移除的容器槽位。</summary>
        private void Compact()
        {
            for (int i = ordered.Count - 1; i >= 0; i--)
                if (ordered[i] == null) ordered.RemoveAt(i);
        }
    }
}
