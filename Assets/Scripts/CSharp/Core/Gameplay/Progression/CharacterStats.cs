using System;
using System.Collections.Generic;
using System.Globalization;
using Framework.Gameplay.Abilities.Stat;
using Framework.Gameplay.Unit;
using UnityEngine;

namespace Framework.Gameplay.Progression
{
    /// <summary>
    /// 角色属性结算结果：战斗与养成 UI 的只读属性快照。
    /// </summary>
    public readonly struct CharacterStats
    {
        // 最大生命
        public readonly int MaxHp;

        // 攻击
        public readonly int Atk;

        // 防御
        public readonly int Def;

        // 暴击率（0~1 小数）
        public readonly float CritRate;

        // 暴击伤害加成倍率（暴击时在正常伤害上额外加成的比例，不含 1.0 基数）
        public readonly float CritDmg;

        // 充能效率（乘区系数，1.0 = 100%）：本次回能 = 回能基数 × 充能效率
        public readonly float EnergyRecharge;

        // 伤害加成（加法区，0 = 无加成）：最终伤害 ×（1 + 伤害加成）
        public readonly float DamageBonus;

        // 治疗加成（加法区，0 = 无加成）：治疗量 ×（1 + 治疗加成）；战斗框架接入后消费
        public readonly float HealBonus;

        public CharacterStats(int maxHp, int atk, int def, float critRate, float critDmg,
            float energyRecharge, float damageBonus, float healBonus = 0f)
        {
            MaxHp = maxHp;
            Atk = atk;
            Def = def;
            CritRate = critRate;
            CritDmg = critDmg;
            EnergyRecharge = energyRecharge;
            DamageBonus = damageBonus;
            HealBonus = healBonus;
        }
    }

    /// <summary>
    /// 武器属性贡献：由服务层从武器表解析后传入计算器的纯数据载荷（计算器不碰表）。
    /// 白值并入基数参与百分比乘区（原神式口径，2026-10-08 拍板）；
    /// 主属性作为加成键值对走与 bonus 节点相同的加法区。
    /// </summary>
    public readonly struct WeaponStatContribution
    {
        // 白值类型：atk / def / hp（WeaponRow.BaseStatTypes）；null/空 = 无武器
        public readonly string WhiteType;

        // 已按武器等级结算取整后的白值
        public readonly int WhiteValue;

        // 加成键列表（当前 = 主属性一条；词条为行为效果不进属性）
        public readonly string[] BonusKeys;

        // 与 BonusKeys 一一对应的加成值（已按武器等级结算）
        public readonly float[] BonusValues;

        public WeaponStatContribution(string whiteType, int whiteValue, string[] bonusKeys, float[] bonusValues)
        {
            WhiteType = whiteType;
            WhiteValue = whiteValue;
            BonusKeys = bonusKeys ?? Array.Empty<string>();
            BonusValues = bonusValues ?? Array.Empty<float>();
        }

        /// <summary>是否携带有效武器贡献。</summary>
        public bool HasWeapon => !string.IsNullOrEmpty(WhiteType) && WhiteValue > 0;
    }

    /// <summary>
    /// 装备属性贡献：由服务层从装备表解析后传入计算器的纯数据载荷（计算器不碰表）。
    /// 主 + 3 副词条 + 生效合奏加成依序摊平为键值对；平面键（atk/hp/def）并入基数参与
    /// 百分比乘区（同武器白值口径），百分比键走与 bonus 节点/武器主属性相同的加法区。
    /// </summary>
    public readonly struct TrinketStatContribution
    {
        // 属性键列表（主词条/副词条/合奏加成混排，平面与百分比键混合）
        public readonly string[] Keys;

        // 与 Keys 一一对应的加成值
        public readonly float[] Values;

        public TrinketStatContribution(string[] keys, float[] values)
        {
            Keys = keys ?? Array.Empty<string>();
            Values = values ?? Array.Empty<float>();
        }

        /// <summary>是否携带有效装备贡献。</summary>
        public bool HasTrinkets => Keys != null && Keys.Length > 0;
    }

    /// <summary>
    /// 角色属性计算器：纯函数结算，依赖全部经参数注入（不碰任何单例，可独立测试）。
    /// 公式：最终 = 向下取整((本级基础快照 + 武器白值 + 装备平面词条) × (1 + Σ同键百分比加成))；
    /// 比率属性从本级快照读取，突破、武器和装备加成继续交给 GAS 属性处理器。
    /// 结算拆三段（2026-10-20 stat 能力接入）：白值合成 <see cref="BuildWhiteBase"/>、加成收集
    /// <see cref="CollectBonusModifiers"/>（产出 StatModifier 条目）、组合 <see cref="ComputeStats"/>——
    /// 公式走 StatMath 单一真源，stat 链与本类结果必须逐值一致；老 <see cref="Calculate"/> 组合三段保持行为不变。
    /// </summary>
    public static class CharacterStatsCalculator
    {
        // 属性加成键约定值（武器/饰品词条与旧 UnlockNode 词表共用）
        private const string EffectKeyHpPct = "hp_pct";
        private const string EffectKeyAtkPct = "atk_pct";
        private const string EffectKeyDefPct = "def_pct";
        private const string EffectKeyCritRate = "crit_rate";
        private const string EffectKeyCritDmg = "crit_dmg";
        private const string EffectKeyEnergyRecharge = "energy_recharge";
        private const string EffectKeyDmgBonus = "dmg_bonus";
        private const string EffectKeyHealBonus = "heal_bonus";

        /// <summary>
        /// 结算角色属性。
        /// </summary>
        /// <param name="row">角色当前等级的基础属性快照。</param>
        /// <param name="weapon">武器属性贡献（默认无武器）。</param>
        /// <param name="trinkets">装备属性贡献（默认无装备）。</param>
        /// <param name="star">星级；v1 恒传 1（星级乘区未启用，抽卡接入后扩展）。</param>
        /// <param name="breakthroughBonuses">突破各阶加成表达式（如 atk:4%；按阶展开、允许重复；null = 无）。</param>
        /// <returns>属性结算结果。</returns>
        public static CharacterStats Calculate(CharacterBaseStatsRow row,
            WeaponStatContribution weapon = default, TrinketStatContribution trinkets = default, int star = 1,
            IReadOnlyList<string> breakthroughBonuses = null)
        {
            if (row == null) throw new ArgumentNullException(nameof(row));
            return ComputeStats(
                BuildWhiteBase(row, weapon, trinkets),
                CollectBonusModifiers(weapon, trinkets, breakthroughBonuses));
        }

        /// <summary>
        /// 白值合成出口：本级基础属性加武器白值及装备平面词条，比例基础值直接取成长快照。
        /// </summary>
        /// <param name="row">角色当前等级的基础属性快照。</param>
        /// <param name="weapon">已结算的武器贡献。</param>
        /// <param name="trinkets">已结算的饰品贡献。</param>
        /// <returns>交给 GAS 属性系统的基础值字典。</returns>
        public static Dictionary<StatType, float> BuildWhiteBase(CharacterBaseStatsRow row,
            WeaponStatContribution weapon, TrinketStatContribution trinkets)
        {
            if (row == null) throw new ArgumentNullException(nameof(row));

            // default 载荷不走构造函数、数组为 null（无装备/未穿时服务层返回 default），归一为空数组防 NRE
            string[] trinketKeys = trinkets.Keys ?? Array.Empty<string>();
            float[] trinketValues = trinkets.Values ?? Array.Empty<float>();

            // 装备平面词条（atk/hp/def）并入基数（同武器白值口径）
            double trinketHpFlat = 0.0, trinketAtkFlat = 0.0, trinketDefFlat = 0.0;
            for (int i = 0; i < trinketKeys.Length && i < trinketValues.Length; i++)
            {
                switch (trinketKeys[i])
                {
                    case WeaponRow.BaseStatTypes.Hp: trinketHpFlat += trinketValues[i]; break;
                    case WeaponRow.BaseStatTypes.Atk: trinketAtkFlat += trinketValues[i]; break;
                    case WeaponRow.BaseStatTypes.Def: trinketDefFlat += trinketValues[i]; break;
                }
            }

            // 武器白值与装备平面值直接并入本级基础值。
            bool hasWeapon = weapon.HasWeapon;
            double hpBase = row.Hp + (hasWeapon && weapon.WhiteType == WeaponRow.BaseStatTypes.Hp ? weapon.WhiteValue : 0) + trinketHpFlat;
            double atkBase = row.Atk + (hasWeapon && weapon.WhiteType == WeaponRow.BaseStatTypes.Atk ? weapon.WhiteValue : 0) + trinketAtkFlat;
            double defBase = row.Def + (hasWeapon && weapon.WhiteType == WeaponRow.BaseStatTypes.Def ? weapon.WhiteValue : 0) + trinketDefFlat;

            return new Dictionary<StatType, float>
            {
                [StatType.MaxHp] = (float)hpBase,
                [StatType.Atk] = (float)atkBase,
                [StatType.Def] = (float)defBase,
                [StatType.CritRate] = row.CritRate,
                [StatType.CritDmg] = row.CritDmg,
                [StatType.EnergyRecharge] = row.EnergyRecharge,
                [StatType.DamageBonus] = row.DamageBonus,
                [StatType.HealBonus] = row.HealBonus,
            };
        }

        /// <summary>
        /// 加成收集出口（stat 能力初始 modifier 源）：突破加成表达式（atk:4% 等）、武器主属性、
        /// 装备百分比词条依序产出条目；装备平面词条不在此列（并入白值段）。
        /// 全部条目为 PercentAdd/Flat，Mul 区战斗内词条接入后启用。
        /// </summary>
        public static List<StatModifier> CollectBonusModifiers(WeaponStatContribution weapon,
            TrinketStatContribution trinkets, IReadOnlyList<string> breakthroughBonuses = null)
        {
            var modifiers = new List<StatModifier>();

            // 突破加成：表达式直接解析；同一表达式出现几次加几次
            if (breakthroughBonuses != null)
            {
                for (int i = 0; i < breakthroughBonuses.Count; i++)
                {
                    if (!TryParseBonusSpec(breakthroughBonuses[i], out StatType type,
                            out StatModifier.ModifierType kind, out float value))
                    {
                        Debug.LogWarning($"未知突破加成表达式 '{breakthroughBonuses[i]}'，已跳过");
                        continue;
                    }
                    modifiers.Add(new StatModifier($"breakthrough_{i}", type, kind, value));
                }
            }

            // 武器主属性：同键表、同加法区
            string[] weaponBonusKeys = weapon.BonusKeys ?? Array.Empty<string>();
            float[] weaponBonusValues = weapon.BonusValues ?? Array.Empty<float>();
            for (int i = 0; i < weaponBonusKeys.Length && i < weaponBonusValues.Length; i++)
            {
                if (!MapEffectKey(weaponBonusKeys[i], out StatType type, out StatModifier.ModifierType kind))
                {
                    Debug.LogWarning($"未知属性加成键 '{weaponBonusKeys[i]}'（来源：武器主属性），已跳过");
                    continue;
                }
                modifiers.Add(new StatModifier("weapon_main", type, kind, weaponBonusValues[i]));
            }

            // 装备平面键并入白值段；比例键直接进入对应加成区。
            string[] trinketKeys = trinkets.Keys ?? Array.Empty<string>();
            float[] trinketValues = trinkets.Values ?? Array.Empty<float>();
            for (int i = 0; i < trinketKeys.Length && i < trinketValues.Length; i++)
            {
                if (trinketKeys[i] == WeaponRow.BaseStatTypes.Hp || trinketKeys[i] == WeaponRow.BaseStatTypes.Atk
                    || trinketKeys[i] == WeaponRow.BaseStatTypes.Def) continue;
                if (!MapEffectKey(trinketKeys[i], out StatType type, out StatModifier.ModifierType kind))
                {
                    Debug.LogWarning($"未知属性加成键 '{trinketKeys[i]}'（来源：装备词条），已跳过");
                    continue;
                }
                modifiers.Add(new StatModifier("trinkets", type, kind, trinketValues[i]));
            }
            return modifiers;
        }

        /// <summary>组合结算：白值 + 加成条目 → CharacterStats；公式走 StatMath 单一真源（与 stat 链共用）。</summary>
        private static CharacterStats ComputeStats(Dictionary<StatType, float> whiteBase, List<StatModifier> modifiers)
        {
            // 星级乘区恒为 1（v1 拍板：战斗恒传 star=1，乘区表随抽卡系统接入）
            // 结算 double 累积，整型三项向下取整（比率属性原样带出）
            return new CharacterStats(
                StatMath.FloorToInt(StatMath.Evaluate(whiteBase[StatType.MaxHp], modifiers, StatType.MaxHp)),
                StatMath.FloorToInt(StatMath.Evaluate(whiteBase[StatType.Atk], modifiers, StatType.Atk)),
                StatMath.FloorToInt(StatMath.Evaluate(whiteBase[StatType.Def], modifiers, StatType.Def)),
                (float)StatMath.Evaluate(whiteBase[StatType.CritRate], modifiers, StatType.CritRate),
                (float)StatMath.Evaluate(whiteBase[StatType.CritDmg], modifiers, StatType.CritDmg),
                (float)StatMath.Evaluate(whiteBase[StatType.EnergyRecharge], modifiers, StatType.EnergyRecharge),
                (float)StatMath.Evaluate(whiteBase[StatType.DamageBonus], modifiers, StatType.DamageBonus),
                (float)StatMath.Evaluate(whiteBase[StatType.HealBonus], modifiers, StatType.HealBonus));
        }

        /// <summary>解析突破加成表达式（key:value[%]；% = 百分比转小数）。</summary>
        /// <param name="spec">表达式，如 atk:4%、hp:5%、crit:5%。</param>
        /// <param name="type">目标属性。</param>
        /// <param name="kind">加成类型（PercentAdd/Flat）。</param>
        /// <param name="value">解析后的数值。</param>
        /// <returns>合法返回 true；格式/键非法返回 false。</returns>
        private static bool TryParseBonusSpec(string spec, out StatType type,
            out StatModifier.ModifierType kind, out float value)
        {
            type = default;
            kind = default;
            value = 0f;
            if (string.IsNullOrWhiteSpace(spec)) return false;

            int colon = spec.IndexOf(':');
            if (colon <= 0 || colon >= spec.Length - 1) return false;

            string key = spec.Substring(0, colon).Trim().ToLowerInvariant();
            string raw = spec.Substring(colon + 1).Trim();
            bool percent = raw.EndsWith("%");
            if (percent) raw = raw.Substring(0, raw.Length - 1).Trim();
            if (!float.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed)) return false;
            if (!MapEffectKey(key, out type, out kind)) return false;

            value = percent ? parsed / 100f : parsed;
            return true;
        }

        /// <summary>
        /// 养成加成键 → 属性条目映射：hp/atk/def 百分比走 PercentAdd 乘区；暴击/暴伤/充能/伤加/疗加
        /// 走 Flat 加法区，与成长快照的基础值相加。未知键返回 false 由调用方跳过。
        /// </summary>
        private static bool MapEffectKey(string effectKey, out StatType type, out StatModifier.ModifierType kind)
        {
            switch (effectKey)
            {
                case EffectKeyHpPct: type = StatType.MaxHp; kind = StatModifier.ModifierType.PercentAdd; return true;
                case EffectKeyAtkPct: type = StatType.Atk; kind = StatModifier.ModifierType.PercentAdd; return true;
                case EffectKeyDefPct: type = StatType.Def; kind = StatModifier.ModifierType.PercentAdd; return true;
                case EffectKeyCritRate: type = StatType.CritRate; kind = StatModifier.ModifierType.Flat; return true;
                case EffectKeyCritDmg: type = StatType.CritDmg; kind = StatModifier.ModifierType.Flat; return true;
                case EffectKeyEnergyRecharge: type = StatType.EnergyRecharge; kind = StatModifier.ModifierType.Flat; return true;
                case EffectKeyDmgBonus: type = StatType.DamageBonus; kind = StatModifier.ModifierType.Flat; return true;
                case EffectKeyHealBonus: type = StatType.HealBonus; kind = StatModifier.ModifierType.Flat; return true;
                // 突破表短键：atk/hp/def = 百分比；crit/critdmg/energy/dmg/heal = 加法区
                case "atk": type = StatType.Atk; kind = StatModifier.ModifierType.PercentAdd; return true;
                case "hp": type = StatType.MaxHp; kind = StatModifier.ModifierType.PercentAdd; return true;
                case "def": type = StatType.Def; kind = StatModifier.ModifierType.PercentAdd; return true;
                case "crit": type = StatType.CritRate; kind = StatModifier.ModifierType.Flat; return true;
                case "critdmg": type = StatType.CritDmg; kind = StatModifier.ModifierType.Flat; return true;
                case "energy": type = StatType.EnergyRecharge; kind = StatModifier.ModifierType.Flat; return true;
                case "dmg": type = StatType.DamageBonus; kind = StatModifier.ModifierType.Flat; return true;
                case "heal": type = StatType.HealBonus; kind = StatModifier.ModifierType.Flat; return true;
                default:
                    type = default;
                    kind = default;
                    return false;
            }
        }
    }
}
