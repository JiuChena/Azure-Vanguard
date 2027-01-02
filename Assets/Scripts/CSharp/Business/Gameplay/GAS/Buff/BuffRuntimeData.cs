using Core.Base.GAS;
using System;
using System.Collections.Generic;
using Business.Gameplay.GAS.Stat;
using Business.Gameplay.Battle;
using Business.Gameplay.Unit;
using UnityEngine;

namespace Business.Gameplay.GAS.Buff
{
    /// <summary>单位效果容器，统一维护注册、计时、叠层和资源回收。</summary>
    public sealed class BuffRuntimeData : IAbilityRuntimeData
    {
        // 效果ID → 单位唯一运行实例。
        private readonly Dictionary<int, EffectInstance> byId = new Dictionary<int, EffectInstance>();
        // 注册顺序；遍历期间注销置空，最外层退出整理，避免快照分配。
        private readonly List<EffectInstance> effects = new List<EffectInstance>();
        // 回调嵌套深度。
        private int iterationDepth;
        // 重置期间禁止新注册。
        private bool resetting;
        // 状态版本，供UI检测变更。
        private int revision;

        public BattleUnitState Unit { get; }
        public StatRuntimeData StatData { get; }
        public CombatService Battle { get; }
        public IReadOnlyList<EffectInstance> Effects => effects;
        public int EffectCount => byId.Count;
        public int Revision => revision;

        /// <summary>持久效果初始化成功后通知订阅者。参数包含实例、定义、来源和目标。</summary>
        public event Action<EffectInstance> EffectRegistered;

        /// <summary>持久效果移出容器后、释放内容前通知订阅者，此时来源和目标仍可读取。</summary>
        public event Action<EffectInstance> EffectUnregistered;

        /// <summary>绑定单位唯一属性数据和所属战斗。</summary>
        /// <param name="unit">所属单位。</param>
        /// <param name="battle">所属战斗；独立验证可为空。</param>
        public BuffRuntimeData(BattleUnitState unit, CombatService battle = null)
        {
            Unit = unit ?? throw new ArgumentNullException(nameof(unit));
            StatData = unit.StatData;
            Battle = battle;
        }

        #region Register

        /// <summary>先处理重复策略，仅首次注册才创建内容实例。</summary>
        /// <param name="effectId">配置ID。</param>
        /// <param name="source">施加来源，空则自身。</param>
        /// <param name="level">参数等级。</param>
        /// <returns>现有或新建实例；失败或瞬时完成返回空。</returns>
        public EffectInstance Register(int effectId, BattleUnitState source = null, int level = 1)
        {
            if (!EffectDataLibrary.TryGet(effectId, out EffectRow definition))
                throw new InvalidOperationException($"效果定义缺失：{effectId}");
            return RegisterDefinition(definition, source ?? Unit, level, () => EffectContentCatalog.Create(definition.ScriptKey));
        }

        /// <summary>按已验证定义注册，工厂仅在首次注册调用。</summary>
        /// <param name="definition">效果定义。</param>
        /// <param name="source">来源。</param>
        /// <param name="level">等级。</param>
        /// <param name="factory">内容工厂。</param>
        /// <returns>持久实例或空。</returns>
        public EffectInstance RegisterDefinition(EffectRow definition, BattleUnitState source, int level, Func<IEffectContent<EffectInstance>> factory)
        {
            if (resetting) return null;
            if (definition == null || factory == null) throw new ArgumentNullException();
            ValidateDefinition(definition);
            if (definition.LifetimeType != "Instant" && byId.TryGetValue(definition.EffectId, out EffectInstance existing))
            {
                // 不替换来源、等级或内容，只改变通用生命周期状态。
                if (definition.ReapplyPolicy == "Ignore") return existing;
                existing.RemainingTime = definition.LifetimeType == "Timed" ? definition.Duration : -1f;
                if (definition.ReapplyPolicy == "StackAndRefresh" && existing.Stacks < definition.MaxStacks)
                {
                    int previous = existing.Stacks++;
                    revision++;
                    try { existing.RuntimeContent?.StacksChanged(previous); }
                    catch (Exception exception) { Fail(existing, exception); }
                }
                return existing.IsDisposed ? null : existing;
            }

            // 初始化前占位，相同ID初始化重入仍命中同一实例。
            var instance = new EffectInstance(this, definition, source ?? Unit, level);
            bool persistent = definition.LifetimeType != "Instant";
            if (persistent)
            {
                byId.Add(definition.EffectId, instance);
                effects.Add(instance);
                revision++;
            }
            iterationDepth++;
            try
            {
                instance.RuntimeContent = factory() ?? throw new InvalidOperationException("效果工厂返回空");
                instance.RuntimeContent.Initialize(instance);
            }
            catch (Exception exception) { Fail(instance, exception); }
            finally
            {
                if (!persistent) instance.EndLifetime();
                iterationDepth--;
                if (iterationDepth == 0) Compact();
            }
            // 初始化失败或初始化过程中已经注销的实例不发布注册通知。
            if (persistent && !instance.IsDisposed)
            {
                instance.IsRegistered = true;
                NotifySubscribers(EffectRegistered, instance, expectedRegistration: true);
            }
            return instance.IsDisposed ? null : instance;
        }

        /// <summary>查询当前单位的唯一实例。</summary>
        /// <param name="effectId">效果ID。</param>
        /// <param name="instance">实例。</param>
        /// <returns>命中为真。</returns>
        public bool TryGet(int effectId, out EffectInstance instance) => byId.TryGetValue(effectId, out instance);

        /// <summary>先摘除索引再注销内容，允许回调安全重入。</summary>
        /// <param name="effectId">效果ID。</param>
        public void Unregister(int effectId)
        {
            if (!byId.TryGetValue(effectId, out EffectInstance instance)) return;
            byId.Remove(effectId);
            int index = effects.IndexOf(instance);
            if (index >= 0) effects[index] = null;
            revision++;
            iterationDepth++;
            try { ReleaseEffect(instance); }
            finally
            {
                iterationDepth--;
                if (iterationDepth == 0) Compact();
            }
        }

        #endregion

        #region Lifecycle

        /// <summary>按模拟时钟推进，到期帧先注销，新增效果下拍才Tick。</summary>
        /// <param name="deltaTime">有效模拟秒数。</param>
        /// <param name="runGameplay">Whether to run periodic effect callbacks after updating the lifetime.</param>
        public void Tick(float deltaTime, bool runGameplay = true)
        {
            if (deltaTime <= 0f || float.IsNaN(deltaTime) || float.IsInfinity(deltaTime)) return;
            iterationDepth++;
            int count = effects.Count;
            try
            {
                for (int i = 0; i < count; i++)
                {
                    EffectInstance instance = effects[i];
                    if (instance == null || instance.IsDisposed) continue;
                    if (instance.Definition.LifetimeType == "Timed")
                    {
                        instance.RemainingTime = Math.Max(0f, instance.RemainingTime - deltaTime);
                        if (instance.RemainingTime <= 0f) { Unregister(instance.EffectId); continue; }
                    }
                    if (!runGameplay) continue;
                    float interval = instance.Definition.TickInterval;
                    // 零间隔仅维护到期时间，不调度内容回调。
                    if (interval <= 0f) continue;
                    instance.TickElapsed += deltaTime;
                    if (instance.TickElapsed < interval) continue;
                    float elapsed = instance.TickElapsed;
                    instance.TickElapsed = 0f;
                    try { instance.RuntimeContent.Tick(elapsed); }
                    catch (Exception exception) { Fail(instance, exception); }
                }
            }
            finally
            {
                iterationDepth--;
                if (iterationDepth == 0) Compact();
            }
        }

        /// <summary>幂等清空，一条内容清理失败也继续释放其余实例。</summary>
        public void Reset()
        {
            if (resetting) return;
            resetting = true;
            iterationDepth++;
            try
            {
                byId.Clear();
                for (int i = effects.Count - 1; i >= 0; i--)
                {
                    EffectInstance instance = effects[i];
                    effects[i] = null;
                    if (instance != null) ReleaseEffect(instance);
                }
                revision++;
            }
            finally
            {
                iterationDepth--;
                resetting = false;
                if (iterationDepth == 0) Compact();
            }
        }

        #endregion

        #region Private

        /// <summary>发送对应的注销通知并释放效果资源。</summary>
        /// <param name="instance">刚从容器移除的实例。</param>
        private void ReleaseEffect(EffectInstance instance)
        {
            if (instance.IsRegistered)
            {
                instance.IsRegistered = false;
                NotifySubscribers(EffectUnregistered, instance, expectedRegistration: false);
            }
            instance.EndLifetime();
        }

        /// <summary>隔离订阅者异常，并在回调改变该实例的注册状态时停止发送过期通知。</summary>
        /// <param name="subscribers">事件当前的订阅者。</param>
        /// <param name="instance">发生变更的效果实例。</param>
        /// <param name="expectedRegistration">本次通知对应的登记状态。</param>
        private static void NotifySubscribers(Action<EffectInstance> subscribers, EffectInstance instance, bool expectedRegistration)
        {
            if (subscribers == null) return;
            foreach (Action<EffectInstance> subscriber in subscribers.GetInvocationList())
            {
                if (instance.IsRegistered != expectedRegistration) break;
                try { subscriber(instance); }
                catch (Exception exception) { Debug.LogError($"[Effect] {instance.EffectId} 注册状态通知失败：{exception}"); }
            }
        }

        /// <summary>校验有限枚举及范围，拒绝静默兜底。</summary>
        /// <param name="definition">定义。</param>
        private static void ValidateDefinition(EffectRow definition)
        {
            if (definition.EffectId <= 0 || definition.MaxStacks < 1 || definition.TickInterval < 0f
                || (definition.LifetimeType != "Instant" && definition.LifetimeType != "Timed" && definition.LifetimeType != "Permanent")
                || (definition.LifetimeType == "Timed" && definition.Duration <= 0f)
                || (definition.ReapplyPolicy != "Ignore" && definition.ReapplyPolicy != "Refresh" && definition.ReapplyPolicy != "StackAndRefresh"))
                throw new InvalidOperationException($"效果定义无效：{definition.EffectId}");
        }

        /// <summary>移除回调异常实例并记录原因。</summary>
        /// <param name="instance">失败实例。</param>
        /// <param name="exception">原因。</param>
        private void Fail(EffectInstance instance, Exception exception)
        {
            Debug.LogError($"[Effect] {instance.EffectId} 执行失败：{exception}");
            if (byId.TryGetValue(instance.EffectId, out EffectInstance current) && ReferenceEquals(current, instance))
                Unregister(instance.EffectId);
            else instance.EndLifetime();
        }

        /// <summary>回调最外层退出时整理空槽，不分配快照。</summary>
        private void Compact()
        {
            for (int i = effects.Count - 1; i >= 0; i--)
                if (effects[i] == null || effects[i].IsDisposed) effects.RemoveAt(i);
        }

        #endregion
    }
}
