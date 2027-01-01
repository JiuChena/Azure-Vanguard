using System.Collections.Generic;
using Cinemachine;
using UnityEngine;

namespace BehaviorEditor
{
    /// <summary>按行为时间采样震屏。所有单位共享主相机，重叠时只让最强的一段控制增益。</summary>
    internal sealed class CameraShakeTrackExecutor : IBehaviorTrackExecutor
    {
        // 只有当前有非零震屏的执行器参与比较，避免多名单位相互覆盖恢复值。
        private static readonly List<CameraShakeTrackExecutor> active = new List<CameraShakeTrackExecutor>();
        private static CinemachineBasicMultiChannelPerlin target;
        private static float originalAmplitude;
        private static float originalFrequency;

        // 当前播放独有的采样结果，振幅为零表示未参与震屏。
        private readonly CameraShakeTrackData data;
        private float amplitude;
        private float frequency;

        /// <summary>轨道执行顺序。</summary>
        public int ExecutionOrder => data.executionOrder;

        /// <summary>绑定导出的震屏片段。</summary>
        /// <param name="data">本次播放的只读配置。</param>
        internal CameraShakeTrackExecutor(CameraShakeTrackData data)
        {
            this.data = data;
        }

        /// <summary>首帧立即采样从零秒开始的片段。</summary>
        public void Begin() => Tick(0f);

        /// <summary>根据片段进度选择本次播放中最强的震屏。</summary>
        /// <param name="elapsedTime">当前行为时间，单位为秒。</param>
        public void Tick(float elapsedTime)
        {
            float strongest = 0f;
            foreach (var segment in data.segments)
            {
                if (elapsedTime < segment.start || elapsedTime >= segment.end || segment.frequency <= 0f) continue;
                float progress = (elapsedTime - segment.start) / (segment.end - segment.start);
                float gain = segment.amplitude * (segment.envelope?.Evaluate(progress) ?? 1f);
                gain = Mathf.Min(gain, CameraShakeTrackData.MaxAmplitude);
                if (gain <= strongest) continue;
                strongest = gain;
                frequency = segment.frequency;
            }

            if (strongest <= 0f)
            {
                Stop();
                return;
            }

            if (amplitude == 0f) active.Add(this);
            amplitude = strongest;
            ApplyStrongest();
        }

        /// <summary>片段结束或行为被打断时撤回本次请求，其余单位继续生效。</summary>
        public void Stop()
        {
            if (amplitude == 0f) return;
            amplitude = 0f;
            active.Remove(this);
            ApplyStrongest();
        }

        /// <summary>仅使用主相机当前驱动的虚拟相机上已经配置好的噪声组件。</summary>
        /// <returns>缺少任一环节时返回空，不创建组件或改动相机位置。</returns>
        private static CinemachineBasicMultiChannelPerlin ResolveNoise()
        {
            Camera camera = Camera.main;
            if (!camera || !camera.TryGetComponent(out CinemachineBrain brain) || !brain.isActiveAndEnabled ||
                brain.ActiveVirtualCamera is not CinemachineVirtualCamera vcam || !vcam || !vcam.isActiveAndEnabled)
                return null;

            var noise = vcam.GetCinemachineComponent<CinemachineBasicMultiChannelPerlin>();
            return noise && noise.isActiveAndEnabled && noise.IsValid ? noise : null;
        }

        /// <summary>切镜或最后一段结束时先归还旧镜头，再接管当前镜头。</summary>
        private static void ApplyStrongest()
        {
            var next = active.Count == 0 ? null : ResolveNoise();
            if (!ReferenceEquals(target, next))
            {
                if (target)
                {
                    target.m_AmplitudeGain = originalAmplitude;
                    target.m_FrequencyGain = originalFrequency;
                }

                target = next;
                if (target)
                {
                    originalAmplitude = target.m_AmplitudeGain;
                    originalFrequency = target.m_FrequencyGain;
                }
            }
            if (!target) return;

            var strongest = active[0];
            for (int i = 1; i < active.Count; i++)
                if (active[i].amplitude > strongest.amplitude) strongest = active[i];
            target.m_AmplitudeGain = strongest.amplitude;
            target.m_FrequencyGain = strongest.frequency;
        }

        /// <summary>编辑器关闭域重载时也不跨局保留上一次播放的引用。</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetPlayback()
        {
            active.Clear();
            ApplyStrongest();
        }
    }
}
