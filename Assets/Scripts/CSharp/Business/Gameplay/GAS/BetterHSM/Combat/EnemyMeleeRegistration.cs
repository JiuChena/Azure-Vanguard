using Core.Base.GAS;

namespace Business.Gameplay.GAS.BetterHSM.Combat
{
    /// <summary>敌人沿用出生即移动的入口，使用公共战斗图处理天赋、技能与普攻。</summary>
    public static class EnemyMeleeRegistration
    {
        public static BetterHSMAbilityContext Create(AbilityOwnerContext ownerContext)
        {
            return CharacterCombatRegistration.BuildCombatGraph(ownerContext,
                new EnemyMeleeStateContext(ownerContext), true);
        }
    }
}
