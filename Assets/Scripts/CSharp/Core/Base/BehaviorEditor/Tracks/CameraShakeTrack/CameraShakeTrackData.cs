using System;
using System.Collections.Generic;
using UnityEngine;

namespace BehaviorEditor
{
    /// <summary>同一行为中所有震屏片段的运行时数据，不持有场景引用。</summary>
    [Serializable]
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, "BehaviorEditor", "Assembly-CSharp", "CameraShakeTrackData")]
    public sealed class CameraShakeTrackData : BehaviorTrackData
    {
        // 全景镜头的增益上限，限制曲线过冲和手填的异常大值。
        public const float MaxAmplitude = 0.15f;

        /// <summary>单段震屏在行为时间轴上的区间和噪声增益。</summary>
        [Serializable]
        public struct Segment
        {
            // 行为时间，包含起点，不包含终点，单位为秒。
            public float start;
            public float end;
            // 直接对应虚拟相机噪声组件的两项增益。
            public float amplitude;
            public float frequency;
            // 以片段归一化进度采样的振幅曲线。
            public AnimationCurve envelope;
        }

        // 按导出顺序保留片段，同强度时优先使用靠前的频率。
        public List<Segment> segments = new List<Segment>();

        /// <summary>轨道在行为数据中的名称。</summary>
        public override string DisplayName => "Camera Shake";

        /// <summary>创建独立的震屏播放状态。</summary>
        /// <param name="context">行为宿主上下文，震屏不依赖单位类型。</param>
        /// <returns>本轮播放使用的执行器。</returns>
        public override IBehaviorTrackExecutor CreateExecutor(BehaviorExecutionContext context)
        {
            return new CameraShakeTrackExecutor(this);
        }
    }
}
