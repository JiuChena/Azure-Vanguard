using Framework.Gameplay.Battle;
using UnityEngine;

namespace Framework.Gameplay.Abilities
{
    /// <summary>
    /// 角色表现配置，保存身份、行为片段及角色共用的表现资源绑定。
    /// </summary>
    [CreateAssetMenu(fileName = "CharacterUnitConfig", menuName = "Framework/Gameplay/Character Unit Config")]
    public sealed class CharacterUnitConfig : UnitConfig
    {
        // 站姿和蹲姿普攻共用的子弹预制体。
        [SerializeField, Tooltip("角色的普攻子弹预制体，引用根物体上的子弹组件。")]
        private CombatBullet normalAttackBulletPrefab;

        // 命中单位时结算的角色普攻效果。
        [SerializeField, Min(0), Tooltip("普攻子弹命中单位时触发的 EffectsTable ID，0 表示只播放子弹表现。")]
        private int normalAttackHitEffectId;

        // 返回 chooseSkill 函数的角色策略脚本，作为每个场内实例的决策入口。
        [SerializeField, Tooltip("Lua 技能释放策略。选择技能槽位，留空时角色只正常攻击。")]
        private TextAsset skillPolicy;

        /// <summary>角色可独立替换的 Lua 决策脚本。</summary>
        public TextAsset SkillPolicy => skillPolicy;

        /// <summary>获取角色的普攻子弹预制体。</summary>
        public CombatBullet NormalAttackBulletPrefab => normalAttackBulletPrefab;

        /// <summary>获取角色的普攻命中效果。</summary>
        public int NormalAttackHitEffectId => normalAttackHitEffectId;
    }
}
