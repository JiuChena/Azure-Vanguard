using System;
using System.Collections.Generic;
using Business.Gameplay.GAS.Stat;
using UnityEngine;

namespace Business.Gameplay.Battle
{
    /// <summary>伤害来源类型（天赋追奏用 FollowUp 做递归保护）。</summary>
    public enum BattleDamageKind
    {
        NormalAttack,
        Skill,
        FollowUp,
        Other,
    }

    /// <summary>攻击属性与护甲属性相遇时的最终结算结果。</summary>
    public enum BattleAttributeResult
    {
        Neutral,
        Weak,
        Resist,
        Immune,
    }

    /// <summary>一次伤害请求：Attacker = 归属者（击杀/回能），StatSource = 属性来源（可与攻击者不同）。</summary>
    public readonly struct BattleDamageRequest
    {
        public readonly BattleUnitState Attacker;
        public readonly BattleUnitState StatSource;
        public readonly BattleUnitState Target;
        public readonly BattleDamageKind Kind;
        // 攻击型伤害参数（BaseValue > 0 时走数值型，忽略下面三项）
        public readonly float Rate;
        public readonly float AtkAdd;
        // 数值型伤害基础值（追奏）
        public readonly float BaseValue;
        // 是否减目标防御（攻击型 true；追奏 false）
        public readonly bool UseDefense;

        public BattleDamageRequest(BattleUnitState attacker, BattleUnitState statSource, BattleUnitState target,
            BattleDamageKind kind, float rate = 0f, float atkAdd = 0f, float baseValue = -1f, bool useDefense = true)
        {
            Attacker = attacker;
            StatSource = statSource ?? attacker;
            Target = target;
            Kind = kind;
            Rate = rate;
            AtkAdd = atkAdd;
            BaseValue = baseValue;
            UseDefense = useDefense;
        }
    }

    /// <summary>伤害结算事件（天赋/表现/HUD 监听）。</summary>
    public readonly struct BattleDamageEvent
    {
        public readonly BattleUnitState Attacker;
        public readonly BattleUnitState StatSource;
        public readonly BattleUnitState Target;
        public readonly int Amount;
        public readonly bool IsCrit;
        public readonly BattleDamageKind Kind;
        // HUD 按此结果决定是否显示克制标记。
        public readonly BattleAttributeResult AttributeResult;

        public BattleDamageEvent(BattleUnitState attacker, BattleUnitState statSource, BattleUnitState target,
            int amount, bool isCrit, BattleDamageKind kind, BattleAttributeResult attributeResult = BattleAttributeResult.Neutral)
        {
            Attacker = attacker;
            StatSource = statSource;
            Target = target;
            Amount = amount;
            IsCrit = isCrit;
            Kind = kind;
            AttributeResult = attributeResult;
        }
    }

    /// <summary>
    /// 统一伤害入口（2026-11-04）：唯一写目标 Hp 的伤害结算点。
    /// 攻击型 = atk×rate+atkAdd，减防御；数值型 = baseValue，不减防御；两者都吃伤害加成与暴击。
    /// 结算后写 LastHitBy（归属者）并广播 DamageDealt（天赋追奏监听）。
    /// </summary>
    public static class BattleDamage
    {
        /// <summary>结算一次伤害并返回实际伤害；目标无效或战斗未激活返回 0。</summary>
        public static int Apply(CombatService controller, in BattleDamageRequest request)
            => Apply(controller, request, 1);

        // 每枚弹丸独立暴击与命中，按整枪计算减防和属性后分摊，避免每枚重复扣除完整防御。
        internal static int Apply(CombatService controller, in BattleDamageRequest request, int pellets)
        {
            BattleUnitState target = request.Target;
            BattleUnitState source = request.StatSource ?? request.Attacker;
            BattleUnitState attacker = request.Attacker ?? source;
            if (target == null || !target.IsAlive || target.Hp <= 0 || source == null
                || controller == null || !controller.IsBattleActive) return 0;

            float damageBonus = source.GetStat(StatType.DamageBonus);
            int def = request.UseDefense ? StatMath.FloorToInt(target.GetStat(StatType.Def)) : 0;
            int amount;
            bool crit;
            if (request.BaseValue >= 0f)
            {
                amount = BattleMath.CalcNumericDamage(request.BaseValue, damageBonus,
                    source.GetStat(StatType.CritRate), source.GetStat(StatType.CritDmg), controller.Rng, out crit);
            }
            else
            {
                amount = BattleMath.CalcDamage(StatMath.FloorToInt(source.GetStat(StatType.Atk)), request.Rate, request.AtkAdd, def,
                    source.GetStat(StatType.CritRate), source.GetStat(StatType.CritDmg), controller.Rng, damageBonus, out crit);
            }

            // 在防御、增伤和暴击结算完后应用属性倍率。
            float multiplier = ResolveMultiplier(controller.AttributeRules, source.Stats.AttackAttribute, target.Stats.ArmorAttribute);
            BattleAttributeResult attribute = BattleAttributeResult.Neutral;
            if (multiplier == 0f)
            {
                controller.RaiseDamageDealt(new BattleDamageEvent(attacker, source, target, 0, false,
                    request.Kind, BattleAttributeResult.Immune));
                return 0;
            }
            if (multiplier != 1f)
            {
                attribute = multiplier > 1f ? BattleAttributeResult.Weak : BattleAttributeResult.Resist;
                double scaled = Math.Round(amount * (double)multiplier);
                amount = (int)Math.Min(int.MaxValue, Math.Max(1d, scaled));
            }

            if (pellets > 1) amount = Math.Max(1, (int)Math.Round((double)amount / pellets));

            // 免疫不扣血，也不改变最近一次伤害的归属。
            target.Hp = Math.Max(0, target.Hp - amount);
            target.LastDamageSource = attacker;
            controller.RaiseDamageDealt(new BattleDamageEvent(attacker, source, target, amount, crit, request.Kind, attribute));
            return amount;
        }

        /// <summary>查找攻击与护甲组合的倍率，空属性及未匹配组合使用 1。</summary>
        /// <param name="rules">当前关卡的有序规则。</param>
        /// <param name="attack">攻击属性 ID。</param>
        /// <param name="armor">护甲属性 ID。</param>
        /// <returns>首个有效关卡覆盖值，否则取全局攻防表。</returns>
        private static float ResolveMultiplier(IReadOnlyList<BattleAttributeRule> rules, string attack, string armor)
        {
            if (string.IsNullOrEmpty(attack) || string.IsNullOrEmpty(armor)) return 1f;
            int count = rules?.Count ?? 0;
            for (int i = 0; i < count; i++)
            {
                BattleAttributeRule rule = rules[i];
                if (rule.attackAttribute == attack && rule.armorAttribute == armor &&
                    rule.multiplier >= 0f && !float.IsInfinity(rule.multiplier)) return rule.multiplier;
            }
            return BattleDataModule.AttributeMultiplier(attack, armor);
        }
    }
}
