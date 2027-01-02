using System;
using UnityEngine;

namespace BehaviorEditor
{
    /// <summary>每次行为播放独享的脚本回调。释放时归还该次播放持有的脚本引用。</summary>
    public interface IBehaviorScriptCallbacks : IDisposable
    {
        /// <summary>派发到达触发时间的事件。</summary>
        /// <param name="data">本次时间事件定义。</param>
        /// <param name="reference">解析出的参考骨骼，世界坐标事件为空。</param>
        /// <param name="position">事件世界位置。</param>
        /// <param name="rotation">事件世界旋转。</param>
        /// <param name="elapsedTime">行为实际播放时间。</param>
        void OnEvent(BehaviorEvent data, Transform reference, Vector3 position, Quaternion rotation, float elapsedTime);

        /// <summary>派发本次命中，返回有效目标数。不得保留复用的物理查询数组。</summary>
        /// <param name="data">命中框定义。</param>
        /// <param name="reference">解析出的参考骨骼。</param>
        /// <param name="center">查询中心。</param>
        /// <param name="rotation">查询旋转。</param>
        /// <param name="size">实际检测尺寸。</param>
        /// <param name="elapsedTime">行为实际播放时间。</param>
        /// <param name="colliders">轨道拥有的临时查询数组。</param>
        /// <param name="hitCount">本次查询的命中数量。</param>
        int OnHit(HitboxDef data, Transform reference, Vector3 center, Quaternion rotation, Vector3 size,
            float elapsedTime, Collider[] colliders, int hitCount);
    }
}
