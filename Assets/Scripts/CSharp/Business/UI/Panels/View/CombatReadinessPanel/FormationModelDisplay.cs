using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace Business.UI
{
    /// <summary>播放战备模型的展示 Timeline，不修改朝向。</summary>
    [RequireComponent(typeof(PlayableDirector))]
    public sealed class FormationModelDisplay : MonoBehaviour
    {
        // 由模型预制体上的 Director 保存默认动作和轨道绑定。
        private PlayableDirector director;

        /// <summary>取得同物体的播放组件。</summary>
        private void Awake()
        {
            director = GetComponent<PlayableDirector>();
        }

        /// <summary>模型显示时播放当前配置的动作，空配置时保持原姿态。</summary>
        private void OnEnable()
        {
            if (director.playableAsset != null) director.Play();
        }

        /// <summary>切换展示 Timeline，不对模型应用旋转。</summary>
        /// <param name="timeline">新动作；为空则停播并清除当前动作。</param>
        public void Play(TimelineAsset timeline)
        {
            director.Stop();
            director.playableAsset = timeline;
            if (timeline != null && isActiveAndEnabled) director.Play();
        }
    }
}
