using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using Core.Gear;

namespace Framework.Gameplay.Unit
{
    /// <summary>加载并校验效果定义与命名参数，提供常驻的只读查询索引。</summary>
    public static class EffectDataLibrary
    {
        // 效果编号到已校验定义的映射。
        private static Dictionary<int, EffectRow> definitions;
        // 效果编号、参数名、等级到数值的映射。
        private static Dictionary<(int EffectId, string Key, int Level), float> parameters;
        // 合并并发请求的当前加载任务，失败后允许重试。
        private static Task loadTask;

        /// <summary>全部已校验定义；未加载时为空集合，用于战斗准备枚举通用内容。</summary>
        public static IReadOnlyCollection<EffectRow> Rows => definitions != null
            ? definitions.Values : (IReadOnlyCollection<EffectRow>)Array.Empty<EffectRow>();

        #region Load

        /// <summary>加载两张效果表，所有校验成功后才发布查询索引。</summary>
        /// <returns>两张表及其索引全部可用时完成；加载或配置错误抛出异常。</returns>
        public static async Task EnsureLoadedAsync()
        {
            if (definitions != null) return;

            // 先记住本轮任务，避免旧请求清除后续重试任务。
            loadTask ??= LoadCoreAsync();
            Task current = loadTask;
            try { await current; }
            finally
            {
                if (ReferenceEquals(loadTask, current)) loadTask = null;
            }
        }

        /// <summary>读取原始行列表并在局部索引中完成校验。</summary>
        /// <returns>索引发布后完成；不完整配置不会进入查询缓存。</returns>
        private static async Task LoadCoreAsync()
        {
            // 不经框架的容错主键索引，业务表必须拒绝全部重复行。
            IReadOnlyList<EffectRow> effectRows = await DataTableManager.Instance.LoadRowsAsync<EffectRow>("EffectsTable");
            IReadOnlyList<EffectParameterRow> parameterRows = await DataTableManager.Instance.LoadRowsAsync<EffectParameterRow>("EffectParameterTable");
            if (effectRows.Count == 0 || parameterRows.Count == 0)
                throw new InvalidOperationException("EffectsTable 或 EffectParameterTable 为空，效果配置未就绪。");

            var newDefinitions = new Dictionary<int, EffectRow>(effectRows.Count);
            for (int i = 0; i < effectRows.Count; i++)
            {
                EffectRow row = effectRows[i];
                ValidateDefinition(row);
                if (!newDefinitions.TryAdd(row.EffectId, row))
                    throw new InvalidOperationException($"EffectsTable 效果编号重复：{row.EffectId}。");
            }

            // 三元组与文本主键均查重，参数必须指向已声明的效果。
            var newParameters = new Dictionary<(int, string, int), float>(parameterRows.Count);
            var parameterIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < parameterRows.Count; i++)
            {
                EffectParameterRow row = parameterRows[i];
                if (row == null || !newDefinitions.ContainsKey(row.EffectId)
                    || string.IsNullOrWhiteSpace(row.Key) || row.Level < 0
                    || float.IsNaN(row.Value) || float.IsInfinity(row.Value))
                    throw new InvalidOperationException($"EffectParameterTable 第 {i + 4} 行的效果引用、参数名、等级或数值无效。");

                string expectedId = row.EffectId.ToString(CultureInfo.InvariantCulture) + "." + row.Key + "." + row.Level.ToString(CultureInfo.InvariantCulture);
                if (row.ParamId != expectedId || !parameterIds.Add(row.ParamId)
                    || !newParameters.TryAdd((row.EffectId, row.Key, row.Level), row.Value))
                    throw new InvalidOperationException($"EffectParameterTable 参数主键不匹配或重复：{row.ParamId}，应为 {expectedId}。");
            }

            // 发布顺序保证定义可查询时，参数已经全部可查询。
            parameters = newParameters;
            definitions = newDefinitions;
        }

        /// <summary>拒绝不完整定义及无法由生命周期宿主解释的通用配置。</summary>
        /// <param name="row">待校验的效果定义，不允许为空。</param>
        private static void ValidateDefinition(EffectRow row)
        {
            if (row == null || row.EffectId <= 0 || string.IsNullOrWhiteSpace(row.ScriptKey))
                throw new InvalidOperationException("EffectsTable 包含空定义、非法效果编号或空内容标识。");
            if (row.LifetimeType != "Instant" && row.LifetimeType != "Timed" && row.LifetimeType != "Permanent")
                throw new InvalidOperationException($"效果 {row.EffectId} 的 lifetimeType 无效：{row.LifetimeType}。");
            if (row.ReapplyPolicy != "Ignore" && row.ReapplyPolicy != "Refresh" && row.ReapplyPolicy != "StackAndRefresh")
                throw new InvalidOperationException($"效果 {row.EffectId} 的 reapplyPolicy 无效：{row.ReapplyPolicy}。");
            if (row.MaxStacks < 1 || (row.ReapplyPolicy != "StackAndRefresh" && row.MaxStacks != 1))
                throw new InvalidOperationException($"效果 {row.EffectId} 的 maxStacks 与重复注册策略不匹配。");
            if (float.IsNaN(row.Duration) || float.IsInfinity(row.Duration) || row.Duration < 0f
                || (row.LifetimeType == "Timed" && row.Duration <= 0f)
                || (row.LifetimeType != "Timed" && row.Duration != 0f)
                || float.IsNaN(row.TickInterval) || float.IsInfinity(row.TickInterval) || row.TickInterval < 0f)
                throw new InvalidOperationException($"效果 {row.EffectId} 的持续时长或回调间隔无效。");
        }

        #endregion

        #region Get

        /// <summary>按效果编号查询已加载的定义。</summary>
        /// <param name="effectId">效果唯一编号。</param>
        /// <param name="row">命中的定义；未命中或尚未加载时为空。</param>
        /// <returns>定义存在且已加载时返回 true。</returns>
        public static bool TryGet(int effectId, out EffectRow row)
        {
            row = null;
            return definitions != null && definitions.TryGetValue(effectId, out row);
        }

        /// <summary>查询指定等级的参数，精确等级优先，其次只允许零级共用参数。</summary>
        /// <param name="effectId">效果唯一编号。</param>
        /// <param name="key">大小写敏感的参数名。</param>
        /// <param name="level">请求的效果等级；零级仅查询共用参数。</param>
        /// <param name="value">命中的数值；失败时为零，调用方必须检查返回值。</param>
        /// <returns>精确等级或零级共用参数存在时返回 true。</returns>
        public static bool TryGetParameter(int effectId, string key, int level, out float value)
        {
            value = 0f;
            if (parameters == null || string.IsNullOrEmpty(key) || level < 0) return false;
            return parameters.TryGetValue((effectId, key, level), out value)
                || (level != 0 && parameters.TryGetValue((effectId, key, 0), out value));
        }

        /// <summary>获取参数，缺失时抛出带效果、参数名和等级的配置错误。</summary>
        /// <param name="effectId">效果唯一编号。</param>
        /// <param name="key">大小写敏感的参数名。</param>
        /// <param name="level">请求的效果等级；零级仅查询共用参数。</param>
        /// <returns>精确等级或零级共用的参数数值。</returns>
        public static float GetParameter(int effectId, string key, int level)
        {
            if (TryGetParameter(effectId, key, level, out float value)) return value;
            throw new InvalidOperationException($"效果参数缺失或未加载：effectId={effectId}，key={key}，level={level}；只允许精确等级或 level=0 共用值。");
        }

        #endregion
    }
}
