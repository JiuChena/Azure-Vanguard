using Core.Base.GAS;
using System;
using Business.Gameplay.GAS.Stat;
using Business.Gameplay.Battle;
using Business.Gameplay.Unit;

namespace Business.Gameplay.GAS.Buff
{
    /// <summary>一个单位持有的一种效果及其资源所有权。</summary>
    public sealed class EffectInstance : EffectLifetime<EffectInstance>
    {
        // 仅业务效果容器可装配内容并结束实例，框架不向任意调用者开放写权限。
        internal IEffectContent<EffectInstance> RuntimeContent
        {
            get => Content;
            set => Content = value;
        }

        /// <summary>由所属容器结束效果并释放持有的资源。</summary>
        internal void EndLifetime() => Release();

        // 运行期唯一来源序号，避免重施加效果误撤资源。
        private static long nextIdentity;
        // 当前周期累计时间。
        internal float TickElapsed;

        public EffectRow Definition { get; }
        public BuffRuntimeData Host { get; private set; }
        public BattleUnitState Target => Host?.Unit;
        public BattleUnitState Source { get; private set; }
        public CombatService Battle => Host?.Battle;
        public int Level { get; }
        public int EffectId => Definition.EffectId;
        public string ResourceId { get; }
        public int Stacks { get; internal set; } = 1;
        public float RemainingTime { get; internal set; }
        /// <summary>持久效果已成功初始化并登记到单位效果容器。</summary>
        public bool IsRegistered { get; internal set; }

        /// <summary>建立独立实例与资源来源。</summary>
        /// <param name="host">所属容器。</param>
        /// <param name="definition">效果定义。</param>
        /// <param name="source">施加来源。</param>
        /// <param name="level">参数等级。</param>
        internal EffectInstance(BuffRuntimeData host, EffectRow definition, BattleUnitState source, int level)
        {
            Host = host;
            Definition = definition;
            Source = source;
            Level = Math.Max(1, level);
            ResourceId = $"effect_{++nextIdentity}_{definition.EffectId}";
            RemainingTime = definition.LifetimeType == "Timed" ? definition.Duration : -1f;
        }

        /// <summary>查询精确等级或固定参数，缺失立即报错。</summary>
        /// <param name="key">参数键。</param>
        /// <returns>配置值。</returns>
        public float Parameter(string key) => EffectDataLibrary.GetParameter(EffectId, key, Level);

        /// <summary>增加由实例统一撤销的属性修正。</summary>
        /// <param name="type">属性。</param>
        /// <param name="kind">运算类型。</param>
        /// <param name="value">修正值。</param>
        public void AddModifier(StatType type, StatModifier.ModifierType kind, float value)
        {
            if (IsDisposed) throw new ObjectDisposedException(nameof(EffectInstance));
            Host.StatData.AddModifier(new StatModifier(ResourceId, type, kind, value));
        }

        /// <inheritdoc/>
        protected override void OnReleased()
        {
            Host.StatData.RemoveBySource(ResourceId);
            Source = null;
            Host = null;
        }

        /// <summary>为清理异常提供具体效果编号。</summary>
        /// <returns>配置中的效果编号。</returns>
        public override string ToString() => EffectId.ToString();
    }
}
