using Core.Base;
using MessagePack;

namespace Business.Gameplay.Unit
{
    /// <summary>效果命名参数，按效果、参数名与等级定位数值。</summary>
    [MessagePackObject]
    public sealed class EffectParameterRow : IConfigTableRow<string>
    {
        // 导出行主键，固定为 effectId.key。
        [Key("paramId")] public string ParamId;
        // 参数所属的效果编号。
        [Key("effectId")] public int EffectId;
        // 大小写敏感的参数名。
        [Key("key")] public string Key;
        // 单值各级共用，多值用英文逗号分隔，从 1 级连续排列。
        [Key("values")] public string Values;

        /// <summary>导出的参数行编号作为配置表主键。</summary>
        [IgnoreMember] public string PrimaryKey => ParamId;
    }
}
