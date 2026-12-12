using Core.Gear;
using MessagePack;

namespace Framework.Gameplay.Unit
{
    /// <summary>效果命名参数，按效果、参数名与等级定位数值。</summary>
    [MessagePackObject]
    public sealed class EffectParameterRow : IConfigTableRow<string>
    {
        // 导出行主键，固定为 effectId.key.level。
        [Key("paramId")] public string ParamId;
        // 参数所属的效果编号。
        [Key("effectId")] public int EffectId;
        // 大小写敏感的参数名。
        [Key("key")] public string Key;
        // 参数等级；零表示所有等级共用。
        [Key("level")] public int Level;
        // 参数数值，保持配置中的精度与量纲。
        [Key("value")] public float Value;

        /// <summary>导出的参数行编号作为配置表主键。</summary>
        [IgnoreMember] public string PrimaryKey => ParamId;
    }
}
