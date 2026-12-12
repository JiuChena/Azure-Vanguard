using Framework.Gameplay.Abilities.Buff;
using Framework.Gameplay.Abilities.Configuration;
using Framework.Gameplay.Battle;

namespace Framework.Gameplay.Abilities
{
    /// <summary>驱动单位血条和状态图标的显示。</summary>
    public sealed class HUDAbilityRuntime : AbilityRuntime
    {
        private readonly HUDAbilitySO _configuration;
        private HUDAbilityRuntimeData _runtimeData;
        private const AbilityRuntimeDataType RuntimeDataType = AbilityRuntimeDataType.HUD;

        /// <summary>保存单位 HUD 的配置引用。</summary>
        /// <param name="configuration">HUD 能力配置资产。</param>
        public HUDAbilityRuntime(HUDAbilitySO configuration)
        {
            _configuration = configuration;
        }

        /// <summary>注册当前单位的 HUD 绑定数据。</summary>
        /// <param name="ownerContext">当前单位的能力拥有者上下文。</param>
        public override void AbilityInit(AbilityOwnerContext ownerContext)
        {
            base.AbilityInit(ownerContext);
            if (ownerContext == null || ownerContext.Owner == null) return;

            _runtimeData = new HUDAbilityRuntimeData();
            OwnerContext.Register(RuntimeDataType, _runtimeData);
        }

        /// <summary>在普通帧移动与效果容器注册之后刷新 HUD。</summary>
        /// <param name="deltaTime">当前帧时长，不用于效果计时。</param>
        public override void AbilityLateUpdate(float deltaTime)
        {
            if (_runtimeData == null) return;

            StatPanel panel = StatPanel.Current;
            if (panel == null
                || !OwnerContext.TryGet(AbilityRuntimeDataType.BattleUnit, out BattleUnitRuntimeData unit)
                || !OwnerContext.TryGet(AbilityRuntimeDataType.Buff, out BuffRuntimeData effects))
            {
                _runtimeData.Reset();
                return;
            }

            _runtimeData.Bind(panel, unit.Unit);
            panel.UpdateUnit(unit.Unit, OwnerContext.Transform, effects, _configuration.HudHeight);
        }

        /// <summary>禁用时回收单位的 HUD。</summary>
        public override void AbilityOnDisable()
        {
            _runtimeData?.Reset();
        }

        /// <summary>回收 HUD 并注销绑定数据。</summary>
        public override void AbilityDispose()
        {
            AbilityOnDisable();
            OwnerContext?.Unregister(RuntimeDataType, _runtimeData);
            _runtimeData = null;
            base.AbilityDispose();
        }
    }
}
