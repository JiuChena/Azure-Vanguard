using System.Collections.Generic;

namespace Framework.Gameplay.Battle
{
    /// <summary>
    /// 波次编组：一个波次（waveId）的全部出怪行——一行 = 一个出怪点的排程，
    /// 同波多出怪点 = 多行同 waveId。关卡波次序列 = WaveGroup 列表（按 waveId 首次出现顺序）。
    /// </summary>
    public sealed class WaveGroup
    {
        /// <summary>波次 ID（WaveRow.waveId 列）。</summary>
        public string WaveId { get; }

        /// <summary>该波次的出怪行（波次表表序）。</summary>
        public IReadOnlyList<WaveRow> Rows { get; }

        /// <summary>
        /// 开始本波的条件（同波多行必须一致）：空 = 无条件（上一波出兵放完即开）；
        /// `clear` = 上一波敌人全部清空后才开。条件满足后才开始计时。
        /// </summary>
        public string StartCondition { get; }

        public WaveGroup(string waveId, IReadOnlyList<WaveRow> rows, string startCondition = "")
        {
            WaveId = waveId;
            Rows = rows;
            StartCondition = startCondition ?? string.Empty;
        }
    }
}
