using System;
using System.Collections.Generic;
using Core.Gear;
using UnityEngine;

namespace Framework.Gameplay.Inventory
{
    /// <summary>
    /// 全局背包管理器：物品增删查的唯一入口与唯一存档者，变更即保存并广播 BagUpdated 事件。
    /// 物品 ID 为字符串（v2 存档格式），与 ItemTable 主键对齐。
    /// </summary>
    public class InventoryManager
    {
        // 存档相对 Data/ 的子目录
        private const string SaveFolder = "PlayerData/Inventory/";

        // 存档文件名（不含扩展名）
        private const string SaveFileName = "Bag";

        private static InventoryManager instance;
        public static InventoryManager Instance => instance ??= new InventoryManager();

        // 背包存档数据
        private InventoryData data;

        private InventoryManager()
        {
            LoadData();
        }

        #region 查询

        /// <summary>
        /// 查询指定物品的持有数量。
        /// </summary>
        /// <param name="itemId">物品 ID，与物品配置表主键对齐。</param>
        /// <returns>持有数量；未拥有返回 0。</returns>
        public long GetCount(string itemId)
        {
            var entry = FindEntry(itemId);
            return entry?.count ?? 0;
        }

        /// <summary>
        /// 判断指定物品持有量是否达到要求数量。
        /// </summary>
        /// <param name="itemId">物品 ID。</param>
        /// <param name="amount">要求的数量，应传入正数。</param>
        /// <returns>持有量大于等于要求量返回 true，否则 false。</returns>
        public bool HasEnough(string itemId, long amount)
        {
            return GetCount(itemId) >= amount;
        }

        /// <summary>
        /// 获取全部物品条目的只读快照。
        /// </summary>
        /// <returns>只读视图；外部不得修改，写操作一律走本管理器。</returns>
        public IReadOnlyList<ItemStack> Snapshot()
        {
            return data.items.AsReadOnly();
        }

        #endregion

        #region 增删

        /// <summary>
        /// 增加指定物品数量；自动累加到既有条目，无则新增条目。
        /// </summary>
        /// <param name="itemId">物品 ID，必须非空。</param>
        /// <param name="count">增加的数量，必须为正数。</param>
        /// <returns>成功返回 true；参数非法返回 false 且无副作用。</returns>
        public bool AddItem(string itemId, long count)
        {
            // 校验参数，非法入参视为调用方错误
            if (string.IsNullOrEmpty(itemId) || count <= 0)
            {
                Debug.LogError($"背包增加物品参数无效：itemId={itemId}, count={count}");
                return false;
            }

            // 累加到既有条目，无则新增
            var entry = FindEntry(itemId);
            if (entry == null) data.items.Add(new ItemStack { itemId = itemId, count = count });
            else entry.count += count;

            // 变更即保存并广播
            NotifyChanged();
            return true;
        }

        /// <summary>
        /// 扣除指定物品数量；数量不足时整体失败，不做部分扣除（原子操作）。
        /// </summary>
        /// <param name="itemId">物品 ID，必须非空。</param>
        /// <param name="count">扣除的数量，必须为正数。</param>
        /// <returns>成功返回 true；数量不足或参数非法返回 false 且无副作用。</returns>
        public bool TryRemove(string itemId, long count)
        {
            // 校验参数，非法入参视为调用方错误
            if (string.IsNullOrEmpty(itemId) || count <= 0)
            {
                Debug.LogError($"背包扣除物品参数无效：itemId={itemId}, count={count}");
                return false;
            }

            // 数量不足时整体失败
            var entry = FindEntry(itemId);
            if (entry == null || entry.count < count) return false;

            // 扣除并清理归零条目
            entry.count -= count;
            if (entry.count == 0) data.items.Remove(entry);

            // 变更即保存并广播
            NotifyChanged();
            return true;
        }

        #endregion

        #region 批量提交（养成事务）

        //批量域深度：>0 时变更只标脏不落盘不出广播，域闭合统一提交一次
        private int batchDepth;

        //批量域内发生过变更
        private bool batchDirty;

        /// <summary>开启批量提交域：域内变更不落盘不出广播，EndBatch 统一提交（养成事务用，可嵌套）。</summary>
        public void BeginBatch()
        {
            batchDepth++;
        }

        /// <summary>关闭批量提交域：有脏数据时统一落盘并广播一次；无配对 BeginBatch 时报错忽略。</summary>
        public void EndBatch()
        {
            if (FinishBatch()) NotifyChanged();
        }

        // 养成操作先关闭两个批次，再统一保存和通知。
        internal bool FinishBatch()
        {
            if (batchDepth <= 0)
            {
                Debug.LogError("[InventoryManager] EndBatch 无配对 BeginBatch，忽略");
                return false;
            }

            batchDepth--;
            if (batchDepth != 0 || !batchDirty) return false;
            batchDirty = false;
            return true;
        }

        /// <summary>内部数据引用（养成事务快照专用，调用方只做序列化，不得改动）。</summary>
        public InventoryData SnapshotData()
        {
            return data;
        }

        /// <summary>整份数据替换（养成事务回滚/启动恢复专用）：替换后按当前批量域状态落盘广播。</summary>
        public void RestoreData(InventoryData restored)
        {
            RestoreSnapshot(restored);
            NotifyChanged();
        }

        internal void RestoreSnapshot(InventoryData restored)
        {
            data = restored ?? new InventoryData();
            Normalize();
        }

        #endregion

        #region 持久化

        /// <summary>
        /// 将当前背包数据序列化到本地文件。
        /// </summary>
        public void SaveData()
        {
            BinaryDataManager.Instance.Save(SaveFolder, SaveFileName, data);
        }

        /// <summary>养成提交和回滚都要同步两份存档，避免单独退回扣费前的背包。</summary>
        internal static void SaveCheckpoint(InventoryData snapshot) =>
            BinaryDataManager.Instance.SaveCheckpoint(SaveFolder, SaveFileName, snapshot);

        /// <summary>仅缺档或明确识别出的旧版整数物品背包允许初始化为空。</summary>
        public void LoadData()
        {
            if (!BinaryDataManager.Instance.TryLoad(SaveFolder, SaveFileName, out InventoryData loaded,
                out BinaryLoadStatus status, out byte[] unrecognized) && status != BinaryLoadStatus.Missing)
            {
                if (unrecognized == null || !IsLegacyBag(unrecognized))
                    throw new System.IO.InvalidDataException("背包存档无法安全恢复，已停止加载。");
                Debug.LogWarning("旧版背包使用整数物品 ID，按 v2 迁移规则初始化空背包。");
            }

            // 防御外部或旧档产生的脏数据
            data = loaded ?? new InventoryData();
            Normalize();
        }

        /// <summary>校验完整的 v1 结构，截断、未知版本和普通读取异常不能触发旧档重置。</summary>
        private static bool IsLegacyBag(byte[] bytes)
        {
            try
            {
                var reader = new MessagePack.MessagePackReader(bytes);
                if (reader.ReadArrayHeader() != 2 || reader.ReadInt32() != 1) return false;
                int count = reader.ReadArrayHeader();
                for (int i = 0; i < count; i++)
                {
                    if (reader.ReadArrayHeader() != 2) return false;
                    reader.ReadInt32();
                    reader.ReadInt64();
                }
                return reader.End;
            }
            catch (Exception e) when (e is MessagePack.MessagePackSerializationException
                || e is System.IO.EndOfStreamException || e is OverflowException) { return false; }
        }

        #endregion

        #region Private

        /// <summary>
        /// 查找指定物品的条目。
        /// </summary>
        /// <param name="itemId">物品 ID。</param>
        /// <returns>对应条目；不存在返回 null。</returns>
        private ItemStack FindEntry(string itemId)
        {
            for (var i = 0; i < data.items.Count; i++)
            {
                if (data.items[i].itemId == itemId) return data.items[i];
            }

            return null;
        }

        /// <summary>
        /// 加载后清理：合并同 ID 重复条目并剔除无效条目，保证同一物品只占一条。
        /// </summary>
        private void Normalize()
        {
            // itemId → 首个有效条目的索引
            var firstIndex = new Dictionary<string, int>();
            for (var i = 0; i < data.items.Count; i++)
            {
                var entry = data.items[i];
                if (string.IsNullOrEmpty(entry.itemId) || entry.count <= 0) continue;

                // 同 ID 重复条目合并进首个条目
                if (firstIndex.TryGetValue(entry.itemId, out var master))
                {
                    data.items[master].count += entry.count;
                    entry.count = 0;
                }
                else firstIndex.Add(entry.itemId, i);
            }

            // 剔除脏数据与已合并条目
            data.items.RemoveAll(e => string.IsNullOrEmpty(e.itemId) || e.count <= 0);
        }

        /// <summary>
        /// 变更后的统一出口：批量域内只标脏（EndBatch 统一提交），域外即改即存并广播 BagUpdated 事件。
        /// </summary>
        private void NotifyChanged()
        {
            if (batchDepth > 0)
            {
                batchDirty = true;
                return;
            }

            SaveData();
            EventCenter.Instance.SetEventTrigger(EventNames.BagUpdated);
        }

        #endregion
    }
}
