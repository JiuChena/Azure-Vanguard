using UnityEngine;
using UnityEngine.UI;

namespace Business.UI
{
    /// <summary>
    /// Shows the selected combat banner and controls the transparent input blocker.
    /// </summary>
    public class CombatStatePanelView : MonoBehaviour
    {
        [Header("背景遮罩")]
        [SerializeField] private Image bgImage;
        [SerializeField] private CanvasGroup bgCanvasGroup;

        [Header("三态容器")]
        [SerializeField] private GameObject startRoot;
        [SerializeField] private GameObject victoryRoot;
        [SerializeField] private GameObject defeatRoot;

        public Image BgImage => bgImage;
        public CanvasGroup BgCanvasGroup => bgCanvasGroup;
        public GameObject StartRoot => startRoot;
        public GameObject VictoryRoot => victoryRoot;
        public GameObject DefeatRoot => defeatRoot;

        /// <summary>
        /// 切换到指定展示态节点显隐，确保各状态容器互不干扰。
        /// </summary>
        public void SetActiveState(bool showStart, bool showVictory, bool showDefeat)
        {
            if (startRoot != null) startRoot.SetActive(showStart);
            if (victoryRoot != null) victoryRoot.SetActive(showVictory);
            if (defeatRoot != null) defeatRoot.SetActive(showDefeat);
        }

        /// <summary>
        /// Blocks input to the battlefield while the result banner plays.
        /// </summary>
        public void SetInputBlocked(bool blocked)
        {
            if (bgImage != null) bgImage.raycastTarget = blocked;
        }
    }
}
