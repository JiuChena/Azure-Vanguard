using Business.UI;
using Core.Base.GAS;
using Business.Gameplay.Battle;

namespace Business.Gameplay.GAS
{
    /// <summary>记录 HUD 与战斗单位的当前绑定。</summary>
    public sealed class HUDAbilityRuntimeData : IAbilityRuntimeData
    {
        private StatPanel _panel;
        private BattleUnitState _unit;

        /// <summary>在承载面板或战斗单位变更时解除旧绑定。</summary>
        /// <param name="panel">当前承载 HUD 的面板。</param>
        /// <param name="unit">当前 HUD 对应的单位。</param>
        internal void Bind(StatPanel panel, BattleUnitState unit)
        {
            if (_panel == panel && _unit == unit) return;

            Reset();
            _panel = panel;
            _unit = unit;
        }

        /// <summary>归还已绑定的 HUD 并清除引用。</summary>
        public void Reset()
        {
            if (_panel != null) _panel.RemoveUnit(_unit);
            _panel = null;
            _unit = null;
        }
    }
}
