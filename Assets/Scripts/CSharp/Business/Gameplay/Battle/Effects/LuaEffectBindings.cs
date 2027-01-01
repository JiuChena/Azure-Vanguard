using System;
using System.Collections.Generic;
using Business.Gameplay.GAS.Stat;
using XLua;

namespace Business.Gameplay.Battle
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
