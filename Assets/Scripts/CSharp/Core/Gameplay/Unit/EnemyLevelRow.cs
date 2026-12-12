using Core.Gear;
using MessagePack;

namespace Framework.Gameplay.Unit
{
    /// <summary>敌人独立的等级倍率配置。</summary>
    [MessagePackObject]
    public sealed class EnemyLevelRow : IConfigTableRow<int>
    {
        // 敌人等级，范围由本表行决定。
        [Key("level")] public int Level;

        // 生命、攻击、防御相对一级基础值的倍率。
        [Key("multiplier")] public float Multiplier;

        /// <summary>敌人等级主键。</summary>
        [IgnoreMember] public int PrimaryKey => Level;
    }
}
