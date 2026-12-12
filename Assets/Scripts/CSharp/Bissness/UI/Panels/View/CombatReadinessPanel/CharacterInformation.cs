using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class CharacterInformation : MonoBehaviour
{
    public int chScale = 400;
    public TMP_Text chStarNumberText;
    public TMP_Text chLevelText;
    public TMP_Text chNameText;
    public Transform chLabelsTransform;
    //角色模型渲染层锚点（槽位节点下的 LayerInBGUI，模型挂这里才在信息 UI 下层）
    public Transform chModelAnchor;
    [Tooltip("槽位有人时显示的角色信息栏。")]
    public GameObject displayRoot;
    [Tooltip("槽位无人时显示的占位内容。")]
    public GameObject emptyRoot;
}
