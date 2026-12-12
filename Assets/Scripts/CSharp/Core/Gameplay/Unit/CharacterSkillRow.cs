using Core.Gear;
using MessagePack;

namespace Framework.Gameplay.Unit
{
    /// <summary>技能骨架配置，提供冷却、能量、索敌与展示元数据。</summary>
    [MessagePackObject]
    public sealed class CharacterSkillRow : IConfigTableRow<int>
    {
        /// <summary>技能槽位的配置取值。</summary>
        public static class SkillTypes
        {
            // 普通攻击槽位。
            public const string Normal = "normal";
            // 被动天赋槽位。
            public const string Talent = "talent";
            // 小技能槽位。
            public const string E = "e";
            // 爆发技能槽位。
            public const string Burst = "burst";
        }

        // 技能唯一编号。
        [Key("skillId")] public int SkillId;
        // 技能显示名称。
        [Key("name")] public string Name;
        // 技能槽位类型，取值见 SkillTypes。
        [Key("type")] public string Type;
        // 技能等级上限；天赋为一，零级表示未解锁。
        [Key("maxLevel")] public int MaxLevel;
        // 冷却时长，单位秒。
        [Key("cooldown")] public float Cooldown;
        // 单次施放消耗的能量。
        [Key("energyCost")] public int EnergyCost;
        // 普攻命中或技能施放时获得的基础能量。
        [Key("energyGain")] public int EnergyGain;
        // 是否需要在施放前锁定单一目标。
        [Key("requiresTarget")] public bool RequiresTarget;
        // 描述模板，通过 effect 或 skill 引用具体数值。
        [Key("desc")] public string Desc;
        // 技能图标的资源地址。
        [Key("icon")] public string Icon;

        /// <summary>技能编号作为配置表主键。</summary>
        [IgnoreMember] public int PrimaryKey => SkillId;
    }
}
