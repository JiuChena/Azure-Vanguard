using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Scripting.APIUpdating;
using UnityEngine.Timeline;

namespace BehaviorEditor
{
    [TrackColor(0.95f, 0.35f, 0.35f)]
    [TrackClipType(typeof(BehaviorTimelineHitboxClipAsset))]
    [MovedFrom("BehaviorCore")]
    public sealed class BehaviorTimelineHitboxTrack : TrackAsset
    {
        // 同一行为合并多条命中轨道时，使用最大的查询容量。
        [Min(1), Tooltip("单次物理查询的碰撞体容量，需包括场景中同层的非战斗物体。")]
        public int maxOverlapResults = 16;
    }
}
