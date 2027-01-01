using System;
using System.Collections.Generic;
using UnityEngine;

namespace Core.Gear
{
    /// <summary>
    /// 音频管理器统一管理播放、音量和音源池回收。
    /// </summary>
    public class AudioManager
    {
        private static readonly AudioManager instance = new AudioManager();
        public static AudioManager Instance => instance;

        // 空闲 AudioSource 池
        private readonly Queue<AudioSource> _idleSources = new Queue<AudioSource>();

        // 活跃播放信息表：AudioSource → 播放信息
        private readonly Dictionary<AudioSource, ActiveAudioInfo> _activeAudios = new Dictionary<AudioSource, ActiveAudioInfo>();

        // 所有池化 AudioSource 的父节点
        private Transform _root;
        // 先收集播放结束或已销毁的音源，遍历结束后再归还。
        private readonly List<AudioSource> _expiredSources = new List<AudioSource>();

        private AudioManager()
        {
            // 集中订阅一次设置变更，音量刷新统一由本管理器遍历活跃表完成
            AudioDataManager.Instance.SettingsChanged += OnAudioSettingsChanged;
        }

        /// <summary>
        /// 播放已由调用方加载并持有的 AudioClip。
        /// AudioManager 只管理播放实例；资源加载、缓存与释放由调用方负责。
        /// </summary>
        /// <param name="clip">已加载的 AudioClip。</param>
        /// <param name="type">音频类型（音乐/音效）。</param>
        /// <param name="parent">挂载的父对象 Transform；null 时挂在音频管理器根节点。</param>
        /// <param name="callback">播放初始化完成后的回调。</param>
        /// <param name="loop">是否循环播放；循环时调用方需通过 AudioStop 手动回收。</param>
        /// <param name="volumeMultiplier">该次播放的音量倍率，应用于所属分类的全局音量。</param>
        public void AudioPlay(AudioClip clip, AudioType type, Transform parent, Action<AudioSource> callback = null,
            bool loop = false, float volumeMultiplier = 1f)
        {
            if (clip == null) return;

            AudioSource source = GetPooledSource();
            if (parent != null)
            {
                source.transform.SetParent(parent, false);
                source.transform.localPosition = Vector3.zero;
            }

            source.clip = clip;
            source.loop = loop;
            source.gameObject.SetActive(true);
            var info = new ActiveAudioInfo(type, volumeMultiplier);
            _activeAudios[source] = info;
            ApplyTypeSettings(source, info, AudioDataManager.Instance.Data);

            source.Play();
            callback?.Invoke(source);
        }

        /// <summary>
        /// 停止并回收指定 AudioSource 所属的池化播放实例。
        /// </summary>
        /// <param name="source">正在播放的 AudioSource。</param>
        public void AudioStop(AudioSource source)
        {
            if (source == null) return;

            ReleaseSource(source);
        }

        /// <summary>
        /// 强制回收全部在外播放实例。用于场景切换或全局音频释放。
        /// </summary>
        public void ReleaseAll()
        {
            RemoveDestroyedActiveSources();

            // 先快照活跃源，回收会修改 _activeAudios，不能边遍历边改
            List<AudioSource> sources = new List<AudioSource>(_activeAudios.Keys);
            for (int index = 0; index < sources.Count; index++)
            {
                if (sources[index] != null) ReleaseSource(sources[index]);
            }

            _activeAudios.Clear();

        }

        /// <summary>
        /// 从池获取空闲 AudioSource，池空时新建。
        /// </summary>
        private AudioSource GetPooledSource()
        {
            EnsureRoot();
            RemoveDestroyedActiveSources();

            // 优先复用空闲 AudioSource
            while (_idleSources.Count > 0)
            {
                AudioSource cached = _idleSources.Dequeue();
                if (cached != null) return cached;
            }

            // 池空时创建新的音源物体。
            GameObject sourceObject = new GameObject("PooledAudioSource");
            sourceObject.transform.SetParent(_root, false);
            AudioSource source = sourceObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            return source;
        }

        /// <summary>
        /// 回收指定 AudioSource，停止播放、清除状态并归还空闲池。
        /// </summary>
        /// <param name="source">需要回收的 AudioSource。</param>
        private void ReleaseSource(AudioSource source)
        {
            if (source == null) return;

            // 每次播放只允许归还一次。
            if (!_activeAudios.Remove(source)) return;
            source.Stop();
            source.clip = null;
            source.loop = false;
            source.mute = false;
            // 轨道和界面共用音源，归还时清除上次播放的变速、空间和混音设置。
            source.pitch = 1f;
            source.spatialBlend = 0f;
            source.panStereo = 0f;
            source.volume = 1f;
            source.transform.SetParent(_root, false);
            source.transform.localPosition = Vector3.zero;
            source.gameObject.SetActive(false);
            _idleSources.Enqueue(source);
        }

        /// <summary>
        /// 按音频类型对 AudioSource 应用当前全局音量与静音设置。
        /// </summary>
        /// <param name="source">目标 AudioSource。</param>
        /// <param name="info">本次播放的分类与音量倍率。</param>
        /// <param name="data">当前全局设置。</param>
        private static void ApplyTypeSettings(AudioSource source, ActiveAudioInfo info, AudioData data)
        {
            bool music = info.Type == AudioType.Music;
            source.mute = !(music ? data.musicEnabled : data.soundEnabled);
            source.volume = (music ? data.musicVolume : data.soundVolume) * info.VolumeMultiplier;
        }

        /// <summary>
        /// 设置变更事件处理：统一刷新所有活跃音频的音量与静音状态。
        /// </summary>
        /// <param name="data">最新音频设置数据。</param>
        private void OnAudioSettingsChanged(AudioData data)
        {
            RemoveDestroyedActiveSources();
            if (_activeAudios.Count == 0) return;

            foreach (KeyValuePair<AudioSource, ActiveAudioInfo> pair in _activeAudios)
            {
                if (pair.Key != null) ApplyTypeSettings(pair.Key, pair.Value, data);
            }
        }

        /// <summary>
        /// 丢弃被外部父对象连带销毁的播放实例记录。
        /// </summary>
        private void RemoveDestroyedActiveSources()
        {
            if (_activeAudios.Count == 0) return;

            List<AudioSource> destroyedSources = null;
            foreach (KeyValuePair<AudioSource, ActiveAudioInfo> pair in _activeAudios)
            {
                if (pair.Key != null) continue;

                destroyedSources ??= new List<AudioSource>();
                destroyedSources.Add(pair.Key);
            }

            if (destroyedSources == null) return;

            for (int index = 0; index < destroyedSources.Count; index++)
                _activeAudios.Remove(destroyedSources[index]);
        }

        /// <summary>
        /// 确保池化音频的父节点存在（DontDestroyOnLoad）。
        /// </summary>
        private void EnsureRoot()
        {
            if (_root != null) return;

            GameObject rootObject = new GameObject("AudioManager");
            UnityEngine.Object.DontDestroyOnLoad(rootObject);
            _root = rootObject.transform;
            PublicMono.Instance.RemoveListener(RecycleExpiredSources);
            PublicMono.Instance.AddListener(RecycleExpiredSources);
        }

        /// <summary>跟随音频实际播放状态回收，游戏时停、变速和片段裁切不改变回收规则。</summary>
        private void RecycleExpiredSources()
        {
            if (_activeAudios.Count == 0) return;
            bool listenerPaused = AudioListener.pause;
            foreach (var pair in _activeAudios)
            {
                AudioSource source = pair.Key;
                if (source != null)
                {
                    // 循环源由持有方停止。监听器暂停或音频仍在加载时，暂时无声不等于播完。
                    if (source.loop || source.isPlaying) continue;
                    if (listenerPaused && !source.ignoreListenerPause) continue;
                    if (source.clip != null && source.clip.loadState == AudioDataLoadState.Loading) continue;
                }
                _expiredSources.Add(source);
            }
            foreach (AudioSource source in _expiredSources)
            {
                if (source == null) _activeAudios.Remove(source);
                else ReleaseSource(source);
            }
            _expiredSources.Clear();
        }
    }

    /// <summary>
    /// 活跃音频播放信息，由 AudioManager 统一持有。
    /// </summary>
    internal readonly struct ActiveAudioInfo
    {
        // 音频类型（音乐/音效）
        public AudioType Type { get; }

        // 保存业务传入的原始倍率，全局音量变化时重新计算。
        public float VolumeMultiplier { get; }

        /// <summary>
        /// 构建活跃音频信息快照。
        /// </summary>
        /// <param name="type">音频类型。</param>
        /// <param name="volumeMultiplier">本次播放的音量倍率。</param>
        public ActiveAudioInfo(AudioType type, float volumeMultiplier)
        {
            Type = type;
            VolumeMultiplier = Mathf.Clamp01(volumeMultiplier);
        }
    }
}
