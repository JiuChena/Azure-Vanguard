using Core.Gear;
using MessagePack;
using System.Collections.Generic;

namespace Framework.Gameplay.Unit
{
    /// <summary>
    /// 突破表行：对应 Assets/Module/Unit/Character/Excel/BreakthroughTable.xlsx。
    /// 一行 = 一个角色；每阶一组 cap/cost/bonus 列（当前固定 5 阶）。
    /// bonusN 直接写加成表达式（如 atk:4%、hp:5%；分号分隔多条），按出现次数叠加：
    /// 同一表达式可在不同阶重复出现（如 40 级、60 级都 hp:12% → 加两次）。
    /// 突破加成不写入已解锁节点集合，由角色 breakStage 逐阶推导。
    /// </summary>
    [MessagePackObject]
    public sealed class BreakthroughRow : IConfigTableRow<string>
    {
        /// <summary>当前表支持的突破阶数（与 capN/costN/bonusN 列数一致；加阶需同步字段与取值分支）。</summary>
        public const int StageCount = 5;

        // 角色 id（主键，如 CH0221）
        [Key("characterId")]
        public string CharacterId;

        // 第 1~5 突破节点后的等级上限
        [Key("cap1")] public int Cap1;
        [Key("cap2")] public int Cap2;
        [Key("cap3")] public int Cap3;
        [Key("cap4")] public int Cap4;
        [Key("cap5")] public int Cap5;

        // 第 1~5 突破节点消耗（itemId:count 逗号分隔）
        [Key("cost1")] public string Cost1;
        [Key("cost2")] public string Cost2;
        [Key("cost3")] public string Cost3;
        [Key("cost4")] public string Cost4;
        [Key("cost5")] public string Cost5;

        // 第 1~5 突破节点附带的共享 bonus id（逗号分隔；空 = 无）
        [Key("bonus1")] public string Bonus1;
        [Key("bonus2")] public string Bonus2;
        [Key("bonus3")] public string Bonus3;
        [Key("bonus4")] public string Bonus4;
        [Key("bonus5")] public string Bonus5;

        /// <summary>指定突破阶段后的等级上限；阶段越界返回 0。</summary>
        /// <param name="stage">突破阶段（1 起）。</param>
        /// <returns>等级上限；越界返回 0（由调用方按配表错误处理）。</returns>
        public int GetLevelCap(int stage)
        {
            switch (stage)
            {
                case 1: return Cap1;
                case 2: return Cap2;
                case 3: return Cap3;
                case 4: return Cap4;
                case 5: return Cap5;
                default: return 0;
            }
        }

        /// <summary>指定突破阶段的消耗清单；阶段越界或空列返回空数组。</summary>
        /// <param name="stage">突破阶段（1 起）。</param>
        /// <returns>解析后的消耗；无消耗返回空数组。</returns>
        public ItemCost[] GetCosts(int stage)
        {
            switch (stage)
            {
                case 1: return ItemCost.ParseList(Cost1);
                case 2: return ItemCost.ParseList(Cost2);
                case 3: return ItemCost.ParseList(Cost3);
                case 4: return ItemCost.ParseList(Cost4);
                case 5: return ItemCost.ParseList(Cost5);
                default: return System.Array.Empty<ItemCost>();
            }
        }

        /// <summary>指定突破阶段附带的加成表达式（如 atk:4%、hp:5%；分号分隔多条，可跨阶重复）。</summary>
        /// <param name="stage">突破阶段（1 起）。</param>
        /// <returns>加成表达式列表；空列/越界返回空数组。</returns>
        public string[] GetBonusSpecs(int stage)
        {
            switch (stage)
            {
                case 1: return SplitSpecs(Bonus1);
                case 2: return SplitSpecs(Bonus2);
                case 3: return SplitSpecs(Bonus3);
                case 4: return SplitSpecs(Bonus4);
                case 5: return SplitSpecs(Bonus5);
                default: return System.Array.Empty<string>();
            }
        }

        // 解析分号分隔的加成表达式；空白项自动滤除。
        private static string[] SplitSpecs(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return System.Array.Empty<string>();
            string[] parts = raw.Split(';');
            List<string> specs = new List<string>(parts.Length);
            foreach (string part in parts)
            {
                string token = part.Trim();
                if (token.Length > 0) specs.Add(token);
            }
            return specs.ToArray();
        }

        /// <summary>表行主键。</summary>
        [IgnoreMember]
        public string PrimaryKey => CharacterId;
    }
}
