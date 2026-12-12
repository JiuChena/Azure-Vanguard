using System;
using Framework.Gameplay.Abilities.Stat;
using UnityEngine;

namespace Framework.Gameplay.Battle
{
    /// <summary>统一治疗写入口，消费最终治疗加成并限制在最终最大生命内。</summary>
    public static class BattleHealing
    {
        /// <summary>结算一次治疗。</summary>
        /// <param name="source">治疗来源。</param>
        /// <param name="target">存活目标。</param>
        /// <param name="basicValue">内容组装的基础治疗量。</param>
        /// <param name="battle">可选的战斗事件出口。</param>
        /// <returns>实际恢复生命。</returns>
        public static int Apply(BattleUnitState source, BattleUnitState target, float basicValue, CombatService battle = null)
        {
            if (source == null || target == null || !target.IsAlive || target.Hp <= 0 || basicValue <= 0f) return 0;
            int maximum = StatMath.FloorToInt(target.GetStat(StatType.MaxHp));
            int before = target.Hp;
            int heal = Mathf.RoundToInt(basicValue * (1f + source.GetStat(StatType.HealBonus)));
            target.Hp = Math.Min(maximum, before + Math.Max(0, heal));
            int amount = target.Hp - before;
            if (amount > 0) battle?.RaiseHealingReceived(target, amount);
            return amount;
        }
    }
}
