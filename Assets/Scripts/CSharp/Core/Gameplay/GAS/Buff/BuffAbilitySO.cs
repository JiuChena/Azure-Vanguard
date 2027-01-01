using Core.Base.GAS;
using UnityEngine;

namespace Framework.Gameplay.Abilities.Buff
{
    /// <summary>装配单位效果能力。</summary>
    [CreateAssetMenu(fileName = "BuffAbility", menuName = "Framework/Gameplay/Abilities/Effects")]
    public sealed class BuffAbilitySO : AbilityDefinitionSO
    {
        /// <summary>创建借用模拟效果容器的能力。</summary>
        /// <returns>能力运行时。</returns>
        public override AbilityRuntime CreateRuntime() => new BuffAbilityRuntime();
    }
}
