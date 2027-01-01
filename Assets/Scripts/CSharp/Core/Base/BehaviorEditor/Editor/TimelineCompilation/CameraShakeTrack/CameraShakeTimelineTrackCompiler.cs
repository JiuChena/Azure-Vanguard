using System;
using UnityEngine;
using UnityEngine.Timeline;

namespace BehaviorEditor
{
    /// <summary>将各条震屏轨道合并到同一行为的震屏数据中。</summary>
    [BehaviorTrackCompiler(typeof(BehaviorTimelineCameraShakeTrack))]
    internal sealed class CameraShakeTimelineTrackCompiler : IBehaviorTimelineTrackCompiler
    {
        /// <summary>当前编译器接受的轨道类型。</summary>
        public Type TrackType => typeof(BehaviorTimelineCameraShakeTrack);

        /// <summary>复制片段时间和曲线，导出资产不依赖原始时间轴。</summary>
        /// <param name="track">震屏轨道。</param>
        /// <param name="context">本次行为导出的共享上下文。</param>
        public void Export(TrackAsset track, BehaviorExportContext context)
        {
            if (track is not BehaviorTimelineCameraShakeTrack || context == null) return;

            foreach (TimelineClip clip in track.GetClips())
            {
                if (clip.asset is not BehaviorTimelineCameraShakeClipAsset asset) continue;
                context.ConsiderEndTime(clip.end);
                if (clip.duration <= 0d || asset.amplitude <= 0f || asset.frequency <= 0f) continue;

                var curve = asset.envelope;
                context.GetOrCreateTrackData<CameraShakeTrackData>().segments.Add(new CameraShakeTrackData.Segment
                {
                    start = (float)clip.start,
                    end = (float)clip.end,
                    amplitude = asset.amplitude,
                    frequency = asset.frequency,
                    envelope = curve == null || curve.length == 0 ? null : new AnimationCurve(curve.keys)
                    {
                        preWrapMode = curve.preWrapMode,
                        postWrapMode = curve.postWrapMode
                    }
                });
            }
        }
    }
}
