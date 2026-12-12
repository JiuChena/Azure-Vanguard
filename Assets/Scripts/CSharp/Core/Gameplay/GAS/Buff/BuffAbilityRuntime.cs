using Framework.Gameplay.Battle;

namespace Framework.Gameplay.Abilities.Buff
{
    /// <summary>把模拟侧单位效果容器暴露给GAS，效果不在渲染帧重复计时。</summary>
    public sealed class BuffAbilityRuntime : AbilityRuntime
    {
        // 已注册的单位容器；所有权归战斗服务。
        private BuffRuntimeData data;

        /// <summary>依赖就绪后绑定单位唯一容器。</summary>
        /// <param name="deltaTime">渲染帧时间，不用于效果计时。</param>
        public override void AbilityUpdate(float deltaTime)
        {
            if (!OwnerContext.TryGet(AbilityRuntimeDataType.BattleUnit, out BattleUnitRuntimeData unit)
                || !OwnerContext.TryGet(AbilityRuntimeDataType.BattleWorld, out BattleWorldRuntimeData world)) return;
            if (data == null)
            {
                data = world.Controller.Effects.GetOrCreate(unit.Unit);
                OwnerContext.Register(AbilityRuntimeDataType.Buff, data);
            }
        }

        public override void AbilityOnDisable()
        {
            if (data != null) OwnerContext.Unregister(AbilityRuntimeDataType.Buff, data);
            data = null;
        }

        /// <summary>解除GAS借用引用，生命周期由战斗容器负责。</summary>
        public override void AbilityDispose()
        {
            AbilityOnDisable();
            base.AbilityDispose();
        }
    }
}
