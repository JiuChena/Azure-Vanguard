using Core.Base.GAS;
using System;
using Business.Gameplay.GAS.Buff;
using UnityEngine;
using XLua;

namespace Business.Gameplay.Battle
{
    [CSharpCallLua]
    public delegate LuaTable LuaEffectCreate();
    [CSharpCallLua]
    public delegate void LuaEffectInitialize(LuaTable self, EffectInstance instance);
    [CSharpCallLua]
    public delegate void LuaEffectStackChanged(LuaTable self, int previousStacks);
    [CSharpCallLua]
    public delegate void LuaEffectTick(LuaTable self, float deltaTime);
    [CSharpCallLua]
    public delegate void LuaEffectDispose(LuaTable self);
    [CSharpCallLua]
    public delegate void LuaEffectUnitEvent(LuaTable self, BattleUnitState unit);
    [CSharpCallLua]
    public delegate void LuaEffectDamageEvent(LuaTable self, BattleUnitState attacker, BattleUnitState target, int kind);
    [CSharpCallLua]
    public delegate void LuaEffectActivate(LuaEffectActivation context);

    /// <summary>把一个Lua效果实例交给现有C#生命周期宿主管理。</summary>
    public sealed class LuaEffectContent : IEffectContent<EffectInstance>
    {
        private LuaTable state; // 当前效果的独立Lua实例。
        private LuaEffectInitialize initialize; // 初始化委托。
        private LuaEffectStackChanged stacksChanged; // 叠层变化委托。
        private LuaEffectTick tick; // 周期回调委托。
        private LuaEffectDispose dispose; // 内容注销委托。
        private LuaEffectUnitEvent unitSpawned; // 单位出生和复活回调。
        private LuaEffectUnitEvent burstStarted; // 大招成功施放回调。
        private LuaEffectDamageEvent damageDealt; // 伤害事件回调。
        private EffectInstance instance; // 所属C#效果实例。
        private bool subscribedUnits; // 是否已订阅单位事件。
        private bool subscribedDamage; // 是否已订阅伤害事件。

        /// <summary>从共享模块创建独立实例，绑定并缓存生命周期委托。</summary>
        /// <param name="module">已准备的Lua效果模块。</param>
        public LuaEffectContent(LuaTable module)
        {
            if (module == null) throw new ArgumentNullException(nameof(module));
            LuaEffectCreate create = module.Get<LuaEffectCreate>("create");
            if (create == null) throw new InvalidOperationException("Lua效果缺少create方法。");
            state = create() ?? throw new InvalidOperationException("Lua效果create未返回实例表。");
            try
            {
                initialize = state.Get<LuaEffectInitialize>("initialize") ?? throw new InvalidOperationException("Lua效果缺少initialize方法。");
                stacksChanged = state.Get<LuaEffectStackChanged>("stacksChanged");
                tick = state.Get<LuaEffectTick>("tick");
                dispose = state.Get<LuaEffectDispose>("dispose");
                unitSpawned = state.Get<LuaEffectUnitEvent>("unitSpawned");
                burstStarted = state.Get<LuaEffectUnitEvent>("burstStarted");
                damageDealt = state.Get<LuaEffectDamageEvent>("damageDealt");
            }
            catch
            {
                state.Dispose();
                state = null;
                throw;
            }
        }

        /// <inheritdoc/>
        public void Initialize(EffectInstance instance)
        {
            this.instance = instance;
            if (unitSpawned != null)
            {
                instance.Battle.UnitSpawned += OnUnitSpawned;
                instance.Battle.UnitRevived += OnUnitSpawned;
                subscribedUnits = true;
            }
            if (burstStarted != null) instance.Battle.Resources.BurstStarted += OnBurstStarted;
            if (damageDealt != null)
            {
                instance.Battle.DamageDealt += OnDamageDealt;
                subscribedDamage = true;
            }
            initialize(state, instance);
        }
        /// <inheritdoc/>
        public void StacksChanged(int previousStacks) => stacksChanged?.Invoke(state, previousStacks);
        /// <inheritdoc/>
        public void Tick(float deltaTime) => tick?.Invoke(state, deltaTime);

        /// <inheritdoc/>
        public void Dispose()
        {
            if (state == null) return;
            try { dispose?.Invoke(state); }
            finally
            {
                if (instance != null && instance.Battle != null)
                {
                    if (subscribedUnits)
                    {
                        instance.Battle.UnitSpawned -= OnUnitSpawned;
                        instance.Battle.UnitRevived -= OnUnitSpawned;
                    }
                    if (burstStarted != null) instance.Battle.Resources.BurstStarted -= OnBurstStarted;
                    if (subscribedDamage) instance.Battle.DamageDealt -= OnDamageDealt;
                }
                subscribedUnits = false;
                subscribedDamage = false;
                instance = null;
                initialize = null;
                stacksChanged = null;
                tick = null;
                dispose = null;
                unitSpawned = null;
                burstStarted = null;
                damageDealt = null;
                state.Dispose();
                state = null;
            }
        }

        /// <summary>转发单位事件并隔离脚本异常。</summary>
        /// <param name="unit">出生或复活的单位。</param>
        private void OnUnitSpawned(BattleUnitState unit)
        {
            if (state == null || instance == null || instance.IsDisposed) return;
            EffectInstance current = instance;
            try { unitSpawned(state, unit); }
            catch (Exception exception) { FailCallback(current, exception); }
        }

        /// <summary>只转发已成功结算资源的大招，阵营和效果由脚本判断。</summary>
        /// <param name="unit">施放大招的单位。</param>
        private void OnBurstStarted(BattleUnitState unit)
        {
            if (state == null || instance == null || instance.IsDisposed) return;
            EffectInstance current = instance;
            try { burstStarted(state, unit); }
            catch (Exception exception) { FailCallback(current, exception); }
        }

        /// <summary>转发伤害事件并隔离脚本异常。</summary>
        /// <param name="damage">已完成的伤害事件。</param>
        private void OnDamageDealt(BattleDamageEvent damage)
        {
            if (damage.Amount <= 0 || state == null || instance == null || instance.IsDisposed) return;
            EffectInstance current = instance;
            try { damageDealt(state, damage.Attacker, damage.Target, (int)damage.Kind); }
            catch (Exception exception) { FailCallback(current, exception); }
        }

        /// <summary>事件回调异常时注销当前效果并释放其资源。</summary>
        /// <param name="failed">发生错误时的效果实例。</param>
        /// <param name="exception">Lua回调异常。</param>
        private void FailCallback(EffectInstance failed, Exception exception)
        {
            Debug.LogError($"[Effect] {failed.EffectId} Lua事件回调失败：{exception}");
            if (!failed.IsDisposed) failed.Host.Unregister(failed.EffectId);
        }
    }
}
