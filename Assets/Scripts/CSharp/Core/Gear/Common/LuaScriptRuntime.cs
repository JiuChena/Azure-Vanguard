using System;
using UnityEngine;
using XLua;

namespace Core.Gear
{
    /// <summary>为挂载组件和行为回调加载独立的 Lua 脚本实例。</summary>
    internal static class LuaScriptRuntime
    {
        // 行为回调和挂载组件使用同一个主线程虚拟机。
        private static LuaEnv environment;

        /// <summary>首次执行 Lua 时建立虚拟机。</summary>
        internal static LuaEnv Environment => environment ??= new LuaEnv();

        /// <summary>执行脚本并返回作为 self 的实例表。</summary>
        /// <param name="script">返回 Lua 表的脚本文本。</param>
        /// <returns>调用方负责释放的独立实例表。</returns>
        internal static LuaTable LoadInstance(TextAsset script)
        {
            LuaEnv env = Environment;
            using LuaTable scope = env.NewTable();
            using LuaTable metaTable = env.NewTable();
            metaTable.Set("__index", env.Global);
            scope.Set("_G", scope);
            scope.SetMetaTable(metaTable);

            object[] results = env.DoString(script.bytes, "@" + script.name, scope);
            LuaTable instance = results.Length > 0 ? results[0] as LuaTable : null;
            foreach (object result in results)
                if (result is LuaBase reference && !ReferenceEquals(reference, instance)) reference.Dispose();
            return instance ?? throw new InvalidOperationException("脚本必须返回一个 Lua 表。");
        }
    }
}
