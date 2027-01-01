using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Business.UI
{
    /// <summary>
    /// 养成面板装备页单槽视图（TrinketPage/TrinketContainer 下三个槽位）：纯引用持有，不含逻辑。
    /// 每槽 = 图标 + 空槽提示 + 主/副词条文本；词条行模板由预制体静态串提供（"{0} +{1}%"，Control 捕获替换）。
    /// 槽位不绑类别（三自由格）；更换按钮为后续换装面板预留，本轮不接。
    /// </summary>
    public class TrinketSlotView : MonoBehaviour
    {
        //装备图标（IconBG/Icon；TrinketRow.icon 单图按需加载，未命中保留默认图）
        public Image iconImg;

        //空槽提示文本（IconBG/NullText；空槽激活，有件失活）
        public TMP_Text nullText;

        //主词条文本（Property/Main Stat/Text；模板 "{0} +{1}%"，{0}=加成名称 {1}=数值；空槽直写 "-"）
        public TMP_Text mainStatText;

        //副词条文本 ×3（Property/Sub Stat 1/2/3/Text；模板与主词条同口径）
        public TMP_Text[] subStatTexts;

        //套装名文本（Property/SetBonusName/Text；模板 "套装：{0}" 由接线脚本烘焙自用户静态串前缀，
        //{0}=合奏名（EnsembleTable）；无合奏写 "-"，模板捕获缓存于 Control）
        public TMP_Text setBonusNameText;

        //打开装备背包的按钮（子节点 Button；点击开背包换装，点击音效走该按钮的持久化接线）
        public Button openBagButton;

        //当前绑定的装备实例 ID：异步图标回包校验（防串写），运行时由 Control 绑定（0 = 空槽）
        [System.NonSerialized] public ulong instanceId;
    }
}
