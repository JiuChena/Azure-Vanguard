using Core.Base;
using System;
using System.Threading.Tasks;
using UnityEngine;
using XLua;

namespace Integrations.Lua
{
    /// <summary>持有项目主线程共享的 Lua 虚拟机并提供脚本加载入口。</summary>
    public sealed class LuaService
    {
        // 首次执行脚本时创建虚拟机，资料读取可以先于执行。
        public static LuaService Instance { get; } = new LuaService();

        // 项目运行时的唯一虚拟机。
        private LuaEnv environment;
        // 现有主线程更新宿主，供编辑器退出时解绑。
        private PublicMono updateHost;
        // 下次处理 xLua 延迟释放的实时时刻。
        private double nextTickAt;
        // 关闭环境前释放存放在业务静态仓库中的模块和委托。
        internal event Action ReleasingEnvironment;

        /// <summary>单例由项目持有。</summary>
        private LuaService() { }

        /// <summary>取得共享环境。模块仓库可以借用，关闭由服务负责。</summary>
        internal LuaEnv Environment
        {
            get
            {
                // 首次取用时创建环境，运行中借用现有主线程宿主处理延迟释放。
                environment ??= new LuaEnv();
                if (Application.isPlaying && updateHost == null)
                {
                    updateHost = PublicMono.Instance;
                    updateHost.AddListener(Tick);
                }

                return environment;
            }
        }

        #region 脚本与作用域

        /// <summary>在共享环境创建独立表，调用方负责释放。</summary>
        /// <returns>新建的 Lua 表。</returns>
        internal LuaTable NewTable() => Environment.NewTable();

        /// <summary>通过 Addressables 读取脚本字节，调用方可用作用域保留同批资源。</summary>
        /// <param name="address">脚本 TextAsset 的非空 Addressables 地址。</param>
        /// <param name="scope">可选资源组。为空时使用临时组，复制字节后立即释放。</param>
        /// <returns>可用于执行的脚本字节。</returns>
        public async Task<byte[]> LoadSourceAsync(string address, ResourceScope scope = null)
        {
            // 在发起加载前校验地址与资源作用域。
            if (string.IsNullOrWhiteSpace(address)) throw new ArgumentException("Lua 脚本地址为空。", nameof(address));
            if (scope?.IsDisposed == true) throw new ObjectDisposedException(scope.Name);

            // 复制脚本字节，临时使用时随读取完成归还原始文本资源。
            using ResourceScope temporaryScope = scope == null ? new ResourceScope("LuaSource") : null;
            ResourceScope owner = scope ?? temporaryScope;
            var handle = await AssetGroupService.AcquireAssetAsync<TextAsset>(address, owner);
            if (owner.IsDisposed) throw new ObjectDisposedException(owner.Name);
            TextAsset asset = handle.Result;
            if (asset == null || asset.dataSize == 0) throw new InvalidOperationException($"Lua 脚本为空：{address}");
            return asset.bytes;
        }

        /// <summary>执行脚本并返回作为 self 的实例表。</summary>
        /// <param name="script">非空的脚本文本，第一项返回值必须是 Lua 表。</param>
        /// <returns>调用方负责释放的独立实例表。</returns>
        public LuaTable LoadInstance(TextAsset script)
        {
            if (script == null) throw new ArgumentNullException(nameof(script));
            return LoadInstance(script.bytes, script.name);
        }

        /// <summary>以独立作用域执行脚本字节，调用方负责释放返回表。</summary>
        /// <param name="source">非空的脚本字节。</param>
        /// <param name="name">供 Lua 堆栈显示的资源名称或地址。</param>
        /// <returns>脚本返回的实例表。</returns>
        internal LuaTable LoadInstance(byte[] source, string name)
        {
            // 只保留首项返回的实例表，释放其余返回值中的 Lua 引用。
            object[] results = ExecuteInScope(source, name);
            LuaTable instance = results.Length > 0 ? results[0] as LuaTable : null;
            foreach (object result in results)
                if (result is LuaBase reference && !ReferenceEquals(reference, instance)) reference.Dispose();
            return instance ?? throw new InvalidOperationException("脚本必须返回一个 Lua 表。");
        }

        /// <summary>执行脚本的顶层指令，释放脚本返回的 Lua 引用。</summary>
        /// <param name="script">要执行的脚本文本，为空时抛出参数异常。</param>
        public void ExecuteScript(TextAsset script)
        {
            if (script == null) throw new ArgumentNullException(nameof(script));

            foreach (object result in ExecuteInScope(script.bytes, script.name))
                if (result is LuaBase reference) reference.Dispose();
        }

        /// <summary>在独立的全局表中执行脚本并将结果交给调用方。</summary>
        /// <param name="source">非空的脚本字节，由 Lua 环境执行。</param>
        /// <param name="name">Lua 堆栈显示的资源名称或地址，为空时省略名称。</param>
        /// <returns>脚本返回的值，无返回值时为空数组，Lua 引用由调用方释放。</returns>
        private object[] ExecuteInScope(byte[] source, string name)
        {
            // 让脚本可读取共享全局值，并将它看到的 _G 指向本次执行的作用域。
            LuaEnv env = Environment;
            using LuaTable scope = env.NewTable();
            using LuaTable metaTable = env.NewTable();
            metaTable.Set("__index", env.Global);
            scope.Set("_G", scope);
            scope.SetMetaTable(metaTable);

            return env.DoString(source, "@" + name, scope) ?? Array.Empty<object>();
        }

        #endregion

        #region 环境维护与释放

        /// <summary>按实时时钟处理延迟释放，暂停战斗时也运行。</summary>
        private void Tick()
        {
            double now = Time.realtimeSinceStartupAsDouble;
            if (now < nextTickAt) return;
            nextTickAt = now + 1d;
            environment?.Tick();
        }

        /// <summary>关闭 Domain Reload 时清理上一轮遗留的运行环境。</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay() => Instance.ReleaseEnvironment();

#if UNITY_EDITOR
        /// <summary>编辑器销毁运行对象后清理共享环境；程序集重载前释放编辑器探针环境。</summary>
        [UnityEditor.InitializeOnLoadMethod]
        private static void RegisterEditorCleanup()
        {
            UnityEditor.EditorApplication.playModeStateChanged += state =>
            {
                if (state == UnityEditor.PlayModeStateChange.EnteredEditMode) Instance.ReleaseEnvironment();
            };
            UnityEditor.AssemblyReloadEvents.beforeAssemblyReload += Instance.ReleaseEnvironment;
        }
#endif

        /// <summary>清理静态模块和更新回调，再关闭共享环境。</summary>
        private void ReleaseEnvironment()
        {
            // 解绑主线程更新并重置计时，释放环境前通知持有 Lua 引用的模块。
            if (updateHost != null) updateHost.RemoveListener(Tick);
            updateHost = null;
            nextTickAt = 0d;
            if (environment == null) return;

            ReleasingEnvironment?.Invoke();
            ReleasingEnvironment = null;
            environment.Dispose();
            environment = null;
        }

        #endregion
    }
}
