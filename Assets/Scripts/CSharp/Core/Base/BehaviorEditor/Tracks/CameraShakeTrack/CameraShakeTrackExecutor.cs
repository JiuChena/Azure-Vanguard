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
        // 同一运行期的镜头共用一份轻震配置，手工指定的配置始终优先。
        private static NoiseSettings fallbackProfile;
        private static bool borrowedProfile;
        private static readonly List<CinemachineComponentBase> pipeline = new List<CinemachineComponentBase>();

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

        /// <summary>首次震屏时为当前虚拟相机补齐噪声组件，之后复用同一实例。</summary>
        /// <returns>没有可用镜头、组件被禁用或噪声阶段由其他组件占用时返回空。</returns>
        private static CinemachineBasicMultiChannelPerlin ResolveNoise()
        {
            if (!Application.isPlaying) return null;
            Camera camera = Camera.main;
            if (!camera || !camera.TryGetComponent(out CinemachineBrain brain) || !brain.isActiveAndEnabled ||
                brain.ActiveVirtualCamera is not CinemachineVirtualCamera vcam || !vcam || !vcam.isActiveAndEnabled)
                return null;

            var noise = vcam.GetCinemachineComponent<CinemachineBasicMultiChannelPerlin>();
            if (noise) return noise.isActiveAndEnabled ? noise : null;

            // Cinemachine 的管线查询会过滤禁用项，直接添加又会删除同阶段的旧组件。
            var owner = vcam.GetComponentOwner();
            if (!owner || !owner.gameObject.activeInHierarchy) return null;
            owner.GetComponents(pipeline);
            bool occupied = pipeline.Exists(component => component && component.Stage == CinemachineCore.Stage.Noise);
            pipeline.Clear();
            if (occupied) return null;

            noise = vcam.AddCinemachineComponent<CinemachineBasicMultiChannelPerlin>();
            if (!noise) return null;
            noise.m_AmplitudeGain = 0f;
            noise.m_NoiseProfile = GetFallbackProfile();
            return noise;
        }

        /// <summary>创建轻微的位置噪声，不改变镜头旋转或前后距离。</summary>
        /// <returns>运行期共享的默认噪声配置。</returns>
        private static NoiseSettings GetFallbackProfile()
        {
            if (fallbackProfile) return fallbackProfile;
            fallbackProfile = ScriptableObject.CreateInstance<NoiseSettings>();
            fallbackProfile.name = "BE Light Shake";
            fallbackProfile.hideFlags = HideFlags.DontSave;
            fallbackProfile.PositionNoise = new[]
            {
                new NoiseSettings.TransformNoiseParams
                {
                    // 短片段用固定振幅，避免随机噪声在冲击帧附近恰好接近零。
                    X = new NoiseSettings.NoiseParams { Amplitude = 0.52f, Frequency = 8f, Constant = true },
                    Y = new NoiseSettings.NoiseParams { Amplitude = 1.15f, Frequency = 11f, Constant = true }
                }
            };
            Application.quitting += ResetPlayback;
            return fallbackProfile;
        }

        /// <summary>近景中按跟随目标所在平面的可见高度缩小位移，避免同一震幅被镜头放大。</summary>
        /// <param name="noise">正在使用默认配置的噪声组件。</param>
        /// <returns>以可见高度 10 个世界单位为基准的衰减倍率，远景不再放大。</returns>
        private static float GetFramingScale(CinemachineBasicMultiChannelPerlin noise)
        {
            var state = noise.VirtualCamera.State;
            float halfHeight;
            if (state.Lens.Orthographic)
                halfHeight = state.Lens.OrthographicSize;
            else
            {
                var follow = noise.FollowTarget;
                if (!follow) return 1f;
                float depth = Vector3.Dot(follow.position - state.RawPosition, state.RawOrientation * Vector3.forward);
                halfHeight = depth * Mathf.Tan(state.Lens.FieldOfView * Mathf.Deg2Rad * 0.5f);
            }
            return Mathf.Clamp01(halfHeight / 5f);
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
                    if (borrowedProfile && target.m_NoiseProfile == fallbackProfile)
                        target.m_NoiseProfile = null;
                }

                target = next;
                borrowedProfile = false;
                if (target)
                {
                    originalAmplitude = target.m_AmplitudeGain;
                    originalFrequency = target.m_FrequencyGain;
                }
            }
            if (!target) return;
            // 已有组件可能只选了噪声类型。仅在片段期间借用配置，避免还原非零增益后持续震动。
            if (!target.m_NoiseProfile)
            {
                target.m_NoiseProfile = GetFallbackProfile();
                borrowedProfile = true;
            }

            var strongest = active[0];
            for (int i = 1; i < active.Count; i++)
                if (active[i].amplitude > strongest.amplitude) strongest = active[i];
            float scale = target.m_NoiseProfile == fallbackProfile ? GetFramingScale(target) : 1f;
            target.m_AmplitudeGain = strongest.amplitude * scale;
            target.m_FrequencyGain = strongest.frequency;
        }

        /// <summary>编辑器关闭域重载时也不跨局保留上一次播放的引用。</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetPlayback()
        {
            active.Clear();
            ApplyStrongest();
            Application.quitting -= ResetPlayback;
            if (fallbackProfile) Object.Destroy(fallbackProfile);
            fallbackProfile = null;
        }
    }
}
