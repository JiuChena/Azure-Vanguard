using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Core.Gear;

namespace Framework.Gameplay.Unit
{
    /// <summary>加载技能骨架并使用效果命名参数解析技能描述。</summary>
    public static class SkillDataLibrary
    {
        // 技能编号到已校验骨架的映射。
        private static Dictionary<int, CharacterSkillRow> skills;
        // 角色主表提供各槽位的权威技能引用，与其他业务共享框架缓存。
        private static DataTable<CharacterRow, string> characters;
        // 描述中的完整占位符，解释过程严格校验作用域与格式。
        private static readonly Regex PlaceholderPattern = new Regex(@"\{([^{}]+)\}");
        // 合并并发请求的当前加载任务，失败后允许重试。
        private static Task loadTask;

        #region Load

        /// <summary>加载技能与效果配置，并验证全部技能等级的描述引用。</summary>
        /// <returns>全部引用可解析后完成；配置错误或加载失败抛出异常。</returns>
        public static async Task EnsureLoadedAsync()
        {
            if (skills != null) return;

            // 每轮任务只由其自身等待者清理，失败不污染下一次加载。
            loadTask ??= LoadCoreAsync();
            Task current = loadTask;
            try { await current; }
            finally
            {
                if (ReferenceEquals(loadTask, current)) loadTask = null;
            }
        }

        /// <summary>在局部索引中验证技能骨架与每级描述，再统一发布。</summary>
        /// <returns>技能索引可查询时完成。</returns>
        private static async Task LoadCoreAsync()
        {
            await EffectDataLibrary.EnsureLoadedAsync();
            DataTable<CharacterRow, string> characterTable = await DataTableManager.Instance.LoadTableAsync<CharacterRow, string>("CharacterTable");
            IReadOnlyList<CharacterSkillRow> rows = await DataTableManager.Instance.LoadRowsAsync<CharacterSkillRow>("CharacterSkillTable");
            if (characterTable == null || rows.Count == 0) throw new InvalidOperationException("CharacterTable 或 CharacterSkillTable 未就绪。");

            // 先校验骨架与主键，拒绝旧结构反序列化产生的零等级行。
            var index = new Dictionary<int, CharacterSkillRow>(rows.Count);
            for (int i = 0; i < rows.Count; i++)
            {
                CharacterSkillRow row = rows[i];
                if (row == null || row.SkillId <= 0 || row.MaxLevel < 1 || row.EnergyCost < 0 || row.EnergyGain < 0
                    || float.IsNaN(row.Cooldown) || float.IsInfinity(row.Cooldown) || row.Cooldown < 0f
                    || (row.Type != CharacterSkillRow.SkillTypes.Normal && row.Type != CharacterSkillRow.SkillTypes.E
                        && row.Type != CharacterSkillRow.SkillTypes.Burst && row.Type != CharacterSkillRow.SkillTypes.Talent))
                    throw new InvalidOperationException($"CharacterSkillTable 第 {i + 4} 行的技能编号、等级、类型、冷却或能量无效。");
                if (!index.TryAdd(row.SkillId, row))
                    throw new InvalidOperationException($"CharacterSkillTable 技能编号重复：{row.SkillId}。");

                // 所有合法等级都必须有精确参数或零级共用值。
                for (int level = 1; level <= row.MaxLevel; level++) FormatDesc(row, level);
            }

            // 角色槽位只按显式引用关联，不由角色编号推导技能编号。
            for (int i = 0; i < characterTable.Rows.Count; i++)
            {
                CharacterRow character = characterTable.Rows[i];
                foreach (int skillId in new[] { character.NormalAtkId, character.SkillEId, character.SkillQId, character.TalentSkillId })
                    if (skillId != 0 && !index.ContainsKey(skillId))
                        throw new InvalidOperationException($"角色 {character.Id} 引用了不存在的技能：{skillId}。");
            }
            characters = characterTable;
            skills = index;
        }

        #endregion

        #region Get

        /// <summary>按角色编号和技能槽位查询技能骨架。</summary>
        /// <param name="unitId">角色编号，例如 CH0221。</param>
        /// <param name="skillType">SkillTypes 中声明的槽位类型。</param>
        /// <param name="row">命中的技能行；尚未加载或未命中时为空。</param>
        /// <returns>技能已加载且存在时返回 true。</returns>
        public static bool TryGetSkillRow(string unitId, string skillType, out CharacterSkillRow row)
        {
            row = null;
            if (skills == null || characters == null || string.IsNullOrEmpty(unitId)
                || !characters.TryGet(unitId, out CharacterRow character)) return false;

            int skillId = skillType switch
            {
                CharacterSkillRow.SkillTypes.Normal => character.NormalAtkId,
                CharacterSkillRow.SkillTypes.E => character.SkillEId,
                CharacterSkillRow.SkillTypes.Burst => character.SkillQId,
                CharacterSkillRow.SkillTypes.Talent => character.TalentSkillId,
                _ => 0,
            };
            return TryGetSkill(skillId, out row);
        }

        /// <summary>按显式技能编号查询骨架，供敌人及战斗域直接复用同一索引。</summary>
        /// <param name="skillId">技能表主键。</param>
        /// <param name="row">命中的技能行，未加载或未命中时为空。</param>
        /// <returns>技能存在且已加载时返回 true。</returns>
        public static bool TryGetSkill(int skillId, out CharacterSkillRow row)
        {
            row = null;
            return skills != null && skills.TryGetValue(skillId, out row);
        }

        /// <summary>按技能等级解析描述中的效果参数、效果时长与技能数值引用。</summary>
        /// <param name="row">技能骨架；为空时返回空文本。</param>
        /// <param name="level">技能等级，夹取到一至技能等级上限。</param>
        /// <returns>参数全部替换后的文本；缺失或错误引用抛出配置异常。</returns>
        public static string FormatDesc(CharacterSkillRow row, int level)
        {
            if (row == null || string.IsNullOrEmpty(row.Desc)) return null;

            // 展示可以夹取等级，参数查询本身仍严格按该等级匹配。
            int resolvedLevel = Math.Max(1, Math.Min(level, Math.Max(1, row.MaxLevel)));
            string formatted = PlaceholderPattern.Replace(row.Desc, match =>
            {
                string[] parts = match.Groups[1].Value.Split(':');
                if (parts.Length < 2 || parts.Length > 3 || (parts.Length == 3 && parts[2] != "percent"))
                    throw new InvalidOperationException($"技能 {row.SkillId} 的描述格式无效：{match.Value}。");
                float value = ResolveReference(row, resolvedLevel, parts[0], parts[1]);
                return (parts.Length == 3 ? value * 100f : value).ToString("0.###", CultureInfo.InvariantCulture)
                    + (parts.Length == 3 ? "%" : string.Empty);
            });
            if (formatted.IndexOf('{') >= 0 || formatted.IndexOf('}') >= 0)
                throw new InvalidOperationException($"技能 {row.SkillId} 的描述包含未闭合或嵌套占位符：{row.Desc}。");
            return formatted;
        }

        /// <summary>将一个描述引用解析为已声明的效果或技能数值。</summary>
        /// <param name="row">提供技能字段的骨架。</param>
        /// <param name="level">已经夹取的技能等级。</param>
        /// <param name="scope">effect 或 skill 作用域。</param>
        /// <param name="reference">效果编号加参数名，或技能字段名。</param>
        /// <returns>声明的数值；错误引用抛出配置异常。</returns>
        private static float ResolveReference(CharacterSkillRow row, int level, string scope, string reference)
        {
            // 效果时长来自定义，其余数值只来自命名参数表。
            if (scope == "effect")
            {
                int separator = reference.IndexOf('.');
                if (separator <= 0 || !int.TryParse(reference.Substring(0, separator), out int effectId)
                    || !EffectDataLibrary.TryGet(effectId, out EffectRow effect))
                    throw new InvalidOperationException($"技能 {row.SkillId} 引用了不存在的效果：{reference}。");
                string key = reference.Substring(separator + 1);
                return key == "duration" ? effect.Duration : EffectDataLibrary.GetParameter(effectId, key, level);
            }

            // 技能骨架字段直接参与描述，避免在参数表重复保存能量或冷却。
            if (scope == "skill")
            {
                switch (reference)
                {
                    case "energyCost": return row.EnergyCost;
                    case "energyGain": return row.EnergyGain;
                    case "cooldown": return row.Cooldown;
                    case "maxLevel": return row.MaxLevel;
                }
            }
            throw new InvalidOperationException($"技能 {row.SkillId} 的描述引用无效：{scope}:{reference}。");
        }

        #endregion
    }
}
