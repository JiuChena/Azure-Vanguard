#if UNITY_EDITOR
using System;
using Core.Base;
using UnityEngine;
using UnityEngine.Events;
using XLua;

namespace Integrations.Lua
{
    /// <summary>集中声明框架对 Lua 开放的类型与回调，框架程序集不依赖 xLua。</summary>
    internal static class LuaFrameworkBindings
    {
        [LuaCallCSharp]
        public static Type[] Types => new[] { typeof(EventCenter), typeof(ObjectsPool) };

        [CSharpCallLua]
        public static Type[] Callbacks => new[] { typeof(UnityAction), typeof(UnityAction<GameObject>) };
    }
}
#endif
