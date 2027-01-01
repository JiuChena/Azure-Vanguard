using Core.Base.GAS;
using System.Collections.Generic;
using Framework.Gameplay.Battle;

namespace Framework.Gameplay.Abilities.Stat
{
    /// <summary>
    /// 属性公式单一真源：final = (base + ΣFlat) × (1 + ΣPercentAdd) × ∏(1 + Mul)。
    /// double 累积、容差取整口径与养成结算一致；StatRuntimeData 重算与养成计算器组合段共用本类，
    /// 两链结果必须逐值一致（验证脚本有对账断言），禁止单侧私改公式。
    /// </summary>
    public static class StatMath
    {
        /// <summary>
        /// 结算单属性的 final 值：按类型分桶汇总条目后依序结算三段。
        /// </summary>
        /// <param name="baseValue">该属性白值（base）。</param>
        /// <param name="modifiers">全部加成条目（内部按目标属性过滤）。</param>
        /// <param name="type">目标属性。</param>
        /// <returns>final 值（double 累积，未取整）。</returns>
        public static double Evaluate(double baseValue, IReadOnlyList<StatModifier> modifiers, StatType type)
        {
            double flat = 0.0, percentAdd = 0.0, mul = 1.0;
            if (modifiers != null)
            {
                for (int i = 0; i < modifiers.Count; i++)
                {
                    StatModifier mod = modifiers[i];
                    if (mod.Type != type) continue;
                    switch (mod.Kind)
                    {
                        case StatModifier.ModifierType.Flat: flat += mod.Value; break;
                        case StatModifier.ModifierType.PercentAdd: percentAdd += mod.Value; break;
                        case StatModifier.ModifierType.Mul: mul *= 1.0 + mod.Value; break;
                    }
                }
            }
            return (baseValue + flat) * (1.0 + percentAdd) * mul;
        }

        /// <summary>
        /// 浮点结算后向下取整：加微小容差抵消表示误差（如表值 1.15 在浮点中略小于真值），
        /// 避免策划口径的整数值因表示误差掉 1 点。
        /// </summary>
        public static int FloorToInt(double value)
        {
            return (int)System.Math.Floor(value + System.Math.Abs(value) * 1e-6 + 1e-4);
        }
    }

    /// <summary>将项目属性、加成公式和战斗快照接入通用属性集合。</summary>
    public sealed class StatRuntimeData : StatSet<StatType, StatModifier>
    {
        /// <summary>创建当前单位的独立属性集合。</summary>
        /// <param name="baseValues">单位初始白值。</param>
        public StatRuntimeData(IReadOnlyDictionary<StatType, float> baseValues) : base(baseValues) { }

        /// <inheritdoc/>
        protected override string GetSourceId(StatModifier mod) => mod.SourceId;

        /// <inheritdoc/>
        protected override float Evaluate(StatType type, float baseValue) =>
            (float)StatMath.Evaluate(baseValue, Modifiers, type);

        /// <summary>生成战斗快照，生命、攻击和防御按统一容差向下取整。</summary>
        /// <returns>当前属性快照。</returns>
        public BattleUnitStats GetBattleSnapshot()
        {
            return new BattleUnitStats(
                StatMath.FloorToInt(TryGetFinal(StatType.MaxHp, out float maxHp) ? maxHp : 0f),
                StatMath.FloorToInt(TryGetFinal(StatType.Atk, out float atk) ? atk : 0f),
                StatMath.FloorToInt(TryGetFinal(StatType.Def, out float def) ? def : 0f),
                TryGetFinal(StatType.CritRate, out float critRate) ? critRate : 0f,
                TryGetFinal(StatType.CritDmg, out float critDmg) ? critDmg : 0f,
                TryGetFinal(StatType.MoveSpeed, out float moveSpeed) ? moveSpeed : 0f,
                TryGetFinal(StatType.AtkInterval, out float atkInterval) ? atkInterval : 0f,
                TryGetFinal(StatType.Range, out float range) ? range : 0f);
        }
    }
}
