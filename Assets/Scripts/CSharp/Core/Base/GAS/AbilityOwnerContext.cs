using System;
using System.Collections.Generic;
using UnityEngine;

namespace Core.Base.GAS
{
    /// <summary>提供能力访问所属单位和共享运行时数据的上下文。</summary>
    public sealed class AbilityOwnerContext
    {
        // 运行时数据表：每个注册类型在当前拥有者下只对应一个实例。
        private readonly Dictionary<Type, IAbilityRuntimeData> _runtimeData
            = new Dictionary<Type, IAbilityRuntimeData>();
        // 能力所属单位对象。
        public GameObject Owner { get; }
        // 能力所属单位 Transform。
        public Transform Transform { get; }

        /// <summary>创建单位能力拥有者上下文。</summary>
        /// <param name="owner">能力所属单位对象。</param>
        public AbilityOwnerContext(GameObject owner)
        {
            Owner = owner;
            Transform = owner != null ? owner.transform : null;
        }

        /// <summary>注册一个能力公开的运行时数据对象。</summary>
        /// <typeparam name="T">注册和读取时使用的同一数据类型。</typeparam>
        /// <param name="data">实现运行时数据接口的数据对象；不允许为 null。</param>
        public void Register<T>(T data)
            where T : class, IAbilityRuntimeData
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            if (_runtimeData.TryGetValue(typeof(T), out IAbilityRuntimeData existing))
            {
                if (ReferenceEquals(existing, data)) return;
                throw new InvalidOperationException($"Ability runtime data {typeof(T)} is already registered.");
            }

            _runtimeData.Add(typeof(T), data);
        }

        /// <summary>注销指定类型对应的运行时数据对象。</summary>
        /// <typeparam name="T">注册和读取时使用的同一数据类型。</typeparam>
        /// <returns>成功移除数据时返回 true。</returns>
        public bool Unregister<T>() where T : class, IAbilityRuntimeData
        {
            return _runtimeData.Remove(typeof(T));
        }

        /// <summary>仅当指定实例仍是当前注册对象时注销运行时数据。</summary>
        /// <typeparam name="T">注册和读取时使用的同一数据类型。</typeparam>
        /// <param name="expectedData">期望被注销的数据实例。</param>
        /// <returns>实例匹配并成功移除时返回 true。</returns>
        public bool Unregister<T>(T expectedData)
            where T : class, IAbilityRuntimeData
        {
            if (!_runtimeData.TryGetValue(typeof(T), out IAbilityRuntimeData current)) return false;
            if (!ReferenceEquals(current, expectedData)) return false;
            return _runtimeData.Remove(typeof(T));
        }

        /// <summary>安全获取指定类型的运行时数据。</summary>
        /// <typeparam name="T">注册和读取时使用的同一数据类型。</typeparam>
        /// <param name="data">找到且类型匹配时返回数据实例。</param>
        /// <returns>找到并成功转换时返回 true。</returns>
        public bool TryGet<T>(out T data)
            where T : class, IAbilityRuntimeData
        {
            if (_runtimeData.TryGetValue(typeof(T), out IAbilityRuntimeData value) && value is T typed)
            {
                data = typed;
                return true;
            }

            data = null;
            return false;
        }

        /// <summary>强制获取指定类型的运行时数据。</summary>
        /// <typeparam name="T">注册和读取时使用的同一数据类型。</typeparam>
        /// <returns>找到且类型匹配的数据实例。</returns>
        /// <exception cref="InvalidOperationException">指定类型未注册时抛出。</exception>
        public T Get<T>()
            where T : class, IAbilityRuntimeData
        {
            if (TryGet(out T data)) return data;
            throw new InvalidOperationException($"Ability runtime data {typeof(T)} is not registered.");
        }

        /// <summary>重置指定类型对应的运行时数据对象。</summary>
        /// <typeparam name="T">注册和读取时使用的同一数据类型。</typeparam>
        /// <returns>找到数据并执行重置时返回 true。</returns>
        public bool Reset<T>() where T : class, IAbilityRuntimeData
        {
            if (!_runtimeData.TryGetValue(typeof(T), out IAbilityRuntimeData data)) return false;
            data.Reset();
            return true;
        }

        /// <summary>重置上下文中全部已注册运行时数据的状态。</summary>
        public void ResetAll()
        {
            foreach (IAbilityRuntimeData data in _runtimeData.Values) data.Reset();
        }
    }
}
