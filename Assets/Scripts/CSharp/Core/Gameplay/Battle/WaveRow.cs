using Core.Gear;
using System.Collections.Generic;
using MessagePack;

namespace Framework.Gameplay.Battle
{
    /// <summary>
    /// 波次配置表行：对应 Assets/Module/Battle/Excel/WaveTables.xlsx 的关卡波次表（一页签=一关，如 Wave_LV_0001）。
    /// 一行 = 一个关卡内一个出怪点的完整时间点排程；同波次多出怪点 = 多行（同 stageId + 同 waveId）。
    /// 波次推进顺序 = 过滤当前 stageId 后，waveId 在表中首次出现的顺序；行主键 = id 列。
    /// timeNode 格式：`30[EN_Solider_AR_0001@1:2,EN0002@1:5]` = 本波第 30 秒依次创建 2 个 1 级
    /// EN_Solider_AR_0001、5 个 1 级 EN0002；一格可写多个时间点，分号分隔（全/半角均可）：
    /// `5[...]；10[...]；15[...]`。
    /// 敌人 id 带等级后缀 `EN_Solider_AR_0001@10`（制表约定：1 级也显式写 `@1`；解析仍兼容省略，缺省 1 级；
    /// 等级成长 = EnemyRow 1 级基准 × CharacterLevelTable.multiplier）。
    /// startCondition = 开始本行所属波次的条件（同一波多行必须一致）：空 = 无条件（上一波出兵放完即开）；
    /// `clear` = 上一波敌人全部清空后才开。条件满足后才开始计时，timeNode 的时刻从此刻起算。
    /// （创建间隔在 CombatBattleConfig 配置，表只定时刻/数量/等级）。
    /// </summary>
    [MessagePackObject]
    public sealed class WaveRow : IConfigTableRow<string>
    {
        // 行主键（如 WT0001），全表唯一；波次本身由 waveId 标识
        [Key("id")]
        public string Id;

        // 所属关卡 id（StageTable.id）；同波次表内多关卡靠本列区分，读取时按当前关卡过滤
        [Key("stageId")]
        public string StageId;

        // 波次 id（如 W0001）；同关卡同波次多出怪点行同值
        [Key("waveId")]
        public string WaveId;

        // 出怪点 id；CombatSceneBindings 场景绑定（pointId → Transform）
        [Key("enemyCreatePointId")]
        public string EnemyCreatePointId;

        // 行进路线 id；CombatBattleConfig.Routes 按 routeId 绑定路点序列（敌人沿折线依次走，走完转守点）；
        // 空 = 无路线，意图策略兜底直奔守点
        [Key("routeId")]
        public string RouteId;

        // 本行完整时间点排程（一格可多条，分号分隔；格式见类摘要）
        [Key("timeNode")]
        public string TimeNode;

        // 开始本行所属波次的条件（同波多行必须一致）：空 = 无条件；clear = 上一波全清
        [Key("startCondition")]
        public string StartCondition;

        private List<WaveSpawnEntry> timePoints;

        /// <summary>本行时间点排程（懒解析 timeNode；空行返回空列表）。</summary>
        [IgnoreMember]
        public IReadOnlyList<WaveSpawnEntry> TimePoints => timePoints ??= ParseTimePoints();

        private List<WaveSpawnEntry> ParseTimePoints()
        {
            var points = new List<WaveSpawnEntry>();
            if (string.IsNullOrWhiteSpace(TimeNode)) return points;
            points.AddRange(WaveSpawnEntry.ParseCell(TimeNode, $"wave={WaveId}, row={Id}"));
            return points;
        }

        /// <summary>表行主键。</summary>
        [IgnoreMember]
        public string PrimaryKey => Id;
    }
}
