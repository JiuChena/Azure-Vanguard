#if UNITY_EDITOR
using System;
using UnityEngine;
using UnityEngine.Events;
using XLua;

namespace Core.Base
{
    /// <summary>集中声明框架对 Lua 开放的类型与回调，供 xLua 生成桥接代码。</summary>
    internal static class LuaFrameworkBindings
    {
        [LuaCallCSharp]
        public static Type[] Types => new[] { typeof(EventCenter), typeof(ObjectsPool) };

        [CSharpCallLua]
        public static Type[] Callbacks => new[] { typeof(UnityAction), typeof(UnityAction<GameObject>) };
    }
}
#endif
