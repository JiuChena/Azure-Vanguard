using Core.Base.GAS;
using UnityEngine;

namespace Framework.Gameplay.Abilities.Configuration
{
    /// <summary>保存单位 HUD 的表现配置。</summary>
    [CreateAssetMenu(fileName = "HUDAbility", menuName = "Framework/Gameplay/Abilities/HUD")]
    public sealed class HUDAbilitySO : AbilityDefinitionSO
    {
        [SerializeField, Tooltip("屏幕投影前，相对单位位置的世界空间 Y 轴偏移（米）。不影响固定的 Boss 血条。")]
        private float hudHeight = 1.2f;

        public float HudHeight => hudHeight;

        /// <summary>创建使用当前配置的 HUD 能力运行时。</summary>
        public override AbilityRuntime CreateRuntime()
        {
            return new HUDAbilityRuntime(this);
        }
    }
}
