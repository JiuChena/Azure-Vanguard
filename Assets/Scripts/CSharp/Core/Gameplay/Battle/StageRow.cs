using Core.Gear;
using MessagePack;
using System.Globalization;

namespace Framework.Gameplay.Battle
{
    /// <summary>
    /// 关卡索引表行：对应 Assets/Module/Battle/Excel/StageTable.xlsx。
    /// 每行配置一个关卡的显示名、场景、波次表和评级阈值；表行顺序决定解锁顺序。
    /// 静态战斗参数（守点血量/点数经济/胜负策略）仍由 LevelConfig SO 配置；行主键 = id 列。
    /// </summary>
    [MessagePackObject]
    public sealed class StageRow : IConfigTableRow<string>
    {
        // 关卡 id（如 LV_0001），全表唯一；选关注入与日志定位键
        [Key("id")]
        public string Id;

        // 关卡显示名（选关条目主标题）
        [Key("name")]
        public string Name;

        // 该关卡波次所在的关卡波次表名（如 Wave_LV_0001；一关一张表，表内含 stageId 列）
        [Key("waveTable")]
        public string WaveTable;

        // Unity 构建列表中的战斗场景名。
        [Key("sceneName")]
        public string SceneName;

        // 从 S 到 C 依次排列的最低守点剩余血量百分比，以冒号分隔。
        [Key("rankThresholds")]
        public string RankThresholds;

        /// <summary>读取四个严格递减的正整数百分比；配置非法时不使用默认值。</summary>
        /// <param name="thresholds">按 S、A、B、C 排列的百分比；失败时为空。</param>
        /// <returns>格式及范围合法时返回 true。</returns>
        public bool TryGetRankThresholds(out int[] thresholds)
        {
            thresholds = null;
            string[] parts = RankThresholds?.Split(':');
            if (parts == null || parts.Length != 4) return false;

            var percentages = new int[parts.Length];
            int upperBound = 101;
            for (int index = 0; index < parts.Length; index++)
            {
                if (!int.TryParse(parts[index].Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int percent)
                    || percent <= 0 || percent >= upperBound) return false;
                percentages[index] = percent;
                upperBound = percent;
            }

            thresholds = percentages;
            return true;
        }

        /// <summary>表行主键。</summary>
        [IgnoreMember]
        public string PrimaryKey => Id;
    }
}
