using Core.Gear;
using MessagePack;

namespace Framework.Gameplay.Unit
{
    /// <summary>效果定义，声明运行实例的通用生命周期及内容标识。</summary>
    [MessagePackObject]
    public sealed class EffectRow : IConfigTableRow<int>
    {
        // 效果唯一编号，也是单位容器内的键。
        [Key("effectId")] public int EffectId;
        // 效果显示名称。
        [Key("name")] public string Name;
        // 效果内容标识，当前由 C# 提供对应实现。
        [Key("scriptKey")] public string ScriptKey;
        // 专属角色编号；为空时表示通用效果。
        [Key("ownerId")] public string OwnerId;
        // 生命周期类型：Instant、Timed 或 Permanent。
        [Key("lifetimeType")] public string LifetimeType;
        // 定时效果的总持续时长，单位秒。
        [Key("duration")] public float Duration;
        // 重复注册策略：Ignore、Refresh 或 StackAndRefresh。
        [Key("reapplyPolicy")] public string ReapplyPolicy;
        // 单位内同一效果实例的最大层数。
        [Key("maxStacks")] public int MaxStacks;
        // 内容回调间隔，单位秒；零表示无需定时回调。
        [Key("tickInterval")] public float TickInterval;
        // 是否在角色效果列表中展示。
        [Key("showInUI")] public bool ShowInUI;
        // 效果图标的资源地址。
        [Key("icon")] public string Icon;
        [Key("hudIcon")] public string HudIcon;
        // 效果说明文本。
        [Key("desc")] public string Desc;

        /// <summary>效果编号作为配置表主键。</summary>
        [IgnoreMember] public int PrimaryKey => EffectId;
    }
}
