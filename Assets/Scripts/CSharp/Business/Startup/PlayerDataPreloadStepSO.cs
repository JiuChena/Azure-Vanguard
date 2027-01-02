using Core.Base;
using System;
using System.Threading.Tasks;
using Business.Gameplay.Player;
using Business.Gameplay.Progression;
using UnityEngine;

namespace Business.Startup
{
    /// <summary>在启动阶段准备当前账号的玩家数据。</summary>
    [CreateAssetMenu(fileName = "PlayerDataPreload", menuName = "Game/Startup/Player Data")]
    public sealed class PlayerDataPreloadStepSO : PreloadStepDefinitionSO
    {
        /// <summary>初始化新账号的数据，或恢复已有账号中断的培养操作。</summary>
        /// <param name="reportProgress">启动服务传入的进度回调，本步骤由启动服务在执行完毕后统一上报。</param>
        /// <returns>账号数据准备完毕时完成的任务。</returns>
        public override async Task RunAsync(Action<float> reportProgress)
        {
            // 按账号是否已初始化选择数据准备流程。
            if (PlayerDataCenter.IsNewAccount())
                await PlayerDataCenter.EnsureNewAccountDefaultsAsync();
            else
                CharacterProgressionManager.RecoverInterruptedOp();
        }
    }
}
