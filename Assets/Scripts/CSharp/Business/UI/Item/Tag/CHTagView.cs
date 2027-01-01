using UnityEngine;
using UnityEngine.UI;

namespace Business.UI
{
    public class CHTagView : MonoBehaviour, Core.Base.IPoolPrewarm
    {
        internal const string PoolName = nameof(CultivatePanel) + "_TagItem";
        string Core.Base.IPoolPrewarm.PrewarmPoolName => PoolName;

        public Image tagImage;
        public Image emojiImage;

        /// <summary>借用所属面板的图集切片，条目回池只清绑定。</summary>
        /// <param name="tagSprite">标签切片。</param>
        /// <param name="emojiSprite">可选的心情图标。</param>
        public void BindSprites(Sprite tagSprite, Sprite emojiSprite)
        {
            if (tagImage != null)
            {
                tagImage.sprite = tagSprite;
                tagImage.enabled = tagSprite != null;
            }
            if (emojiImage != null)
            {
                emojiImage.sprite = emojiSprite;
                emojiImage.enabled = emojiSprite != null;
            }
        }

        public void ClearSprites() => BindSprites(null, null);
    }
}
