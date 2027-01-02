using Core.Base;
using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Integrations.Lua
{
    /// <summary>按配置顺序执行启动用的 Lua 脚本。</summary>
    [CreateAssetMenu(fileName = "LuaPrewarm", menuName = "Framework/Preload/Lua Prewarm")]
    public sealed class LuaPrewarmStepSO : PreloadStepDefinitionSO
    {
        // 启动阶段执行的脚本列表，空项跳过。
        [SerializeField, Tooltip("按从上到下的顺序执行 .lua.txt 脚本的顶层指令。")]
        private TextAsset[] scripts = Array.Empty<TextAsset>();

        /// <summary>通过共享 Lua 服务执行脚本顶层指令，单项失败时记录错误并继续。</summary>
        /// <param name="reportProgress">非空进度回调，每处理一个列表项上报一次，包括空项和失败项。</param>
        /// <returns>脚本列表处理完毕后返回已完成的任务，空列表立即完成。</returns>
        public override Task RunAsync(Action<float> reportProgress)
        {
            // 每个脚本由 Lua 服务在独立作用域中执行并释放返回的 Lua 引用。
            for (int i = 0; i < scripts.Length; i++)
            {
                TextAsset script = scripts[i];
                if (script != null)
                {
                    try
                    {
                        LuaService.Instance.ExecuteScript(script);
                    }
                    catch (Exception exception)
                    {
                        Debug.LogError($"[LuaPrewarm] 第 {i + 1} 项（{script.name}）执行失败：{exception}", this);
                    }
                }

                reportProgress((i + 1f) / scripts.Length);
            }

            return Task.CompletedTask;
        }
    }
}
