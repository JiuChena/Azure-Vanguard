using UnityEngine;
using UnityEngine.U2D;
using UnityEngine.UI;

public class CHTagView : Core.Gear.Poolable<CHTagView>
{

    public Image tagImage;
    public Image emojiImage;

    private Sprite tagSprite;
    private Sprite emojiSprite;

    public void BindSprites(SpriteAtlas atlas, string tagName, string emojiName)
    {
        ClearSprites();
        if (tagImage != null)
        {
            tagSprite = atlas.GetSprite(tagName);
            tagImage.sprite = tagSprite;
            tagImage.enabled = tagSprite != null;
        }
        if (emojiImage != null)
        {
            emojiSprite = string.IsNullOrEmpty(emojiName) ? null : atlas.GetSprite(emojiName);
            emojiImage.sprite = emojiSprite;
            emojiImage.enabled = emojiSprite != null;
        }
    }

    public void ClearSprites()
    {
        if (tagImage != null) tagImage.sprite = null;
        if (emojiImage != null) emojiImage.sprite = null;
        // GetSprite 返回独立实例，归还条目时同时释放。
        if (tagSprite != null) Destroy(tagSprite);
        if (emojiSprite != null) Destroy(emojiSprite);
        tagSprite = null;
        emojiSprite = null;
    }

    protected override void OnPut() => ClearSprites();

    private void OnDestroy() => ClearSprites();
}
