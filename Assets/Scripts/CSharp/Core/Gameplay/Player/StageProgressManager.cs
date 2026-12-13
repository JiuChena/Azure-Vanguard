using System;
using System.Collections.Generic;
using Core.Gear;

namespace Framework.Gameplay.Player
{
    /// <summary>从低到高的关卡评级；None 表示无评级，不代表未通关。</summary>
    public enum StageRank
    {
        None = 0,
        C = 1,
        B = 2,
        A = 3,
        S = 4
    }

    /// <summary>保存每关的通关状态和历史最高评级。</summary>
    public sealed class StageProgressManager
    {
        // Save domain and file under the standard player data root.
        private const string SaveFolder = "PlayerData/StageProgress";
        private const string SaveFileName = "Ranks";

        // 只有已通关的关卡会写入；值为 None 时表示已通关但无评级。
        private Dictionary<string, int> bestRanks;

        public static StageProgressManager Instance { get; } = new StageProgressManager();

        private StageProgressManager() { }

        /// <summary>按关卡表阈值评定守点剩余血量，不对百分比取整。</summary>
        /// <param name="remainingHp">守点剩余血量。</param>
        /// <param name="maxHp">守点血量上限。</param>
        /// <param name="thresholds">按 S、A、B、C 排列且已校验的百分比。</param>
        /// <returns>达到的最高评级；未达到 C 时返回 None。</returns>
        public static StageRank EvaluateRank(int remainingHp, int maxHp, IReadOnlyList<int> thresholds)
        {
            if (remainingHp <= 0 || maxHp <= 0 || thresholds == null || thresholds.Count != 4) return StageRank.None;
            long scaledHp = (long)remainingHp * 100;
            for (int index = 0; index < thresholds.Count; index++)
            {
                if (scaledHp >= (long)maxHp * thresholds[index]) return (StageRank)((int)StageRank.S - index);
            }
            return StageRank.None;
        }

        /// <summary>查询是否通关，不要求取得评级。</summary>
        /// <param name="stageId">关卡表主键。</param>
        /// <returns>存在通关记录时返回 true。</returns>
        public bool IsCleared(string stageId)
        {
            if (string.IsNullOrWhiteSpace(stageId)) return false;
            if (bestRanks == null) LoadData();
            return bestRanks.TryGetValue(stageId, out int rank) && rank >= (int)StageRank.None && rank <= (int)StageRank.S;
        }

        /// <summary>Reads the best completed result for the specified stage.</summary>
        /// <param name="stageId">Stage table ID.</param>
        /// <returns>The saved grade, or None if there is no valid record.</returns>
        public StageRank GetBestRank(string stageId)
        {
            if (string.IsNullOrWhiteSpace(stageId)) return StageRank.None;
            if (bestRanks == null) LoadData();
            return bestRanks.TryGetValue(stageId, out int rank) && rank >= (int)StageRank.C && rank <= (int)StageRank.S
                ? (StageRank)rank
                : StageRank.None;
        }

        /// <summary>只在胜利时调用；保存首次通关或更高评级。</summary>
        /// <param name="stageId">关卡表主键。</param>
        /// <param name="rank">胜利评级；None 也可记录通关。</param>
        public void RecordClear(string stageId, StageRank rank)
        {
            int grade = (int)rank;
            if (string.IsNullOrWhiteSpace(stageId) || grade < (int)StageRank.None || grade > (int)StageRank.S) return;
            if (bestRanks == null) LoadData();
            if (bestRanks.TryGetValue(stageId, out int previous) && previous <= (int)StageRank.S && previous >= grade) return;

            // 写盘成功后再公布新纪录，避免选关界面显示未保存的通关结果。
            var updated = new Dictionary<string, int>(bestRanks, StringComparer.Ordinal) { [stageId] = grade };
            BinaryDataManager.Instance.Save(SaveFolder, SaveFileName, updated);
            bestRanks = updated;
        }

        /// <summary>Saves the loaded records through the standard binary save service.</summary>
        public void SaveData()
        {
            if (bestRanks == null || bestRanks.Count == 0) return;
            BinaryDataManager.Instance.Save(SaveFolder, SaveFileName, bestRanks);
        }

        /// <summary>Reloads records from disk or initializes an empty stage history for older saves.</summary>
        public void LoadData()
        {
            bestRanks = BinaryDataManager.Instance.Load<Dictionary<string, int>>(SaveFolder, SaveFileName)
                ?? new Dictionary<string, int>(StringComparer.Ordinal);
        }
    }
}
