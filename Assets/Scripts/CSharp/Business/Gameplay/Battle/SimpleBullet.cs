using Business.Gameplay.Unit;
using Core.Base.GAS;
using BehaviorEditor;
using Business.Gameplay.GAS;
using UnityEngine;
using UnityEngine.Scripting;

namespace Business.Gameplay.Battle
{
    /// <summary>
    /// 通用不可穿透子弹：沿用基类直线飞行与线段检测，首个命中即生成命中特效并回收；可命中层级与特效表由预制体 Inspector 配置。
    /// </summary>
    public class SimpleBullet : CombatBullet
    {
        /// <summary>供 Lua 时间事件按角色普攻配置发射一枪，弹丸数由命中效果指定。</summary>
        /// <param name="owner">触发普攻的角色物体。</param>
        /// <param name="ownerContext">发射者的能力上下文。</param>
        /// <param name="position">枪口的世界位置。</param>
        /// <param name="rotation">枪口的世界旋转。</param>
        /// <param name="scale">事件指定的缩放，单位缩放时使用预制体尺寸。</param>
        [Preserve]
        public static void FireNormalAttack(GameObject owner, AbilityOwnerContext ownerContext,
            Vector3 position, Quaternion rotation, Vector3 scale)
        {
            if (ownerContext == null
                || !ownerContext.TryGet(out BehaviorAbilityRuntimeData behavior)
                || behavior.UnitConfig == null
                || behavior.UnitConfig.NormalAttackBulletPrefab == null)
            {
                Debug.LogError("普攻发射失败，单位配置缺少普攻子弹预制体。", owner);
                return;
            }

            // 按枪口位姿直接出池，由已有子弹逻辑接管飞行和命中。
            UnitConfig config = behavior.UnitConfig;
            ownerContext.TryGet(out BattleUnitRuntimeData data);
            int effect = config.ShotEffect(data?.Unit);
            Spawn(config.NormalAttackBulletPrefab.gameObject, owner, ownerContext, position, rotation, scale,
                effect, config.NormalAttackHitSounds, config.NormalAttackHitVolume, PelletCount(effect));
        }

        // 每枪弹数为全等级共用参数。旧效果缺省单发，限制误填造成的出池数量。
        internal static int PelletCount(int effectId) =>
            EffectDataLibrary.TryGetParameter(effectId, "pelletCount", 0, out float count)
                ? Mathf.Clamp(Mathf.RoundToInt(count), 1, 32) : 1;

        /// <summary>
        /// 命中处理：先生成层级匹配的命中特效再立即回收；不可穿透，同帧后续命中由基类在回收后终止派发。
        /// </summary>
        /// <param name="hit">本次命中的物理结果。</param>
        protected override void OnBulletHit(RaycastHit hit)
        {
            SpawnHitFx(hit);
            Recycle();
        }
    }
}
