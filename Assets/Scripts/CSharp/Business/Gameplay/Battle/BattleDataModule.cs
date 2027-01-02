using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Core.Base;
using Business.Gameplay.Player;
using Business.Gameplay.Progression;
using Business.Gameplay.Unit;
using UnityEngine;

namespace Business.Gameplay.Battle
{
    /// <summary>
    /// 战斗数据模块（①数据层→③模拟层的唯一出接口，static 门面，同 SkillDataLibrary 惯例）。
    /// 四域：加载（EnsureLoadedAsync，幂等并发共享）、预热（PreloadAsync，进战斗一次性装配）、
    /// 查询（战斗中纯同步 O(1) 字典直查，零 async 零表 IO）、失效（Clear，缓存生命周期 = 一场战斗）。
    /// 缓存键：角色 = unitId，敌人 = id@等级（EnemyCacheKey，如 EN_Solider_AR_0001@1，1 级也带后缀）；两源装配到同一形状。
    /// 常驻表经 ConfigLoader.LoadTableAsync（进程级缓存，与养成域/技能域共享，无二次 IO）；
    /// 章波次表经 LoadRowsAsync 按需读行列表（不进缓存），随战斗 Clear 释放。
    /// </summary>
    public static class BattleDataModule
    {
        // 移动/攻击朝向默认转速（2026-11-05：rotateSpeed 已移出 Character/Enemy 表，沿用现有攻击转向链路）
        private const float DefaultMoveRotateSpeed = 360f;

        // 角色表缓存（装配角色战斗字段用；与养成域共享 ConfigLoader 缓存）
        private static DataTable<CharacterRow, string> characterTable;

        // 敌人表缓存
        private static DataTable<EnemyRow, string> enemyTable;

        // 敌人独立等级倍率表，与角色逐级基础属性表无关。
        private static DataTable<EnemyLevelRow, int> levelTable;

        // 按护甲主键查攻防乘区，关卡可单独覆盖某一格。
        private static DataTable<BattleAttributeRow, string> attributeTable;

        // 当前战斗波次表行列表（LoadRowsAsync 按需读取，不进 ConfigLoader 缓存；Clear 释放）
        private static IReadOnlyList<WaveRow> waveRows;

        // 加载任务（并发调用共享同一次加载）
        private static Task<bool> loadTask;

        // 单位数值缓存：unitId（CHxxxx）与 enemyId（ENxxxx）统一键
        private static readonly Dictionary<string, BattleUnitStats> statsCache = new Dictionary<string, BattleUnitStats>();

        // 关卡波次编组缓存：stageId → 按 waveId 首次出现顺序的波次编组
        private static readonly Dictionary<string, List<WaveGroup>> waveCache = new Dictionary<string, List<WaveGroup>>();

        /// <summary>
        /// 加载域：确保战斗相关表全部就位（幂等，并发调用共享同一次加载）；
        /// 任一表失败时保持未加载状态，下次调用重试。命中 ConfigLoader 缓存时近似零开销。
        /// </summary>
        public static async Task<bool> EnsureLoadedAsync()
        {
            loadTask ??= LoadAllAsync();
            try
            {
                bool ready = await loadTask;
                if (!ready) loadTask = null;
                return ready;
            }
            catch
            {
                loadTask = null;
                throw;
            }
        }

        /// <summary>先完成公共表加载，再初始化共享技能与效果索引，避免同键并发加载。</summary>
        /// <returns>所有必需表与参数校验成功时为true。</returns>
        private static async Task<bool> LoadAllAsync()
        {
            Task<DataTable<CharacterRow, string>> characterTask =
                ConfigLoader.Instance.LoadTableAsync<CharacterRow, string>("CharacterTable");
            Task<DataTable<EnemyRow, string>> enemyTask =
                ConfigLoader.Instance.LoadTableAsync<EnemyRow, string>("EnemyTable");
            Task<DataTable<EnemyLevelRow, int>> levelTask =
                ConfigLoader.Instance.LoadTableAsync<EnemyLevelRow, int>("EnemyLevelTable");
            var attributeTask = ConfigLoader.Instance.LoadTableAsync<BattleAttributeRow, string>("BattleAttributeTable");

            characterTable = await characterTask;
            enemyTable = await enemyTask;
            // 敌人成长与角色成长完全分开；逐级角色属性不进入此常驻表缓存。
            levelTable = await levelTask;
            attributeTable = await attributeTask;

            // 技能描述和效果命名参数必须全部校验成功，才允许战斗准备完成。
            await SkillDataLibrary.EnsureLoadedAsync();
            await EffectDataLibrary.EnsureLoadedAsync();

            if (characterTable == null || enemyTable == null
                || levelTable == null || attributeTable == null)
            {
                Debug.LogError("[BattleData] 战斗表加载未全部就位（缺失表见上方 LogError），预热中止。");
                loadTask = null;
                return false;
            }
            return true;
        }

        /// <summary>
        /// 预热域：进战斗时一次性装配——编队角色 + 关卡波次涉及的全部敌人。
        /// 战斗中查询路径（TryGet 系）从此零 async 零表 IO 零养成结算。
        /// </summary>
        /// <param name="unitIds">编队角色 id（CHxxxx）。</param>
        /// <param name="stageId">关卡 id（选关面板注入；波次表内按此列过滤波次）。</param>
        /// <param name="waveTable">关卡波次表名（选关面板注入，如 Wave_LV_0001；按需读取，不进缓存）。</param>
        /// <param name="statsResolver">角色属性结算入口；null 时默认走 CharacterProgressionManager。
        /// 验证脚本注入 stub 以脱离养成域独立推演。</param>
        /// <returns>全部就位返回 true；任一关键数据缺失返回 false（缺失项已 LogError 定位）。</returns>
        public static async Task<bool> PreloadAsync(IReadOnlyList<string> unitIds, string stageId, string waveTable,
            Func<string, Task<CharacterStats>> statsResolver = null)
        {
            if (string.IsNullOrEmpty(stageId))
            {
                Debug.LogError("[BattleData] 预热失败：stageId 为空。");
                return false;
            }
            if (string.IsNullOrEmpty(waveTable))
            {
                Debug.LogError("[BattleData] 预热失败：waveTable 为空。");
                return false;
            }
            if (!await EnsureLoadedAsync()) return false;

            // 波次表按需读取：只取行列表、不进 ConfigLoader 缓存；一场战斗内共享 waveRows，Clear 时释放
            waveRows = await ConfigLoader.Instance.LoadRowsAsync<WaveRow>(waveTable);
            if (waveRows == null || waveRows.Count == 0)
            {
                Debug.LogError($"[BattleData] 章波次表为空或加载失败：waveTable={waveTable}");
                return false;
            }

            Func<string, Task<CharacterStats>> resolver =
                statsResolver ?? (id => CharacterProgressionManager.Instance.CalculateStatsAsync(id));

            bool allOk = true;

            // 编队角色：养成结算 × CharacterRow → 统一形状
            for (int i = 0; i < unitIds.Count; i++)
            {
                string unitId = unitIds[i];
                if (statsCache.ContainsKey(unitId)) continue;

                CharacterStats stats = await resolver(unitId);
                if (stats.MaxHp <= 0)
                {
                    Debug.LogError($"[BattleData] 角色属性结算异常（MaxHp<=0）：unitId={unitId}");
                    allOk = false;
                    continue;
                }
                if (!TryCacheCharacter(unitId, stats)) allOk = false;
            }

            // 波次序列：过滤当前 stageId 后，按 waveId 首次出现顺序编组
            if (!CacheWaves(stageId)) allOk = false;

            // 波次涉及的敌人：战斗数值（编组 → 行 → 时间点条目；同 id 可多等级，按 (id, 等级) 去重）
            var effectIds = new HashSet<int>();
            if (waveCache.TryGetValue(stageId, out List<WaveGroup> groups))
            {
                HashSet<(string EnemyId, int Level)> enemyKeys = new HashSet<(string, int)>();
                for (int g = 0; g < groups.Count; g++)
                {
                    IReadOnlyList<WaveRow> rows = groups[g].Rows;
                    for (int r = 0; r < rows.Count; r++)
                    {
                        IReadOnlyList<WaveSpawnEntry> points = rows[r].TimePoints;
                        for (int p = 0; p < points.Count; p++)
                        {
                            for (int u = 0; u < points[p].Units.Count; u++)
                                enemyKeys.Add((points[p].Units[u].EnemyId, points[p].Units[u].Level));
                        }
                    }
                }

                foreach ((string enemyId, int level) in enemyKeys)
                {
                    if (enemyTable.TryGet(enemyId, out EnemyRow enemy))
                        foreach (int id in CharacterRow.ParseIdList(enemy.EffectIds)) effectIds.Add(id);
                    string statsKey = EnemyCacheKey(enemyId, level);
                    if (statsCache.ContainsKey(statsKey)) continue;
                    if (!TryCacheEnemy(enemyId, level)) allOk = false;
                }
            }

            // 专属内容在战斗准备阶段按编队依赖准备，通用内容由目录常驻复用。
            if (allOk)
            {
                for (int i = 0; i < unitIds.Count; i++)
                    if (characterTable.TryGet(unitIds[i], out CharacterRow row))
                        foreach (int effectId in row.EffectIdList) effectIds.Add(effectId);
                await EffectContentCatalog.PrepareAsync(effectIds);
            }

            return allOk;
        }

        #region 查询域（战斗中纯同步，O(1) 直查）

        /// <summary>取单位数值（角色或敌人统一键）；未预热返回 false 并报错。</summary>
        public static bool TryGetUnitStats(string id, out BattleUnitStats stats)
        {
            if (statsCache.TryGetValue(id, out stats)) return true;
            Debug.LogError($"[BattleData] 单位数值未预热：id={id}（确认 PreloadAsync 已覆盖该单位）");
            return false;
        }

        /// <summary>读取技能骨架配置，供目标策略和施放校验使用。</summary>
        /// <param name="skillId">技能主键。</param>
        /// <param name="row">命中的配置，失败为null。</param>
        /// <returns>表已就绪且存在技能时为true。</returns>
        public static bool TryGetSkill(int skillId, out CharacterSkillRow row)
        {
            return SkillDataLibrary.TryGetSkill(skillId, out row);
        }

        /// <summary>读取技能能量消耗，缺失配置时禁止把门槛当作零。</summary>
        /// <param name="skillId">技能主键。</param>
        /// <param name="cost">能量消耗。</param>
        /// <returns>技能存在时为true。</returns>
        public static bool TryGetSkillEnergyCost(int skillId, out int cost)
        {
            bool found = TryGetSkill(skillId, out CharacterSkillRow row);
            cost = found ? row.EnergyCost : 0;
            return found;
        }

        /// <summary>取技能 CD（秒；CharacterSkillTable.cooldown 列）；未配/未加载返回 false。</summary>
        public static bool TryGetSkillCooldown(int skillId, out float cooldown)
        {
            if (skillId > 0 && TryGetSkill(skillId, out CharacterSkillRow row))
            {
                cooldown = row.Cooldown;
                return true;
            }
            cooldown = 0f;
            return false;
        }

        /// <summary>取技能能量回复量（energyGain 列：普攻行=命中回能 / E·EX 行=施放回能；配 0 不回能）。</summary>
        public static bool TryGetSkillEnergyGain(int skillId, out int gain)
        {
            if (skillId > 0 && TryGetSkill(skillId, out CharacterSkillRow row))
            {
                gain = row.EnergyGain;
                return true;
            }
            gain = 0;
            return false;
        }

        /// <summary>取敌人击杀回能量（energyOnKill 列；每种敌人不同，boss 可配多）。</summary>
        public static bool TryGetEnemyEnergyOnKill(string enemyId, out int energy)
        {
            if (!string.IsNullOrEmpty(enemyId) && enemyTable != null && enemyTable.TryGet(enemyId, out EnemyRow row))
            {
                energy = row.EnergyOnKill;
                return true;
            }
            energy = 0;
            return false;
        }

        /// <summary>取关卡波次编组（过滤 stageId 后按 waveId 首次出现顺序）；未预热返回空并报错。</summary>
        public static IReadOnlyList<WaveGroup> GetWaveGroups(string stageId)
        {
            if (!string.IsNullOrEmpty(stageId) && waveCache.TryGetValue(stageId, out List<WaveGroup> groups)) return groups;
            Debug.LogError($"[BattleData] 波次编组未预热：stageId={stageId}");
            return Array.Empty<WaveGroup>();
        }

        #endregion

        internal static float AttributeMultiplier(string attack, string armor)
        {
            if (attributeTable == null || !attributeTable.TryGet(armor, out var row)) return 1f;
            float value = row.Multiplier(attack);
            return value >= 0f && !float.IsInfinity(value) ? value : 1f;
        }

        /// <summary>失效域：清空全部战斗缓存（战斗结束调用；常驻表留在 ConfigLoader，不清）。</summary>
        public static void Clear()
        {
            statsCache.Clear();
            waveCache.Clear();
            waveRows = null;
            attributeTable = null;
            loadTask = null;
            EffectContentCatalog.ClearBattle();
        }

        // 装配角色：CharacterRow（战斗字段）× CharacterStats（养成结算）→ 统一战斗数值
        private static bool TryCacheCharacter(string unitId, CharacterStats stats)
        {
            if (!characterTable.TryGet(unitId, out CharacterRow row))
            {
                Debug.LogError($"[BattleData] CharacterTable 无角色行：unitId={unitId}");
                return false;
            }

            CharacterWarehouseManager.Instance.TryGetEntry(unitId, out CharacterEntry entry);
            statsCache[unitId] = new BattleUnitStats(
                stats.MaxHp, stats.Atk, stats.Def, stats.CritRate, stats.CritDmg,
                row.MoveSpeed, 0f, row.Range,
                DefaultMoveRotateSpeed, row.RotateNode,
                row.BulletSpread, row.HeadNode, 0f,
                maxEnergy: row.MaxEnergy, energyRecharge: stats.EnergyRecharge,
                skillEId: row.SkillEId, skillQId: row.SkillQId, normalAtkId: row.NormalAtkId,
                damageBonus: stats.DamageBonus, healBonus: stats.HealBonus,
                targetingPolicy: row.TargetingPolicy, attackAttribute: row.AttackAttribute, armorAttribute: row.ArmorAttribute,
                talentSkillId: row.TalentSkillId, normalSkillLevel: entry?.skillLevelNormal ?? 1,
                skillELevel: entry?.skillLevelE ?? 1, skillQLevel: entry?.skillLevelQ ?? 1,
                talentSkillLevel: entry?.skillLevelTalent ?? 0);

            return true;
        }

        // 装配敌人：EnemyRow（1 级基准）× EnemyLevelTable.multiplier(level) → 统一战斗数值（主键直查，不走角色编码约定）
        private static bool TryCacheEnemy(string enemyId, int level)
        {
            if (!enemyTable.TryGet(enemyId, out EnemyRow row))
            {
                Debug.LogError($"[BattleData] EnemyTable 无敌人行：enemyId={enemyId}");
                return false;
            }
            if (!levelTable.TryGet(level, out EnemyLevelRow levelRow))
            {
                Debug.LogError($"[BattleData] EnemyLevelTable 无等级行：level={level}（enemyId={enemyId}），敌人装配拒绝。");
                return false;
            }

            // 成长三项：1 级基准 × 等级系数，向下取整；角色逐级基础值单独保留小数
            int maxHp = Mathf.FloorToInt(row.Hp * levelRow.Multiplier);
            int atk = Mathf.FloorToInt(row.Atk * levelRow.Multiplier);
            int def = Mathf.FloorToInt(row.Def * levelRow.Multiplier);

            string statsKey = EnemyCacheKey(enemyId, level);
            statsCache[statsKey] = new BattleUnitStats(
                maxHp, atk, def, row.CritRate, row.CritDmg,
                row.MoveSpeed, row.AtkInterval, row.Range,
                DefaultMoveRotateSpeed, row.RotateNode,
                row.BulletSpread, row.HeadNode, row.StopLateralOffset, row.BlockRadius, row.GuardPointDamage,
                maxEnergy: row.MaxEnergy, energyRecharge: 1f, normalAtkId: row.NormalAtkId,
                skillEId: row.SkillEId, skillQId: row.SkillQId,
                talentSkillId: row.TalentSkillId, talentSkillLevel: row.TalentSkillId > 0 ? 1 : 0,
                isBoss: !string.IsNullOrWhiteSpace(row.IsBoss),
                attackAttribute: row.AttackAttribute, armorAttribute: row.ArmorAttribute);

            return true;
        }

        /// <summary>
        /// 敌人统一缓存键：id@等级（如 EN_Solider_AR_0001@10；1 级也带后缀，键形统一）。
        /// 该键只作战斗数值与 pack 查找；单位身份、索敌、视图地址仍用纯 id。
        /// </summary>
        public static string EnemyCacheKey(string enemyId, int level) => $"{enemyId}@{level}";

        // 波次编组装配：波次表行列表按 stageId 过滤，再按 waveId 首次出现顺序编组（组内保表序）；
        // 同波多行的 startCondition 必须一致（不一致报错取首行值）；行缺 stageId / 缺 waveId / 当前关卡无波次 → 拒绝
        private static bool CacheWaves(string stageId)
        {
            if (waveRows == null || waveRows.Count == 0)
            {
                Debug.LogError($"[BattleData] 章波次表未加载：stageId={stageId}");
                return false;
            }

            Dictionary<string, List<WaveRow>> byWaveId = new Dictionary<string, List<WaveRow>>();
            List<string> waveOrder = new List<string>();
            for (int i = 0; i < waveRows.Count; i++)
            {
                WaveRow row = waveRows[i];
                if (row == null) continue;
                if (string.IsNullOrEmpty(row.StageId))
                {
                    Debug.LogError($"[BattleData] 波次表行缺 stageId：id={row.Id}");
                    return false;
                }
                if (row.StageId != stageId) continue;
                if (string.IsNullOrEmpty(row.WaveId))
                {
                    Debug.LogError($"[BattleData] 波次表行缺 waveId：id={row.Id}");
                    return false;
                }
                if (!byWaveId.TryGetValue(row.WaveId, out List<WaveRow> bucket))
                {
                    bucket = new List<WaveRow>();
                    byWaveId[row.WaveId] = bucket;
                    waveOrder.Add(row.WaveId);
                }
                bucket.Add(row);
            }

            if (waveOrder.Count == 0)
            {
                Debug.LogError($"[BattleData] 波次表无关卡波次：stageId={stageId}");
                return false;
            }

            List<WaveGroup> groups = new List<WaveGroup>(waveOrder.Count);
            for (int i = 0; i < waveOrder.Count; i++)
            {
                List<WaveRow> rowsOfWave = byWaveId[waveOrder[i]];
                string startCondition = rowsOfWave[0].StartCondition ?? string.Empty;
                for (int r = 1; r < rowsOfWave.Count; r++)
                {
                    if (!string.Equals(rowsOfWave[r].StartCondition ?? string.Empty, startCondition, StringComparison.Ordinal))
                    {
                        Debug.LogError($"[BattleData] 同波 startCondition 不一致：waveId={waveOrder[i]}，"
                            + $"row={rowsOfWave[0].Id}:'{startCondition}' vs row={rowsOfWave[r].Id}:'{rowsOfWave[r].StartCondition}'，按首行值");
                        break;
                    }
                }
                groups.Add(new WaveGroup(waveOrder[i], rowsOfWave, startCondition));
            }

            waveCache[stageId] = groups;
            return true;
        }

    }
}
