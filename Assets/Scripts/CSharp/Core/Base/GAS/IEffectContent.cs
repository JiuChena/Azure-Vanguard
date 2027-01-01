namespace Core.Base.GAS
{
    /// <summary>单个效果的内容契约，生命周期由容器驱动。</summary>
    /// <typeparam name="TInstance">调用方提供的效果实例类型。</typeparam>
    public interface IEffectContent<in TInstance>
    {
        /// <summary>初始化内容并登记由当前实例拥有的资源。</summary>
        /// <param name="instance">独立效果实例。</param>
        void Initialize(TInstance instance);
        /// <summary>层数变化后重建依赖层数的副作用。</summary>
        /// <param name="previousStacks">变化前层数。</param>
        void StacksChanged(int previousStacks);
        /// <summary>按调用方传入的时间推进内容。</summary>
        /// <param name="deltaTime">累计时间，秒。</param>
        void Tick(float deltaTime);
        /// <summary>撤销内容副作用；容器保证只调用一次。</summary>
        void Dispose();
    }
}
