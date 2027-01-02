using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Core.Base
{
    /// <summary>按区间执行启动步骤，按照步骤数量等分区间进度。</summary>
    public sealed class PreloaderService
    {
        private readonly PreloadStepDefinitionSO[] steps;

        /// <summary>创建启动步骤执行器。调用方决定如何划分阶段和展示进度。</summary>
        /// <param name="steps">按运行顺序排列的启动步骤。</param>
        public PreloaderService(PreloadStepDefinitionSO[] steps)
        {
            this.steps = steps ?? throw new ArgumentNullException(nameof(steps));
        }

        /// <summary>
        /// 等待 Addressables 初始化并校验结果，结束后释放本次初始化句柄。
        /// </summary>
        /// <returns>初始化成功时完成的任务，初始化失败时传播异常。</returns>
        public static async Task InitializeAddressablesAsync()
        {
            var initialization = Addressables.InitializeAsync(false);
            try
            {
                await initialization.Task;
                if (initialization.Status != AsyncOperationStatus.Succeeded)
                    throw initialization.OperationException ?? new InvalidOperationException("Addressables 初始化失败。");
            }
            finally
            {
                if (initialization.IsValid()) Addressables.Release(initialization);
            }
        }

        /// <summary>
        /// 顺序运行指定区间的启动步骤，把每个步骤的局部进度折算成当前区间的进度。
        /// </summary>
        /// <param name="start">第一个步骤的索引，可以等于结束索引。</param>
        /// <param name="end">区间的结束索引，不包含该索引对应的步骤。</param>
        /// <param name="reportProgress">接收 0 到 1 的区间进度，为空时省略上报。</param>
        /// <returns>区间执行完毕时完成的任务，步骤抛出的异常交给启动入口记录。</returns>
        public async Task RunStepsAsync(int start, int end, Action<float> reportProgress = null)
        {
            if (start < 0 || start > steps.Length) throw new ArgumentOutOfRangeException(nameof(start));
            if (end < start || end > steps.Length) throw new ArgumentOutOfRangeException(nameof(end));

            // 给区间内每个列表位置分配相同的进度份额，跳过未配置的步骤。
            int count = end - start;
            for (int i = start; i < end; i++)
            {
                PreloadStepDefinitionSO definition = steps[i];
                if (definition == null)
                {
                    reportProgress?.Invoke((i - start + 1f) / count);
                    continue;
                }

                int index = i - start;
                await definition.RunAsync(
                    fraction => reportProgress?.Invoke((index + Mathf.Clamp01(fraction)) / count));
                reportProgress?.Invoke((index + 1f) / count);
            }

            if (count == 0) reportProgress?.Invoke(1f);
        }
    }
}
