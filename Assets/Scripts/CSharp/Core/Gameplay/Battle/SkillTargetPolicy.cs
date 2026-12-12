namespace Framework.Gameplay.Battle
{
    /// <summary>
    /// 技能目标策略（2026-11-05）：直接读取技能骨架 requiresTarget 判断是否需要单目标索敌。
    /// BE命中盒与效果内容分别处理实际命中和业务目标选择。
    /// </summary>
    public static class SkillTargetPolicy
    {
        /// <summary>
        /// 三态判定：表已就绪时给出 requires；表/行未就绪返回 false（调用方按“需要目标”保守处理）。
        /// </summary>
        public static bool TryRequiresTarget(int skillId, out bool requires)
        {
            requires = false;
            if (skillId <= 0) return false;
            if (!BattleDataModule.TryGetSkill(skillId, out var row)) return false;
            requires = row.RequiresTarget;
            return true;
        }

        /// <summary>该技能是否需要预先锁定一个单目标。</summary>
        public static bool RequiresTarget(int skillId)
        {
            return TryRequiresTarget(skillId, out bool requires) && requires;
        }

        /// <summary>施放者当前招式（技能态取 CastingSkillId，否则普攻）是否需要单目标。</summary>
        public static bool RequiresTargetFor(BattleUnitState caster)
        {
            if (caster == null) return false;
            int skillId = caster.CastingSkillId > 0 ? caster.CastingSkillId : caster.Stats.NormalAtkId;
            return RequiresTarget(skillId);
        }
    }
}
