using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Core.Gear;
using Framework.Gameplay.Inventory;
using Framework.Gameplay.Item;
using Framework.Gameplay.Trinket;
using Framework.Gameplay.Progression;
using Framework.Gameplay.Unit;
using MessagePack;
using XLua;

namespace Framework.Gameplay.Player
{
    /// <summary>
    /// 玩家数据中心门面：统一管理所有玩家存档域（资料/背包/角色仓库/…）。
    /// 各域数据与写入入口仍在各自 Manager（唯一存档者原则不变），此处只做跨域批量操作：
    /// 全量保存、清空重置（调试用）、新账号默认数据发放，以及将来对接服务器时的上传打包入口。
    /// 新增存档域时：建 Data + Manager 按现有模板，并把 SaveData/LoadData 挂入下面两个方法。
    /// </summary>
    public static class PlayerDataCenter
    {
        // 玩家存档在 BinaryDataManager 下的根目录，清空重置时整目录删除；目录不存在即视为新账号
        private const string PlayerDataRoot = "PlayerData";
        private const string InitializationJournalFolder = "Journal";
        private const string InitializationJournalName = "NewAccountPlan";
        private const string LegacyJournalName = "NewAccount";
        // 启动脚本随本地资源发布，Lua 只声明要发放的清单。
        private const string InitializationScript = "Player/NewAccount";

        /// <summary>
        /// 全量保存：遍历所有存档域落盘。用于退游戏/切场景前兜底。
        /// </summary>
        public static void SaveAll()
        {
            PlayerInfoManager.Instance.SaveData();
            InventoryManager.Instance.SaveData();
            CharacterWarehouseManager.Instance.SaveData();
            FormationTeamManager.Instance.SaveData();
            TrinketManager.Instance.SaveData();
            StageProgressManager.Instance.SaveData();
        }

        /// <summary>
        /// 清空全部玩家存档并重载为默认数据（调试/测试用，不可恢复）。
        /// </summary>
        public static void WipeAll()
        {
            CharacterProgressionManager.DiscardInterruptedOp();
            BinaryDataManager.Instance.WipeFolder(PlayerDataRoot);
            BinaryDataManager.Instance.Delete(InitializationJournalFolder, LegacyJournalName);
            BinaryDataManager.Instance.Delete(InitializationJournalFolder, InitializationJournalName);
            ReloadAll();
        }

        /// <summary>从各域重新读档。清空目录后通过各自加载入口回到默认值。</summary>
        private static void ReloadAll()
        {
            PlayerInfoManager.Instance.LoadData();
            InventoryManager.Instance.LoadData();
            CharacterWarehouseManager.Instance.LoadData();
            FormationTeamManager.Instance.LoadData();
            TrinketManager.Instance.LoadData();
            StageProgressManager.Instance.LoadData();
        }

        /// <summary>
        /// 是否需要新账号初始化：尚无玩家目录，或初始化日志仍存在。
        /// </summary>
        public static bool IsNewAccount()
        {
            return BinaryDataManager.Instance.FileExists(InitializationJournalFolder, InitializationJournalName)
                || BinaryDataManager.Instance.FileExists(InitializationJournalFolder, LegacyJournalName)
                || !BinaryDataManager.Instance.FolderExists(PlayerDataRoot);
        }

        /// <summary>验证 Lua 初始清单，保存计划，再清空各域并发放。中断后复用已保存的计划。</summary>
        public static async Task EnsureNewAccountDefaultsAsync()
        {
            if (!IsNewAccount()) return;

            BinaryDataManager files = BinaryDataManager.Instance;
            NewAccountPlan plan;
            if (files.FileExists(InitializationJournalFolder, InitializationJournalName))
            {
                plan = files.Load<NewAccountPlan>(InitializationJournalFolder, InitializationJournalName)
                    ?? throw new InvalidOperationException("新账号发放日志不可读。");
            }
            else
            {
                string legacyCurrency = null;
                if (files.FileExists(InitializationJournalFolder, LegacyJournalName))
                    legacyCurrency = files.Load<string>(InitializationJournalFolder, LegacyJournalName)
                        ?? throw new InvalidOperationException("旧版新账号日志不可读。");

                LuaService lua = LuaService.Instance;
                byte[] source = await lua.LoadSourceAsync(InitializationScript);
                using LuaTable script = lua.LoadInstance(source, InitializationScript);
                plan = ReadGrants(script, legacyCurrency);
            }

            await ValidateGrantsAsync(plan);
            if (!IsNewAccount()) return;
            files.Save(InitializationJournalFolder, InitializationJournalName, plan);
            CharacterProgressionManager.DiscardInterruptedOp();
            files.WipeFolder(PlayerDataRoot);
            ReloadAll();

            InventoryManager bag = InventoryManager.Instance;
            CharacterWarehouseManager warehouse = CharacterWarehouseManager.Instance;
            bag.BeginBatch();
            warehouse.BeginBatch();
            try
            {
                foreach (string unitId in plan.CharacterIds)
                    if (!warehouse.AddCharacter(unitId))
                        throw new InvalidOperationException($"新账号角色发放失败：{unitId}。");
                foreach (var item in plan.Items)
                    if (!bag.AddItem(item.Key, item.Value))
                        throw new InvalidOperationException($"新账号物品发放失败：{item.Key}。");
            }
            finally
            {
                bag.FinishBatch();
                warehouse.FinishBatch();
            }

            SaveAll();
            files.Delete(InitializationJournalFolder, LegacyJournalName);
            files.Delete(InitializationJournalFolder, InitializationJournalName);
        }

        /// <summary>从脚本解析角色和物品，兼容已开始的旧版货币发放。</summary>
        private static NewAccountPlan ReadGrants(LuaTable script, string legacyCurrency)
        {
            var plan = new NewAccountPlan();
            using (LuaTable characters = script.Get<LuaTable>("characters"))
            {
                if (characters == null) throw new FormatException("新账号脚本缺少 characters。");
                for (int i = 1; i <= characters.Length; i++)
                    plan.CharacterIds.Add(characters.Get<int, string>(i));
            }

            using (LuaTable items = script.Get<LuaTable>("items"))
            {
                if (items == null) throw new FormatException("新账号脚本缺少 items。");
                items.ForEach<string, double>((id, amount) => plan.Items.Add(id, GrantCount(amount)));
            }

            string currency = legacyCurrency ?? script.Get<string>("currencyId");
            if (string.IsNullOrWhiteSpace(currency)) throw new FormatException("新账号初始货币 ID 无效。");
            long count = GrantCount(script.Get<double>("currencyCount"));
            if (plan.Items.TryGetValue(currency, out long otherCount)) count = checked(count + otherCount);
            plan.Items[currency] = count;
            return plan;
        }

        /// <summary>读取可由 Lua 数字精确表示的正整数物品数量。</summary>
        private static long GrantCount(double amount)
        {
            if (amount < 1 || amount > 9007199254740991d || amount != Math.Truncate(amount))
                throw new FormatException("新账号物品数量必须为正整数。");
            return (long)amount;
        }

        /// <summary>写盘前用正式表确认角色、物品和数量有效。</summary>
        private static async Task ValidateGrantsAsync(NewAccountPlan plan)
        {
            var characters = await DataTableManager.Instance.LoadTableAsync<CharacterRow, string>("CharacterTable");
            var items = await DataTableManager.Instance.LoadTableAsync<ItemRow, string>("ItemTable");
            if (characters == null || items == null || plan.CharacterIds == null || plan.Items == null)
                throw new InvalidOperationException("新账号发放需要有效清单、角色表和物品表。");

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string unitId in plan.CharacterIds)
                if (string.IsNullOrWhiteSpace(unitId) || !seen.Add(unitId) || !characters.TryGet(unitId, out _))
                    throw new InvalidOperationException($"新账号角色 ID 无效或重复：{unitId}。");
            foreach (var item in plan.Items)
                if (string.IsNullOrWhiteSpace(item.Key) || item.Value <= 0 || !items.TryGet(item.Key, out _))
                    throw new InvalidOperationException($"新账号物品无效：{item.Key}。");
        }
    }

    /// <summary>中断后可恢复的新账号发放清单。</summary>
    [MessagePackObject]
    public sealed class NewAccountPlan
    {
        [Key(0)] public List<string> CharacterIds = new List<string>();
        [Key(1)] public Dictionary<string, long> Items = new Dictionary<string, long>(StringComparer.Ordinal);
    }
}
