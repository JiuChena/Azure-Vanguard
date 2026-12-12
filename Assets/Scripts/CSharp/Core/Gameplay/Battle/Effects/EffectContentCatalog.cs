using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Framework.Gameplay.Abilities.Buff;
using Framework.Gameplay.Unit;
using XLua;

namespace Framework.Gameplay.Battle
{
    /// <summary>按配置准备Lua效果模块并创建独立效果实例。</summary>
    public static class EffectContentCatalog
    {
        private static readonly HashSet<string> prepared = new HashSet<string>(StringComparer.Ordinal); // 本场专属脚本键。
        private static readonly Dictionary<string, LuaEffectActivate> activators = new Dictionary<string, LuaEffectActivate>(StringComparer.Ordinal); // 模块键到激活委托。
        private static LuaEnv luaEnvironment; // 全局Lua虚拟机。
        private static LuaEffectModuleStore luaModules; // 通用及本场专属模块仓库。
        private static float luaTickElapsed; // 桥接对象释放处理的累计秒数。

        /// <summary>验证已加载模块并发布当前战斗依赖。</summary>
        /// <param name="effectIds">本场角色声明的效果编号。</param>
        public static void Prepare(IEnumerable<int> effectIds)
        {
            if (effectIds == null) throw new ArgumentNullException(nameof(effectIds));
            var pending = new HashSet<string>(StringComparer.Ordinal);
            foreach (int id in effectIds)
            {
                if (!EffectDataLibrary.TryGet(id, out EffectRow row)) throw new InvalidOperationException($"效果定义不存在：{id}");
                luaModules.Get(row.ScriptKey);
                pending.Add(row.ScriptKey);
            }
            foreach (string key in pending) prepared.Add(key);
        }

        /// <summary>预加载通用模块及本场角色声明的专属模块。</summary>
        /// <param name="effectIds">本场角色声明的效果编号。</param>
        /// <returns>模块准备完成时结束的任务。</returns>
        public static async Task PrepareAsync(IEnumerable<int> effectIds)
        {
            if (effectIds == null) throw new ArgumentNullException(nameof(effectIds));
            var ids = new List<int>(effectIds);
            var keys = new List<string>();
            var common = new HashSet<string>(StringComparer.Ordinal);
            foreach (int id in ids)
            {
                if (!EffectDataLibrary.TryGet(id, out EffectRow row)) throw new InvalidOperationException($"效果定义不存在：{id}");
                keys.Add(row.ScriptKey);
            }
            foreach (EffectRow row in EffectDataLibrary.Rows)
                if (string.IsNullOrEmpty(row.OwnerId)) { keys.Add(row.ScriptKey); common.Add(row.ScriptKey); }
            if (luaEnvironment == null) luaEnvironment = new LuaEnv();
            if (luaModules == null) luaModules = new LuaEffectModuleStore(luaEnvironment);
            await luaModules.PrepareAsync(keys, common);
            Prepare(ids);
        }

        /// <summary>实例清理后撤销专属模块及其缓存委托。</summary>
        public static void ClearBattle()
        {
            prepared.Clear();
            activators.Clear();
            luaModules?.ClearBattle();
            luaTickElapsed = 0f;
        }

        /// <summary>在战斗外失效所有Lua模块，下一次准备时读取新资源版本。</summary>
        public static void InvalidateModules()
        {
            if (CombatService.Instance.IsBattlePreparingOrActive) throw new InvalidOperationException("战斗准备或进行中不能切换Lua模块版本。");
            prepared.Clear();
            activators.Clear();
            luaModules?.Dispose();
            luaModules = null;
            luaTickElapsed = 0f;
        }

        /// <summary>定期处理XLua延迟释放队列。</summary>
        /// <param name="deltaTime">模拟推进秒数。</param>
        public static void TickLua(float deltaTime)
        {
            if (luaEnvironment == null) return;
            luaTickElapsed += deltaTime;
            if (luaTickElapsed < 1f) return;
            luaTickElapsed = 0f;
            luaEnvironment.Tick();
        }

        /// <summary>从已准备模块建立独立内容。</summary>
        /// <param name="scriptKey">效果配置中的脚本键。</param>
        /// <returns>新建的效果内容实例。</returns>
        public static IEffectContent Create(string scriptKey)
        {
            if (!(luaModules?.IsCommon(scriptKey) ?? false) && !prepared.Contains(scriptKey))
                throw new InvalidOperationException($"专属效果未在战前准备：{scriptKey}");
            if (luaModules == null) throw new InvalidOperationException($"Lua效果未异步准备：{scriptKey}");
            return new LuaEffectContent(luaModules.Get(scriptKey));
        }

        /// <summary>执行Lua模块定义的触发目标编排。</summary>
        /// <param name="context">本次触发上下文。</param>
        public static void Activate(EffectActivationContext context)
        {
            if (!EffectDataLibrary.TryGet(context.EffectId, out EffectRow row))
                throw new InvalidOperationException($"效果定义不存在：{context.EffectId}");
            if (!string.IsNullOrEmpty(row.OwnerId) && !prepared.Contains(row.ScriptKey))
                throw new InvalidOperationException($"专属效果未准备：{context.EffectId}");
            if (!activators.TryGetValue(row.ScriptKey, out LuaEffectActivate activate))
            {
                activate = luaModules.Get(row.ScriptKey).Get<LuaEffectActivate>("activate");
                if (activate == null) throw new InvalidOperationException($"Lua效果缺少activate：{row.ScriptKey}");
                activators.Add(row.ScriptKey, activate);
            }
            activate(new LuaEffectActivation(context));
        }
    }
}
