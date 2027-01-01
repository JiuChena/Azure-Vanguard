using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Business.UI
{
    public class CharacterInformation : MonoBehaviour
    {
        public TMP_Text chStarNumberText;
        public TMP_Text chLevelText;
        public TMP_Text chNameText;
        public Transform chLabelsTransform;
        // RT 中角色的站位和朝向基准，不参与模型缩放。
        public Transform chModelAnchor;
        [Tooltip("槽位有人时显示的角色信息栏。")]
        public GameObject displayRoot;
        [Tooltip("槽位无人时显示的占位内容。")]
        public GameObject emptyRoot;
    }
}
