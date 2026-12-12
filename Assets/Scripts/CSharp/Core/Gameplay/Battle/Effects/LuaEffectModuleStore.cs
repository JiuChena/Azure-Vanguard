using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Core.Gear;
using UnityEngine;
using XLua;

namespace Framework.Gameplay.Battle
{
    /// <summary>预加载效果Lua模块并按通用或战斗作用域释放。</summary>
    public sealed class LuaEffectModuleStore : IDisposable
    {
        private const string CommonPrefix = "Effects/Common/"; // 未显式指定通用集合时采用的默认前缀。
        private readonly LuaEnv environment; // 外部持有的Lua环境。
        private readonly Func<string, Task<byte[]>> loadSource; // 脚本键到内容的异步来源。
        private readonly Dictionary<string, LuaTable> modules = new Dictionary<string, LuaTable>(StringComparer.Ordinal); // 脚本键到模块表。
        private readonly HashSet<string> commonKeys = new HashSet<string>(StringComparer.Ordinal); // 常驻模块键。
        private readonly List<ResourceLease<TextAsset>> loadingLeases = new List<ResourceLease<TextAsset>>(); // 本批加载完成前持有的租约。
        private bool preparing; // 阻止并发准备复用批次状态。
        private bool disposed; // 仓库释放状态。
        private int generation; // 使已清理战斗的迟到加载失效。
        private const string ModuleScope = @"
            local battle = CS.Framework.Gameplay.Battle
            local stat = CS.Framework.Gameplay.Abilities.Stat
            local function copy(source)
                if source == nil then return nil end
                local result = {}
                for key, value in pairs(source) do result[key] = value end
                return result
            end
            return {
                CS = { Framework = { Gameplay = {
                    Battle = { LuaEffectApi = battle.LuaEffectApi, LuaEffectActivation = battle.LuaEffectActivation,
                        BattleDamageKind = battle.BattleDamageKind },
                    Abilities = { Stat = { StatType = stat.StatType,
                        StatModifier = { ModifierType = stat.StatModifier.ModifierType } } }
                } } },
                pairs = pairs, ipairs = ipairs, next = next, type = type, tostring = tostring, tonumber = tonumber,
                assert = assert, error = error, pcall = pcall, xpcall = xpcall, select = select,
                setmetatable = setmetatable, getmetatable = getmetatable, rawget = rawget, rawset = rawset,
                math = copy(math), string = copy(string), table = copy(table), utf8 = copy(utf8), coroutine = copy(coroutine)
            }";

        /// <summary>创建独立模块仓库并绑定脚本源。</summary>
        /// <param name="environment">调用方持有的Lua环境。</param>
        /// <param name="loadSource">异步获取脚本字节；空时使用Addressables。</param>
        public LuaEffectModuleStore(LuaEnv environment, Func<string, Task<byte[]>> loadSource = null)
        {
            this.environment = environment ?? throw new ArgumentNullException(nameof(environment));
            this.loadSource = loadSource ?? LoadAddressableAsync;
        }

        /// <summary>原子准备本批脚本；任一失败时释放本批新加载的模块。</summary>
        /// <param name="keys">效果表中的脚本键。</param>
        /// <param name="common">通用脚本键集合；空时按默认路径前缀判定。</param>
        /// <returns>全部模块准备完成的任务。</returns>
        public async Task PrepareAsync(IEnumerable<string> keys, IEnumerable<string> common = null)
        {
            if (disposed) throw new ObjectDisposedException(nameof(LuaEffectModuleStore));
            if (preparing) throw new InvalidOperationException("效果脚本正在准备中。");
            if (keys == null) throw new ArgumentNullException(nameof(keys));
            preparing = true;
            int expectedGeneration = generation;
            var pending = new Dictionary<string, LuaTable>(StringComparer.Ordinal);
            try
            {
                var requestedCommon = common == null ? new HashSet<string>(StringComparer.Ordinal) : new HashSet<string>(common, StringComparer.Ordinal);
                foreach (string key in keys)
                {
                    if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException("效果脚本键为空。", nameof(keys));
                    if (common == null && key.StartsWith(CommonPrefix, StringComparison.Ordinal)) requestedCommon.Add(key);
                    if (modules.ContainsKey(key) || pending.ContainsKey(key)) continue;
                    byte[] source = await loadSource(key);
                    if (disposed || generation != expectedGeneration) throw new InvalidOperationException("战斗已清理，脚本准备取消。");
                    if (source == null || source.Length == 0) throw new InvalidOperationException($"效果脚本为空：{key}");
                    object[] result;
                    using (var scope = (LuaTable)environment.DoString(ModuleScope, "@effect_scope")[0])
                        result = environment.DoString(source, "@" + key, scope);
                    if (result.Length != 1 || !(result[0] is LuaTable module))
                    {
                        foreach (object value in result) if (value is LuaBase reference) reference.Dispose();
                        throw new InvalidOperationException($"效果脚本必须返回一个模块表：{key}");
                    }
                    try
                    {
                        using (LuaFunction create = module.Get<LuaFunction>("create"))
                        using (LuaFunction activate = module.Get<LuaFunction>("activate"))
                            if (create == null || activate == null)
                                throw new InvalidOperationException($"效果脚本缺少create或activate：{key}");
                        pending.Add(key, module);
                    }
                    catch
                    {
                        module.Dispose();
                        throw;
                    }
                }
                foreach (var pair in pending) modules.Add(pair.Key, pair.Value);
                pending.Clear();
                foreach (string key in requestedCommon)
                    if (modules.ContainsKey(key)) commonKeys.Add(key);
            }
            finally
            {
                foreach (var pair in pending) pair.Value.Dispose();
                foreach (ResourceLease<TextAsset> lease in loadingLeases) lease.Dispose();
                loadingLeases.Clear();
                preparing = false;
            }
        }

        /// <summary>取得已准备的模块；模块表由仓库持有，调用方不得释放。</summary>
        /// <param name="key">效果脚本键。</param>
        /// <returns>已准备的模块表。</returns>
        public LuaTable Get(string key)
        {
            if (disposed) throw new ObjectDisposedException(nameof(LuaEffectModuleStore));
            if (!modules.TryGetValue(key, out LuaTable module)) throw new InvalidOperationException($"效果脚本未准备：{key}");
            return module;
        }

        /// <summary>判断模块是否属于通用常驻集合。</summary>
        /// <param name="key">脚本键。</param>
        /// <returns>模块已登记为通用时返回真。</returns>
        public bool IsCommon(string key) => commonKeys.Contains(key);

        /// <summary>战斗实例清理后释放专属模块；通用模块留存。</summary>
        public void ClearBattle()
        {
            if (disposed) return;
            generation++;
            var removed = new List<string>();
            foreach (var pair in modules)
            {
                if (commonKeys.Contains(pair.Key)) continue;
                pair.Value.Dispose();
                removed.Add(pair.Key);
            }
            foreach (string key in removed) modules.Remove(key);
            environment.FullGc();
            environment.Tick();
        }

        /// <summary>释放全部模块；Lua环境仍由调用方关闭。</summary>
        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            generation++;
            foreach (var pair in modules) pair.Value.Dispose();
            modules.Clear();
            commonKeys.Clear();
            environment.FullGc();
            environment.Tick();
        }

        /// <summary>通过项目资源管理器读取唯一地址并归还租约。</summary>
        /// <param name="key">效果脚本键。</param>
        /// <returns>脚本字节。</returns>
        private async Task<byte[]> LoadAddressableAsync(string key)
        {
            ResourceLease<TextAsset> lease = await AddressableManager.Instance.AcquireAssetAsync<TextAsset>(key);
            loadingLeases.Add(lease);
            return lease.Asset.bytes;
        }
    }
}
