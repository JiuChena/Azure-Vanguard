using Core.Base;
using System;
using System.Threading.Tasks;
using Business.Gameplay.Battle;
using Business.Gameplay.Item;
using Business.Gameplay.Progression;
using Business.Gameplay.Unit;
using UnityEngine;

namespace Business.Startup
{
    /// <summary>在启动阶段预热常用业务配置表。</summary>
    [CreateAssetMenu(fileName = "ConfigPrewarm", menuName = "Game/Startup/Config Prewarm")]
    public sealed class ConfigPrewarmStepSO : PreloadStepDefinitionSO
    {
        /// <summary>按清单预热配置缓存，单项失败时记录错误并结束本步骤。</summary>
        /// <param name="reportProgress">非空进度回调，每项成功后上报已完成项所占比例。</param>
        /// <returns>预热全部完成或记录加载失败时完成的任务。</returns>
        public override async Task RunAsync(Action<float> reportProgress)
        {
            // 选取启动时常用的配置表，角色成长整表和关卡表仍由各业务按需加载。
            ConfigLoader tables = ConfigLoader.Instance;
            Func<Task>[] warmups =
            {
                () => tables.LoadTableAsync<ItemRow, string>("ItemTable"),
                () => tables.LoadTableAsync<CharacterLevelRow, int>("CharacterLevelTable"),
                () => tables.LoadTableAsync<CharacterRow, string>("CharacterTable"),
                () => tables.LoadTableAsync<WeaponRow, string>("WeaponTable"),
                () => tables.LoadTableAsync<BreakthroughRow, string>("BreakthroughTable"),
                () => tables.LoadTableAsync<WeaponLevelRow, int>("WeaponLevelTable"),
                () => tables.LoadTableAsync<TrinketRow, string>("TrinketTable"),
                () => tables.LoadTableAsync<EnsembleRow, string>("EnsembleTable"),
                () => SkillDataLibrary.EnsureLoadedAsync(),
                () => tables.LoadTableAsync<CharacterSkillLevelRow, int>("CharacterSkillLevelTable"),
                () => EffectDataLibrary.EnsureLoadedAsync(),
                () => tables.LoadTableAsync<EnemyRow, string>("EnemyTable"),
            };

            // 逐项加载并上报进度，遇到失败则留给业务在首次查询时重试。
            for (int i = 0; i < warmups.Length; i++)
            {
                try
                {
                    await warmups[i]();
                }
                catch (Exception exception)
                {
                    Debug.LogError($"[ConfigPrewarm] 配置缓存预热失败：{exception}");
                    return;
                }

                reportProgress((i + 1f) / warmups.Length);
            }
        }
    }
}
