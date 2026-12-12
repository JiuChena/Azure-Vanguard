using System;
using Framework.Gameplay.Player;
using Framework.Gameplay.Unit;

namespace Framework.Gameplay.Battle
{
    /// <summary>一次BE或命中事件触发的效果上下文。</summary>
    public readonly struct EffectActivationContext
    {
        // 本次触发的配置ID。
        public readonly int EffectId;
        // 战场实例。
        public readonly CombatService Battle;
        // 效果来源单位。
        public readonly BattleUnitState Source;
        // 显式命中目标，允许空。
        public readonly BattleUnitState Target;
        // 本次参数等级。
        public readonly int Level;

        /// <summary>创建效果触发上下文。</summary>
        /// <param name="effectId">效果ID。</param>
        /// <param name="battle">战场。</param>
        /// <param name="source">来源单位。</param>
        /// <param name="target">显式目标，空则按当前目标解析。</param>
        /// <param name="level">参数等级，零时按当前技能槽位读取。</param>
        public EffectActivationContext(int effectId, CombatService battle, BattleUnitState source, BattleUnitState target, int level = 0)
        {
            EffectId = effectId;
            Battle = battle;
            Source = source;
            Target = target;
            Level = level > 0 ? level : ResolveLevel(source);
        }

        /// <summary>读取当前施放槽位等级，普通命中按普攻等级。</summary>
        /// <param name="source">施放单位。</param>
        /// <returns>参数等级。</returns>
        private static int ResolveLevel(BattleUnitState source)
        {
            if (source == null || source.Camp == BattleCamp.Enemy
                || !CharacterWarehouseManager.Instance.TryGetEntry(source.UnitId, out CharacterEntry entry)) return 1;
            int id = source.CastingSkillId;
            if (id > 0 && id == source.Stats.SkillEId) return Math.Max(1, entry.skillLevelE);
            if (id > 0 && id == source.Stats.SkillQId) return Math.Max(1, entry.skillLevelQ);
            if (SkillDataLibrary.TryGetSkillRow(source.UnitId, CharacterSkillRow.SkillTypes.Talent, out CharacterSkillRow talent)
                && id == talent.SkillId) return Math.Max(1, entry.skillLevelTalent);
            return Math.Max(1, entry.skillLevelNormal);
        }
    }
}
