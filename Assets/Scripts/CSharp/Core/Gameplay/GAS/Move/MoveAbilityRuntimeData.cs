using Core.Base.GAS;
using UnityEngine;

namespace Framework.Gameplay.Abilities
{
    /// <summary>保存 Move 能力向其他能力公开的运行时数据。</summary>
    public sealed class MoveAbilityRuntimeData : IAbilityRuntimeData
    {
        /// <summary>清空 Move 能力共享数据。</summary>
        public void Reset()
        {
        }
    }
}
