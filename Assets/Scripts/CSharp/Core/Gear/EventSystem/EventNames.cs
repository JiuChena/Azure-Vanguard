namespace Core.Gear
{
    /// <summary>
    /// 既有跨模块协议的公共名称。可热更新的业务事件由所属 C# 或 Lua 模块自行声明。
    /// 按使用域分区：Core 为框架基础能力事件，Gameplay 为玩法功能事件。
    /// </summary>
    public static class EventNames
    {
        #region Core

        // 更新控制状态（基础输入/控制链）。
        public const string UpdateControlCH = nameof(UpdateControlCH);
        // 场景异步加载进度（0~1）。
        public const string LoadSceneProgress = nameof(LoadSceneProgress);
        // 多源加载总进度（0~1，LoadProgressHub 加权汇聚后广播）。
        public const string PreloadProgressChanged = nameof(PreloadProgressChanged);
        // 玩家向通知请求（载荷 = 英文文案；通知面板消费，Core 层拒绝提示走此通道不依赖 UI）。
        public const string NoticeRequested = nameof(NoticeRequested);

        /// <summary>生成资源释放的无参事件名。</summary>
        /// <param name="resourceName">Addressables 地址或租约的完整资源键。</param>
        /// <returns>资源名或完整键追加 _ResReleased 后的事件名。</returns>
        public static string ResourceReleased(string resourceName) => resourceName + "_ResReleased";

        #endregion

        #region Gameplay

        // 玩家死亡。
        public const string PlayerDeath = nameof(PlayerDeath);
        // 敌人死亡。
        public const string EnemyDeath = nameof(EnemyDeath);
        // 血量变化。
        public const string HPChanged = nameof(HPChanged);
        // 能量变化。
        public const string EnergyChanged = nameof(EnergyChanged);
        // 天赋冷却变化。
        public const string TalentCDChanged = nameof(TalentCDChanged);
        // 爆发冷却变化。
        public const string BurstCDChanged = nameof(BurstCDChanged);
        // 背包数据更新。
        public const string BagUpdated = nameof(BagUpdated);
        // 装备数据更新（发放/穿脱，详情经装备仓库查询）。
        public const string TrinketUpdated = nameof(TrinketUpdated);
        // 获得新角色（详情经角色仓库查询）。
        public const string CharacterAcquired = nameof(CharacterAcquired);
        // 角色养成数据更新（等级/经验/突破/技能等级/节点解锁，详情经角色仓库查询）。
        public const string CharacterDataUpdated = nameof(CharacterDataUpdated);
        // 商店购买完成。
        public const string StorePurchased = nameof(StorePurchased);
        // 单位属性更新。
        public const string UnitStatsUpdated = nameof(UnitStatsUpdated);
        // 角色属性更新（兼容旧名，同 UnitStatsUpdated）。
        public const string CharacterStatsUpdated = UnitStatsUpdated;
        // 技能等级更新。
        public const string SkillLevelUpdated = nameof(SkillLevelUpdated);
        // 当前控制单位切换。
        public const string UnitSwitched = nameof(UnitSwitched);
        // 当前控制角色切换（兼容旧名，同 UnitSwitched）。
        public const string CharacterSwitched = UnitSwitched;
        // 单位死亡（携带单位 GameObject）。
        public const string UnitDeath = nameof(UnitDeath);
        // 战斗点数变化（载荷 = int 当前值）。
        public const string BattlePointChanged = nameof(BattlePointChanged);
        // 战斗波次推进（载荷 = int 1 基波号）。
        public const string BattleWaveChanged = nameof(BattleWaveChanged);
        // 战斗胜负判定（载荷 = int，BattleOutcome 枚举值；只发一次）。
        public const string BattleOutcomeDecided = nameof(BattleOutcomeDecided);
        // Buff 施加。
        public const string BuffApplied = nameof(BuffApplied);
        // Buff 移除。
        public const string BuffRemoved = nameof(BuffRemoved);
        // 任务接受（携带任务 ID）。
        public const string QuestAccepted = nameof(QuestAccepted);
        // 任务进度更新。
        public const string QuestProgressUpdated = nameof(QuestProgressUpdated);
        // 任务阶段推进（携带任务 ID）。
        public const string QuestStageAdvanced = nameof(QuestStageAdvanced);
        // 任务完成（携带任务 ID）。
        public const string QuestCompleted = nameof(QuestCompleted);
        // 对话开始。
        public const string DialogueStarted = nameof(DialogueStarted);
        // 对话结束。
        public const string DialogueEnded = nameof(DialogueEnded);
        // 进入区域（携带区域 ID）。
        public const string AreaEntered = nameof(AreaEntered);

        #endregion
    }

}
