using UnityEngine.Timeline;

namespace BehaviorEditor
{
    /// <summary>震屏轨道由当前主相机接收，无需在单位的 Director 上绑定场景相机。</summary>
    [TrackColor(0.26f, 0.68f, 0.88f)]
    [TrackClipType(typeof(BehaviorTimelineCameraShakeClipAsset))]
    public sealed class BehaviorTimelineCameraShakeTrack : TrackAsset
    {
    }
}
