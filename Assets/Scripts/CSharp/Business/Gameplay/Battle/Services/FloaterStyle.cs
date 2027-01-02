using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace Business.Gameplay.Battle
{
    internal enum FloaterStyleId { Damage, Critical, Heal, Shield, Weak, Resist, Block, Immune, Miss }

    /// <summary>跳字主内容边界上用于对齐附加图标的参考点。</summary>
    internal enum FloaterAnchor { BottomRight, TopLeft, TopRight, BottomLeft, Center }

    /// <summary>一种战斗跳字的外观配置。</summary>
    [Serializable]
    internal struct FloaterStyle
    {
        internal const string CriticalPlate = "Crit";

        // 兼容旧预制体中被清空或误配的底板，保留原有尺寸和定位。
        internal void NormalizeDamageIcon()
        {
            if (Id != FloaterStyleId.Damage && Id != FloaterStyleId.Critical) return;
            IconSprite = null;
            LegacyIcon = Id == FloaterStyleId.Critical ? CriticalPlate : string.Empty;
        }

        // 运行时查找样式的类型。
        [Tooltip("这组设置适用的跳字类型")]
        public FloaterStyleId Id;

        // 整个跳字网格在弹出动画中的缩放范围。
        [Tooltip("整个跳字的最小缩放倍率，1 为原始排版尺寸")]
        public float MinScale;
        [Tooltip("整个跳字弹出到峰值时的缩放倍率")]
        public float MaxScale;

        // 区分明确保存的零间距与没有间距字段的旧配置。
        [HideInInspector]
        public bool OverrideDigitSpacing;
        // 从设置窗口填写的额外字间距，随整条跳字缩放。
        [HideInInspector]
        public float DigitSpacing;

        // 未单独设置的伤害类型继续读取运行时默认值。
        internal float EffectiveDigitSpacing => OverrideDigitSpacing ? DigitSpacing
            : (Id == FloaterStyleId.Damage || Id == FloaterStyleId.Critical ? CombatFloaterService.DamageDigitSpacing : 0f);

        // 同一张图集内的附加图标及它的尺寸和定位。
        [Tooltip("拖入 Floater 图集中的 Sprite，留空时隐藏")]
        public Sprite IconSprite;
        // 兼容按名称保存的旧样式和无显式样式时的暴击默认图标。
        [HideInInspector, FormerlySerializedAs("Icon")]
        public string LegacyIcon;
        internal bool HasIcon => IconSprite != null || !string.IsNullOrEmpty(LegacyIcon);
        [Tooltip("附加图标缩放前的高度，单位为 Canvas UI 单位")]
        public float IconHeight;
        [Tooltip("附加图标轴心对齐的主内容参考点")]
        public FloaterAnchor Anchor;
        [Tooltip("附加图标轴心的偏移，单位为 Canvas UI 单位，X 向右、Y 向上")]
        public Vector2 Offset;

        // 无效数值在编辑器中阻止保存，运行时使用默认配置。
        internal bool IsValid => MinScale > 0f && MaxScale >= MinScale && !float.IsInfinity(MaxScale)
            && (!OverrideDigitSpacing || (!float.IsNaN(DigitSpacing) && !float.IsInfinity(DigitSpacing)))
            && (!HasIcon || (IconHeight > 0f && !float.IsInfinity(IconHeight)
                && !float.IsNaN(Offset.x) && !float.IsNaN(Offset.y)
                && !float.IsInfinity(Offset.x) && !float.IsInfinity(Offset.y)));

        /// <summary>为未配置的类型提供原有战斗表现对应的默认值。</summary>
        /// <param name="id">跳字类型。</param>
        /// <returns>该类型的默认外观设置。</returns>
        internal static FloaterStyle DefaultFor(FloaterStyleId id) => new FloaterStyle
        {
            Id = id,
            MinScale = 1f,
            MaxScale = id == FloaterStyleId.Critical ? 1.45f : 1.16f,
            LegacyIcon = id == FloaterStyleId.Critical ? CriticalPlate : string.Empty,
            IconHeight = 60f,
            Anchor = FloaterAnchor.BottomRight
        };
    }
}
