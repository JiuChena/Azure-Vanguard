using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Core.Base
{
    /// <summary>定义可加入启动列表的配置步骤。</summary>
    public abstract class PreloadStepDefinitionSO : ScriptableObject
    {
        /// <summary>执行当前步骤，并在有中间进度时将其上报给启动服务。</summary>
        /// <param name="reportProgress">当前步骤的进度回调，由启动服务传入且非空。完成一半时传入 0.5，无需显示中间进度时可以不调用。</param>
        /// <returns>当前步骤的执行任务。成功完成后进入下一步，未处理的异常由启动服务记录。</returns>
        public abstract Task RunAsync(Action<float> reportProgress);
    }
}
