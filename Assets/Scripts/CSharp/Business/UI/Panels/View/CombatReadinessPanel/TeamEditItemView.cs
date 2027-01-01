using System;
using UnityEngine;
using UnityEngine.UI;

namespace Business.UI
{
    /// <summary>
    /// 编辑队伍列表项 View（MVC 的 V）：单个候选角色的引用集合（选中开关/头像/编队角标/位置数字），
    /// 选中显隐与数字填充由 FormationPanel 负责。
    /// </summary>
    public class TeamEditItemView : MonoBehaviour
    {
        [Header("展示")]
        //选中开关（Icon 节点上）：选中 = 编入当前队伍；挂入 MultiToggleGroup 由容器约束上限
        public Toggle toggle;
        //角色头像（Icon Image）：异步加载 Collection 变体头像
        public Image iconImg;
        //编队角标：选中时显示
        public Image markImg;
        //位置数字底图：选中时随数字一并显示
        public Image numBgImg;
        //位置数字（D_Font 数字切片）：选中时显示，sprite 按槽位切换
        public Image numImg;

        [Header("数字图")]
        //位置数字切片（D_Font_1~D_Font_8，下标 = 槽位 0~7）；Inspector 拖拽赋值
        public Sprite[] numSprites = new Sprite[8];

        [Header("运行时绑定")]
        //当前绑定的角色 ID：池化复用取放后单元格不记得数据来源，由 Control 绑定时重写；异步头像回包时校验防串图
        public string unitId;

        //候选卡预制体的占位头像，异步加载前恢复。
        private Sprite defaultAvatar;
        //区分未缓存与预制体未设置占位头像。
        private bool avatarCaptured;
        private Action<string> inspect;
        private bool inspectionBound;

        /// <summary>将池化名单项的用户点击同步给详情预览。</summary>
        public void BindInspection(Action<string> callback)
        {
            inspect = callback;
            if (inspectionBound || toggle == null) return;
            inspectionBound = true;
            toggle.onValueChanged.AddListener(InspectMember);
        }

        /// <summary>在多选组处理编队前先展示被点击的角色。</summary>
        private void InspectMember(bool _) => inspect?.Invoke(unitId);

        private void OnDisable() => inspect = null;

        /// <summary>复用时先恢复原始头像，再等待新素材加载。</summary>
        public void ResetAvatar()
        {
            if (!avatarCaptured)
            {
                defaultAvatar = iconImg.sprite;
                avatarCaptured = true;
            }
            iconImg.sprite = defaultAvatar;
        }
    }
}
