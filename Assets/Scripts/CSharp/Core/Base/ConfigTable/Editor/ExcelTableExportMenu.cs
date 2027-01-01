using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Core.Base.Editor
{
    /// <summary>在 Unity 编辑器中调用项目的 Excel 全量导出工具。</summary>
    internal static class ExcelTableExportMenu
    {
        private const string MenuPath = "Tools/Export Excel Tables";
        private const string ProjectPath = "Tools/ExcelTableExporter/ExcelTableExporter.csproj";
        private static bool exporting;

        [MenuItem(MenuPath, true)]
        private static bool CanExport()
        {
            return !exporting && !EditorApplication.isCompiling && !EditorApplication.isPlayingOrWillChangePlaymode;
        }

        /// <summary>批量导出成功后刷新资源并请求重新编译，清除上一轮读表缓存。</summary>
        [MenuItem(MenuPath)]
        private static async void ExportAll()
        {
            if (!CanExport()) return;

            exporting = true;
            int progress = Progress.Start("Export Excel Tables", "Exporting .bytes and .json", Progress.Options.Indefinite);
            bool success = false;
            try
            {
                string root = Directory.GetParent(Application.dataPath).FullName;
                var result = await Task.Run(() => RunExporter(root));
                if (result.exitCode != 0)
                {
                    Debug.LogError($"[ExcelTableExporter] Export failed (exit {result.exitCode}).\n{result.output}");
                    return;
                }

                AssetDatabase.Refresh();
                CompilationPipeline.RequestScriptCompilation();
                success = true;
                Debug.Log($"[ExcelTableExporter] Export complete. Assets refreshed and script compilation requested.\n{result.output}");
            }
            catch (Exception exception)
            {
                Debug.LogError($"[ExcelTableExporter] {exception.Message}");
            }
            finally
            {
                Progress.Finish(progress, success ? Progress.Status.Succeeded : Progress.Status.Failed);
                exporting = false;
            }
        }

        /// <summary>在后台启动导出器，同时读取两路输出，避免错误信息过多时阻塞进程。</summary>
        /// <param name="root">Unity 工程根目录。</param>
        /// <returns>导出器退出码和完整的校验信息。</returns>
        private static (int exitCode, string output) RunExporter(string root)
        {
            if (!File.Exists(Path.Combine(root, ProjectPath)))
                throw new FileNotFoundException($"Missing exporter project: {ProjectPath}");

            var options = new ProcessStartInfo
            {
                FileName = "dotnet",
                Arguments = $"run --project \"{ProjectPath}\"",
                WorkingDirectory = root,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };

            using var process = new Process { StartInfo = options };
            try
            {
                process.Start();
            }
            catch (System.ComponentModel.Win32Exception exception)
            {
                throw new InvalidOperationException($"Cannot start dotnet. Check the .NET 9 SDK and PATH. {exception.Message}", exception);
            }

            Task<string> output = process.StandardOutput.ReadToEndAsync();
            Task<string> errors = process.StandardError.ReadToEndAsync();
            process.WaitForExit();
            return (process.ExitCode, (output.Result + Environment.NewLine + errors.Result).Trim());
        }
    }
}
