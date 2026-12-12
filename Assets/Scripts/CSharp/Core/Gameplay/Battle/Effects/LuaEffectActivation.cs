using Framework.Gameplay.Abilities.Stat;
using Framework.Gameplay.Unit;
using XLua;

namespace Framework.Gameplay.Battle
{
    /// <summary>向Lua效果提供一次触发的单位、参数与注册入口。</summary>
    [LuaCallCSharp]
    public sealed class LuaEffectActivation
    {
        private readonly EffectActivationContext context; // 本次触发的战斗、来源、目标和等级。

        /// <summary>绑定一次效果触发上下文。</summary>
        /// <param name="context">由C#宿主构造的上下文。</param>
        public LuaEffectActivation(EffectActivationContext context) { this.context = context; }
        public BattleUnitState Source => context.Source;
        public BattleUnitState Target => context.Target ?? context.Source.TargetUnit;
        public int Count => context.Battle.Units.Count;
        public float Elapsed => context.Battle.Effects.Elapsed;
        public int Epoch => context.Battle.Effects.Epoch;
        /// <summary>按下标取战场单位。</summary>
        /// <param name="index">零基下标。</param>
        /// <returns>对应单位。</returns>
        public BattleUnitState UnitAt(int index) => context.Battle.Units[index];
        /// <summary>查询当前效果参数。</summary>
        /// <param name="key">参数名。</param>
        /// <returns>当前等级的参数。</returns>
        public float Parameter(string key) => EffectDataLibrary.GetParameter(context.EffectId, key, context.Level);
        /// <summary>向目标单位注册当前效果。</summary>
        /// <param name="unit">目标单位。</param>
        public void Apply(BattleUnitState unit) => context.Battle.Effects.GetOrCreate(unit).Register(context.EffectId, context.Source, context.Level);
        /// <summary>读取单位当前生命。</summary>
        /// <param name="unit">单位。</param><returns>当前生命。</returns>
        public static int Health(BattleUnitState unit) => unit.Hp;
        /// <summary>读取单位最大生命。</summary>
        /// <param name="unit">单位。</param><returns>最终最大生命。</returns>
        public static float MaxHealth(BattleUnitState unit) => unit.GetStat(StatType.MaxHp);
        /// <summary>检查单位是否存活。</summary>
        /// <param name="unit">可为空的单位。</param><returns>存活且生命大于零时返回真。</returns>
        public static bool Alive(BattleUnitState unit) => unit != null && unit.IsAlive && unit.Hp > 0;
        /// <summary>比较单位实例身份。</summary>
        /// <param name="first">首个单位。</param><param name="second">另一单位。</param><returns>引用相同时返回真。</returns>
        public static bool Same(BattleUnitState first, BattleUnitState second) => ReferenceEquals(first, second);
        /// <summary>比较单位阵营。</summary>
        /// <param name="first">首个单位。</param><param name="second">另一单位。</param><returns>同阵营时返回真。</returns>
        public static bool SameCamp(BattleUnitState first, BattleUnitState second) => first.Camp == second.Camp;
        /// <summary>计算两个单位的距离平方。</summary>
        /// <param name="first">首个单位。</param><param name="second">另一单位。</param><returns>距离平方。</returns>
        public static float DistanceSquared(BattleUnitState first, BattleUnitState second) => (first.Position - second.Position).sqrMagnitude;
    }
}
