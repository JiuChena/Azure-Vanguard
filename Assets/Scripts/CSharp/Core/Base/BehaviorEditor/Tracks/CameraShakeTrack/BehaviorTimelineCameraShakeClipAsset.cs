using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace BehaviorEditor
{
    /// <summary>震屏片段的起止点由时间轴决定，震动方向由虚拟相机的噪声配置决定。</summary>
    public sealed class BehaviorTimelineCameraShakeClipAsset : PlayableAsset, ITimelineClipAsset
    {
        [Range(0f, CameraShakeTrackData.MaxAmplitude), Tooltip("片段的振幅增益。实际强度还要乘以下方曲线值。")]
        public float amplitude = 0.08f;

        [Min(0f), Tooltip("虚拟相机噪声的频率倍率。设为零时跳过该片段。")]
        public float frequency = 1f;

        [Tooltip("横轴为片段进度（0 到 1），纵轴为振幅倍率。")]
        public AnimationCurve envelope = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);

        /// <summary>片段按完整区间采样，不使用裁切和混合。</summary>
        public ClipCaps clipCaps => ClipCaps.None;

        /// <summary>新建片段默认持续 0.2 秒。</summary>
        public override double duration => 0.2d;

        /// <summary>编辑态仅编排片段，实际震屏由导出的行为执行。</summary>
        /// <param name="graph">当前时间轴图。</param>
        /// <param name="owner">时间轴宿主。</param>
        /// <returns>不修改场景相机的占位节点。</returns>
        public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
        {
            return ScriptPlayable<BehaviorTimelineNullPlayableBehaviour>.Create(graph);
        }
    }
}
