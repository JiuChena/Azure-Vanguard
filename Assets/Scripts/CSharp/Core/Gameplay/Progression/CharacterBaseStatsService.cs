using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Core.Gear;
using Framework.Gameplay.Player;
using Framework.Gameplay.Unit;

namespace Framework.Gameplay.Progression
{
    /// <summary>按需读取角色成长配置，只持久化当前等级的基础属性快照。</summary>
    public static class CharacterBaseStatsService
    {
        // 全角色统一等级上限，成长工作簿覆盖完整范围。
        public const int MaxLevel = 80;
        // 配置更新代次，阻止更新前开始的异步请求重新写回旧快照。
        private static int generation;

        #region 读取

        /// <summary>读取指定角色等级的基础属性，不向全局表缓存登记成长表。</summary>
        /// <param name="unitId">角色主表 ID，同时是成长表名的固定前缀。</param>
        /// <param name="level">目标等级，范围 1 至 80。</param>
        /// <returns>独立基础属性副本；配置缺失或非法时抛异常。</returns>
        public static async Task<CharacterBaseStatsRow> LoadAsync(string unitId, int level)
        {
            // 表名由角色 ID 和固定后缀推导，不接收外部路径。
            if (string.IsNullOrWhiteSpace(unitId) || unitId.IndexOfAny(new[] { '/', '\\', '.' }) >= 0)
                throw new ArgumentException("角色 ID 无效。", nameof(unitId));
            if (level < 1 || level > MaxLevel) throw new ArgumentOutOfRangeException(nameof(level));
            string tableName = unitId + "_BaseStatsTable";
            IReadOnlyList<CharacterBaseStatsRow> rows = await DataTableManager.Instance.LoadRowsAsync<CharacterBaseStatsRow>(tableName);

            // 整表仅作为本次读取的局部对象，选中行复制后不持有其他等级。
            CharacterBaseStatsRow selected = null;
            for (int i = 0; i < rows.Count; i++)
            {
                CharacterBaseStatsRow row = rows[i];
                if (row == null || row.Level != level) continue;
                if (selected != null) throw new InvalidOperationException($"成长表 {tableName} 存在重复等级 {level}。");
                selected = row;
            }
            if (selected == null || !selected.IsValid())
                throw new InvalidOperationException($"成长表 {tableName} 的等级 {level} 缺失或属性非法。");
            return selected.Copy();
        }

        /// <summary>获取当前等级快照，旧档缺失、等级变化或配置失效后按需重建并保存。</summary>
        /// <param name="unitId">已拥有的角色 ID。</param>
        /// <returns>独立基础属性副本；读取失败不提交半成品。</returns>
        public static async Task<CharacterBaseStatsRow> EnsureSnapshotAsync(string unitId)
        {
            // 重入或等待期间角色等级可能改变，写回前必须再次核对。
            while (true)
            {
                CharacterWarehouseManager warehouse = CharacterWarehouseManager.Instance;
                if (!warehouse.TryGetEntry(unitId, out CharacterEntry entry))
                    throw new InvalidOperationException($"角色未拥有：{unitId}。");
                if (entry.baseStats != null && entry.baseStats.Level == entry.level && entry.baseStats.IsValid())
                    return entry.baseStats.Copy();
                int requestedLevel = entry.level;
                int requestedGeneration = generation;
                CharacterBaseStatsRow stats = await LoadAsync(unitId, requestedLevel);
                if (requestedGeneration != generation) continue;
                if (!warehouse.TryGetEntry(unitId, out CharacterEntry current))
                    throw new InvalidOperationException($"读取成长期间角色已移除：{unitId}。");
                if (!ReferenceEquals(entry, current) || current.level != requestedLevel) continue;
                if (!warehouse.SetBaseStatsSnapshot(unitId, stats))
                    throw new InvalidOperationException($"基础属性快照保存失败：{unitId}。");
                return stats;
            }
        }

        #endregion

        #region 配置失效

        /// <summary>配置更新完成后统一使快照失效，下次查看或参战时按需重建。</summary>
        public static void InvalidateSnapshots()
        {
            // 先提升代次，再清理存档；已经在等待的旧请求不能写回。
            generation++;
            CharacterWarehouseManager.Instance.ClearBaseStatsSnapshots();
        }

        #endregion
    }
}
