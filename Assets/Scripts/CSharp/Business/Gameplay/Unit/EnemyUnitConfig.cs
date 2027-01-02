using UnityEngine;

namespace Business.Gameplay.Unit
{
    /// <summary>
    /// 敌人单位配置：UnitConfig 基类 + 敌人行为资产（敌人无养成/突破，不引用数据表）。
    /// 与角色共享技能策略、行为资产和弹道配置。数值走 EnemyTable。
    /// </summary>
    [CreateAssetMenu(fileName = "EnemyUnitConfig", menuName = "Framework/Gameplay/Enemy Unit Config")]
    public sealed class EnemyUnitConfig : UnitConfig
    {
        [SerializeField, Tooltip("小技能子弹的命中效果，留空沿用普攻。")]
        private int skillHitEffectId;
        [SerializeField, Tooltip("大招子弹的命中效果，留空沿用普攻。")]
        private int burstHitEffectId;

        internal override int ShotEffect(Battle.BattleUnitState unit)
        {
            if (unit != null && unit.CastingSkillId > 0)
            {
                if (unit.CastingSkillId == unit.Stats.SkillEId && skillHitEffectId > 0) return skillHitEffectId;
                if (unit.CastingSkillId == unit.Stats.SkillQId && burstHitEffectId > 0) return burstHitEffectId;
            }
            return base.ShotEffect(unit);
        }
    }
}
