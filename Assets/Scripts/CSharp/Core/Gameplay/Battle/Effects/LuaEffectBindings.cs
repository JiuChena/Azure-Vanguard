using System;
using System.Collections.Generic;
using Framework.Gameplay.Abilities.Stat;
using XLua;

namespace Framework.Gameplay.Battle
{
    /// <summary>声明Lua效果使用的IL2CPP绑定类型。</summary>
    public static class LuaEffectBindings
    {
        [LuaCallCSharp]
        public static readonly List<Type> Types = new List<Type>
        {
            typeof(StatType), typeof(StatModifier.ModifierType), typeof(BattleDamageKind)
        };
    }
}
