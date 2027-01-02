using Core.Base;
using MessagePack;

namespace Business.Gameplay.Battle
{
    /// <summary>攻防表每行对应一种护甲，每列为该护甲承受对应攻击的伤害倍率。</summary>
    [MessagePackObject]
    public sealed class BattleAttributeRow : IConfigTableRow<string>
    {
        [Key("armorAttribute")] public string ArmorAttribute;
        [Key("Normal")] public float Normal = 1f;
        [Key("Piercing")] public float Piercing = 1f;
        [Key("Special")] public float Special = 1f;
        [Key("Explosive")] public float Explosive = 1f;

        [IgnoreMember] public string PrimaryKey => ArmorAttribute;

        internal float Multiplier(string attack) => attack switch
        {
            "Normal" => Normal,
            "Piercing" => Piercing,
            "Special" => Special,
            "Explosive" => Explosive,
            _ => 1f
        };
    }
}
