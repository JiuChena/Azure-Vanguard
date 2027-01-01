using Core.Base.HSM;

namespace Framework.Gameplay.Abilities.BetterHSM.Combat
{
    /// <summary>技能状态（Once 段，2026-10-27 用户口径——按行为表现有 clip 分配状态）：
    /// 行为表现有技能 clip 即 <c>Skill</c>（E 小技能）与 <c>EX</c>（Q 大招）单段资产，
    /// 本状态按感知层待放槽位播对应 clip；进入时足额支付配置能量并重设冷却。</summary>
    /// <typeparam name="TContext">所属单位的战斗状态上下文类型。</typeparam>
    public class CombatSkillState<TContext> : CombatSegmentState<TContext> where TContext : CombatStateContext
    {
        /// <summary>E 小技能 BE 行为键（与 UnitConfig 行为列表中的 clip 资产名对齐：BehaviorClips/Skill.asset）。</summary>
        public const string BehaviorKeyE = "Skill";

        /// <summary>Q 大招（EX）BE 行为键（BehaviorClips/EX.asset）。</summary>
        public const string BehaviorKeyQ = "EX";

        /// <inheritdoc/>
        protected override string Key => Context.PendingSkillSlot switch
        {
            SkillSlot.E => BehaviorKeyE,
            SkillSlot.Q => BehaviorKeyQ,
            _ => null,
        };

        /// <summary>施放结算成功后播放技能；过期意图被拒绝时不播技能并立即完成此状态。</summary>
        public override void OnEnter()
        {
            // 先结算（写 CastingSkillId/能量/CD），再播 clip——保证 clip t=0 的 EventSO 能读到当前技能
            bool accepted = Context.StartSkillCast(Context.PendingSkillSlot);
            if (!accepted) Context.PendingSkillSlot = SkillSlot.None;
            base.OnEnter();
            if (!accepted) Finish();
        }

        /// <summary>离开技能态：清除释放锁定（效果执行器只在该技能播放窗口读 CastingSkillId）。</summary>
        public override void OnExit()
        {
            base.OnExit();
            Context.StopCastingSkill();
            Context.ClearCombatTarget();
        }

        /// <summary>创建技能态（Once 单段）。</summary>
        public CombatSkillState() : base(false) { }
    }
}
