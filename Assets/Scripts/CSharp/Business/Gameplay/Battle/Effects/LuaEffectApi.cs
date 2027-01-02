using Core.Base.GAS;
using Business.Gameplay.GAS;
using Business.Gameplay.GAS.Buff;
using Business.Gameplay.GAS.Stat;
using XLua;

namespace Business.Gameplay.Battle
{
    /// <summary>向Lua内容提供战斗属性与效果资源的窄接口。</summary>
    [LuaCallCSharp]
    public static class LuaEffectApi
    {
        /// <summary>由行为 Lua 回调为施法者触发配置效果，目标由效果脚本选择。</summary>
        /// <param name="ownerContext">行为回调传入的施法者能力上下文。</param>
        /// <param name="effectId">效果表 ID。</param>
        public static void TriggerFromBehavior(AbilityOwnerContext ownerContext, int effectId)
        {
            // 通过 GAS 找到施法者和战斗，再交给统一效果服务执行。
            if (ownerContext == null
                || !ownerContext.TryGet(out BattleUnitRuntimeData source)
                || !ownerContext.TryGet(out BattleWorldRuntimeData world)) return;

            world.Controller?.Effects.Execute(effectId, source.Unit);
        }

        /// <summary>获取目标当前生命。</summary>
        public static int Health(EffectInstance instance) => instance.Target.Hp;

        /// <summary>读取目标最终属性。</summary>
        public static float Stat(EffectInstance instance, StatType type) => instance.Target.GetStat(type);

        /// <summary>读取实例的命名参数。</summary>
        public static float Parameter(EffectInstance instance, string key) => instance.Parameter(key);

        /// <summary>在效果判定中心播放施法者预制体上的地面表现，随效果释放。</summary>
        /// <param name="instance">持有该表现的持续效果实例。</param>
        /// <param name="node">施法者 GroundFX 下的直属子节点名。</param>
        /// <param name="center">效果脚本已确定的世界坐标。</param>
        /// <param name="radius">判定半径，单位为米。</param>
        public static void PlayGroundEffect(EffectInstance instance, string node, UnityEngine.Vector3 center, float radius)
            => instance.Battle.Views?.PlayGroundEffect(instance, node, center, radius);

        /// <summary>撤销当前实例的全部属性修正。</summary>
        public static void ClearModifiers(EffectInstance instance) => instance.Host.StatData.RemoveBySource(instance.ResourceId);

        /// <summary>登记当前实例拥有的属性修正。</summary>
        public static void AddModifier(EffectInstance instance, StatType type, StatModifier.ModifierType kind, float value)
            => instance.AddModifier(type, kind, value);

        /// <summary>读取当前叠层数量。</summary>
        public static int Stacks(EffectInstance instance) => instance.Stacks;

        /// <summary>提交攻击型伤害，由C#统一结算。</summary>
        public static void Damage(EffectInstance instance, float multiplier, float flatDamage, BattleDamageKind kind)
        {
            int pellets = kind == BattleDamageKind.NormalAttack ? SimpleBullet.PelletCount(instance.EffectId) : 1;
            BattleDamage.Apply(instance.Battle, new BattleDamageRequest(instance.Source, instance.Source,
                instance.Target, kind, multiplier, flatDamage), pellets);
        }

        /// <summary>提交Lua组织的基础治疗值。</summary>
        public static void Heal(EffectInstance instance, float value)
            => BattleHealing.Apply(instance.Source, instance.Target, value, instance.Battle);

        /// <summary>为当前目标注册另一个已准备的效果。</summary>
        public static void Register(EffectInstance instance, int effectId, int level)
            => instance.Host.Register(effectId, instance.Source, level);

        /// <summary>使用战斗随机源返回指定范围内的整数。</summary>
        public static int Random(EffectInstance instance, int exclusiveMax) => instance.Battle.Rng.Next(exclusiveMax);

        /// <summary>返回当前实例的效果等级。</summary>
        public static int Level(EffectInstance instance) => instance.Level;

        /// <summary>读取来源角色的天赋等级。</summary>
        public static int TalentLevel(EffectInstance instance)
            => instance.Source.Stats.TalentSkillLevel;

        /// <summary>返回战斗中单位的数量。</summary>
        public static int UnitCount(EffectInstance instance) => instance.Battle.Units.Count;

        /// <summary>按零基下标读取战斗单位。</summary>
        public static BattleUnitState UnitAt(EffectInstance instance, int index) => instance.Battle.Units[index];

        /// <summary>取得效果来源单位。</summary>
        public static BattleUnitState Source(EffectInstance instance) => instance.Source;

        /// <summary>取得效果目标单位。</summary>
        public static BattleUnitState Target(EffectInstance instance) => instance.Target;

        /// <summary>比较两个具体单位实例。</summary>
        public static bool SameUnit(BattleUnitState first, BattleUnitState second) => ReferenceEquals(first, second);

        /// <summary>取得单位存活状态。</summary>
        public static bool Alive(BattleUnitState unit) => unit != null && unit.IsAlive && unit.Hp > 0;

        /// <summary>比较两个单位的阵营。</summary>
        public static bool SameCamp(BattleUnitState first, BattleUnitState second) => first.Camp == second.Camp;

        /// <summary>在目标单位上附加当前效果。</summary>
        public static EffectInstance RegisterOn(EffectInstance instance, BattleUnitState unit)
            => instance.Battle.Effects.GetOrCreate(unit).Register(instance.EffectId, instance.Source, instance.Level);

        /// <summary>撤回仍由当前来源创建的同一子实例。</summary>
        public static void RemoveChild(EffectInstance instance, BattleUnitState unit, EffectInstance child)
        {
            if (instance.Battle.Effects.TryGet(unit, out BuffRuntimeData host)
                && host.TryGet(instance.EffectId, out EffectInstance current) && ReferenceEquals(current, child) && child.Source == instance.Source)
                host.Unregister(instance.EffectId);
        }

        /// <summary>检查子实例是否由当前来源持有。</summary>
        public static bool OwnedChild(EffectInstance instance, EffectInstance child)
            => child != null && !child.IsDisposed && child.Source == instance.Source;

        /// <summary>使用当前战斗随机源判断概率。</summary>
        public static bool Roll(EffectInstance instance, float chance) => instance.Battle.Rng.NextDouble() < chance;

        /// <summary>返回追奏事件类型对应的桥接整数。</summary>
        public static int FollowUpKind() => (int)BattleDamageKind.FollowUp;

        /// <summary>读取来源单位最终属性。</summary>
        public static float SourceStat(EffectInstance instance, StatType type) => instance.Source.GetStat(type);

        /// <summary>以持有者归属与来源属性提交数值型追奏。</summary>
        public static void FollowUp(EffectInstance instance, BattleUnitState target, float value)
            => BattleDamage.Apply(instance.Battle, new BattleDamageRequest(instance.Target, instance.Source, target,
                BattleDamageKind.FollowUp, baseValue: value, useDefense: false));
    }
}
