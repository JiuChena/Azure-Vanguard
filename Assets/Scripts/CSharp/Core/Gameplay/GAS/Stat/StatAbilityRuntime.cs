using Framework.Gameplay.Battle;

namespace Framework.Gameplay.Abilities.Stat
{
    /// <summary>把单位模拟侧唯一属性数据暴露给GAS能力。</summary>
    public sealed class StatAbilityRuntime : AbilityRuntime
    {
        // 已借用的单位属性数据。
        private StatRuntimeData data;

        /// <summary>保留既有SO装配入口。</summary>
        /// <param name="configuration">装配SO。</param>
        public StatAbilityRuntime(StatAbilitySO configuration) { }

        /// <summary>单位就绪后注册同一份属性数据，不另外创建面板副本。</summary>
        /// <param name="deltaTime">渲染帧时间。</param>
        public override void AbilityUpdate(float deltaTime)
        {
            if (data != null || !OwnerContext.TryGet(AbilityRuntimeDataType.BattleUnit, out BattleUnitRuntimeData unit)) return;
            data = unit.Unit.StatData;
            OwnerContext.Register(AbilityRuntimeDataType.Stat, data);
        }

        /// <summary>解除GAS借用的引用。</summary>
        public override void AbilityDispose()
        {
            if (data != null) OwnerContext.Unregister(AbilityRuntimeDataType.Stat, data);
            data = null;
            base.AbilityDispose();
        }
    }
}
