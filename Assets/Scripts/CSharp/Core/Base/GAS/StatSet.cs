using System.Collections.Generic;

namespace Core.Base.GAS
{
    /// <summary>保存基础值与修正条目，在首次读取时合并计算本轮所有变更。</summary>
    /// <typeparam name="TKey">调用方定义的属性键。</typeparam>
    /// <typeparam name="TModifier">调用方定义的修正条目。</typeparam>
    public abstract class StatSet<TKey, TModifier> : IAbilityRuntimeData
    {
        // 复制初始数据，外部修改原集合不会影响当前实例。
        private readonly Dictionary<TKey, float> baseValues = new Dictionary<TKey, float>();
        // 同一来源可登记多条修正。
        private readonly List<TModifier> modifiers = new List<TModifier>();
        // 仅缓存具有基础值的属性。
        private readonly Dictionary<TKey, float> finalValues = new Dictionary<TKey, float>();
        // 多次写入合并为一次重算。
        private bool dirty = true;

        /// <summary>创建一组独立的属性数据。</summary>
        /// <param name="values">初始值，允许为空。</param>
        protected StatSet(IReadOnlyDictionary<TKey, float> values)
        {
            if (values == null) return;
            foreach (var pair in values) baseValues[pair.Key] = pair.Value;
        }

        /// <summary>获取当前修正条目的只读视图。</summary>
        public IReadOnlyList<TModifier> Modifiers => modifiers;

        /// <summary>读取基础值。</summary>
        /// <param name="type">属性键。</param>
        /// <returns>未配置时返回零。</returns>
        public float GetBase(TKey type) => baseValues.TryGetValue(type, out float value) ? value : 0f;

        /// <summary>获取用于整组撤销的来源标识。</summary>
        /// <param name="mod">修正条目。</param>
        /// <returns>非空来源标识。</returns>
        protected abstract string GetSourceId(TModifier mod);

        /// <summary>由派生类按自身规则计算单个属性。</summary>
        /// <param name="type">属性键。</param>
        /// <param name="baseValue">基础值。</param>
        /// <returns>应用修正后的值。</returns>
        protected abstract float Evaluate(TKey type, float baseValue);

        /// <summary>登记修正，来源为空时拒绝写入。</summary>
        /// <param name="mod">修正条目。</param>
        public void AddModifier(TModifier mod)
        {
            if (string.IsNullOrEmpty(GetSourceId(mod)))
            {
                UnityEngine.Debug.LogError("[Stat] 注册加成被拒绝：来源标识为空");
                return;
            }
            modifiers.Add(mod);
            dirty = true;
        }

        /// <summary>撤销同一来源的全部修正。</summary>
        /// <param name="sourceId">来源标识。</param>
        /// <returns>实际移除条数。</returns>
        public int RemoveBySource(string sourceId)
        {
            int removed = 0;
            for (int i = modifiers.Count - 1; i >= 0; i--)
            {
                if (GetSourceId(modifiers[i]) != sourceId) continue;
                modifiers.RemoveAt(i);
                removed++;
            }
            if (removed > 0) dirty = true;
            return removed;
        }

        /// <summary>有变动时从基础值重新计算，避免增量误差。</summary>
        /// <param name="type">属性键。</param>
        /// <param name="value">最终值，未配置时返回零。</param>
        /// <returns>该属性已配置基础值时返回 true。</returns>
        public bool TryGetFinal(TKey type, out float value)
        {
            if (dirty)
            {
                foreach (var pair in baseValues) finalValues[pair.Key] = Evaluate(pair.Key, pair.Value);
                dirty = false;
            }
            return finalValues.TryGetValue(type, out value);
        }

        /// <summary>清空全部修正并保留基础值。</summary>
        public void Reset()
        {
            modifiers.Clear();
            dirty = true;
        }
    }
}
