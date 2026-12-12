using Core.Gear;
using MessagePack;

namespace Framework.Gameplay.Unit
{
    /// <summary>角色指定等级的基础属性，独立于装备、突破和战斗效果。</summary>
    [MessagePackObject]
    public sealed class CharacterBaseStatsRow : IConfigTableRow<int>
    {
        // 角色等级，固定范围为 1 至 80。
        [Key("level")] public int Level;
        // 本级基础生命，保留配置中的一位小数。
        [Key("hp")] public float Hp;
        // 本级基础攻击，保留配置中的一位小数。
        [Key("atk")] public float Atk;
        // 本级基础防御，保留配置中的一位小数。
        [Key("def")] public float Def;
        // 本级基础暴击率，比例小数。
        [Key("critRate")] public float CritRate;
        // 本级基础暴击伤害加成，不含正常伤害基数。
        [Key("critDmg")] public float CritDmg;
        // 本级基础充能效率，1 表示 100%。
        [Key("energyRecharge")] public float EnergyRecharge;
        // 本级基础伤害加成，比例小数。
        [Key("damageBonus")] public float DamageBonus;
        // 本级基础治疗加成，比例小数。
        [Key("healBonus")] public float HealBonus;

        /// <summary>本行的等级主键。</summary>
        [IgnoreMember] public int PrimaryKey => Level;

        /// <summary>检查基础属性是否可用于结算。</summary>
        /// <returns>等级和全部数值有效时返回 true。</returns>
        public bool IsValid()
        {
            // 拒绝缺字段、无穷和 NaN，不能把损坏快照当作有效基础值。
            return Level >= 1 && Level <= 80 && Hp > 0f && Atk >= 0f && Def >= 0f
                && CritRate >= 0f && CritDmg >= 0f && EnergyRecharge >= 0f
                && Finite(Hp) && Finite(Atk) && Finite(Def) && Finite(CritRate)
                && Finite(CritDmg) && Finite(EnergyRecharge) && Finite(DamageBonus) && Finite(HealBonus);
        }

        /// <summary>复制一份独立快照，避免保存对象持有或修改加载的配置行。</summary>
        /// <returns>与当前数值相同、引用独立的基础属性。</returns>
        public CharacterBaseStatsRow Copy()
        {
            return new CharacterBaseStatsRow
            {
                Level = Level, Hp = Hp, Atk = Atk, Def = Def, CritRate = CritRate,
                CritDmg = CritDmg, EnergyRecharge = EnergyRecharge, DamageBonus = DamageBonus, HealBonus = HealBonus
            };
        }

        /// <summary>判断单个配置值是否为有限数。</summary>
        /// <param name="value">待检查的配置值。</param>
        /// <returns>既不是 NaN 也不是无穷时返回 true。</returns>
        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
