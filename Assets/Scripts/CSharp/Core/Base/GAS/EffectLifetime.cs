using System;
using System.Collections.Generic;
using UnityEngine;

namespace Core.Base.GAS
{
    /// <summary>管理单个效果内容及其持有的清理动作。</summary>
    /// <typeparam name="TInstance">传入内容初始化方法的实例类型。</typeparam>
    public abstract class EffectLifetime<TInstance>
    {
        // 按登记的逆序退订与释放。
        private readonly List<Action> releases = new List<Action>();
        // 由所属容器创建和驱动具体内容。
        protected IEffectContent<TInstance> Content { get; set; }

        /// <summary>进入清理阶段后为真，防止重入释放。</summary>
        public bool IsDisposed { get; private set; }

        /// <summary>登记清理动作，已终止时立即执行。</summary>
        /// <param name="release">退订或释放操作。</param>
        public void Own(Action release)
        {
            if (release == null) return;
            if (IsDisposed) release();
            else releases.Add(release);
        }

        /// <summary>只终止一次，单项清理异常不影响后续动作。</summary>
        protected void Release()
        {
            if (IsDisposed) return;
            IsDisposed = true;
            try { Content?.Dispose(); }
            catch (Exception exception) { Debug.LogError($"[Effect] {this} 注销失败：{exception}"); }
            for (int i = releases.Count - 1; i >= 0; i--)
            {
                try { releases[i](); }
                catch (Exception exception) { Debug.LogError($"[Effect] {this} 资源清理失败：{exception}"); }
            }
            releases.Clear();
            Content = null;
            OnReleased();
        }

        /// <summary>释放派生类持有的数据。</summary>
        protected abstract void OnReleased();
    }
}
