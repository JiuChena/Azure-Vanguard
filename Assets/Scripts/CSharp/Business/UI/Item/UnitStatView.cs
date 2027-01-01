using System.Collections.Generic;
using Core.Base;
using Business.Gameplay.GAS.Buff;
using Business.Gameplay.GAS.Stat;
using Business.Gameplay.Battle;
using UnityEngine;
using UnityEngine.UI;

namespace Business.UI
{
    /// <summary>负责单个战斗单位血条的控件、位置和效果图标。</summary>
    public sealed class UnitStatView : MonoBehaviour
    {
        [SerializeField, Tooltip("整个 HUD 的根矩形")]
        private RectTransform root;
        [SerializeField, Tooltip("血条外框，用底边中点对齐单位投影位置")]
        private RectTransform hpBar;
        [SerializeField, Tooltip("生命值填充的裁剪遮罩：FillMask")]
        private RectMask2D hpMask;
        [SerializeField, Tooltip("额外耐久填充的裁剪遮罩：SpecialStatMask；无额外耐久时隐藏")]
        private RectMask2D specialStatMask;
        [SerializeField, Tooltip("效果图标列表容器")]
        private RectTransform effectContent;
        [SerializeField, Tooltip("独立的效果图标预制体")]
        private Image effectIconPrefab;

        private readonly Dictionary<EffectInstance, Image> icons = new Dictionary<EffectInstance, Image>();
        private Transform target;
        private float hudHeight;
        // 当前单位的效果容器，随血条绑定订阅，归还血条时解除。
        private BuffRuntimeData boundEffects;
        private StatPanel owner;
        internal string PoolName { get; set; }
        private string iconPoolName;
        internal const string EffectIconPoolSuffix = "_EffectIcon";
        private int iconVersion;

        /// <summary>切换血条实例的显示状态。</summary>
        /// <param name="active">是否显示实例。</param>
        internal void SetActive(bool active)
        {
            if (gameObject.activeSelf != active) gameObject.SetActive(active);
        }

        /// <summary>记录跟随参数并以战斗数据刷新生命值。</summary>
        /// <param name="unit">血条对应的战斗单位。</param>
        /// <param name="unitTarget">用于投影的单位根节点。</param>
        /// <param name="height">相对单位的世界 Y 轴偏移，单位为米。</param>
        /// <param name="specialHp">剩余可抵扣的额外生命值。</param>
        internal void Refresh(BattleUnitState unit, Transform unitTarget, float height, float specialHp)
        {
            target = unitTarget;
            hudHeight = height;
            float maximum = unit.GetStat(StatType.MaxHp);
            float hp = Mathf.Clamp(unit.Hp, 0f, Mathf.Max(0f, maximum));
            float extra = specialStatMask != null && unit.IsAlive ? Mathf.Max(0f, specialHp) : 0f;
            float displayCapacity = Mathf.Max(maximum, hp + extra);
            SetFillClip(hpMask, displayCapacity > 0f ? hp / displayCapacity : 0f);
            if (specialStatMask != null)
                SetFillClip(specialStatMask, extra > 0f ? (hp + extra) / displayCapacity : 0f);
        }

        /// <summary>绑定效果容器，补齐绑定时已存在的效果，后续由注册与注销通知驱动。</summary>
        /// <param name="effects">该血条当前显示的单位效果容器。</param>
        /// <param name="panel">血条所属的面板，同一场战斗的血条共用该面板内的图标。</param>
        internal void BindEffects(BuffRuntimeData effects, StatPanel panel)
        {
            if (effectContent == null || effectIconPrefab == null) return;
            owner = panel;
            iconPoolName = PoolName + EffectIconPoolSuffix;
            boundEffects = effects;
            effects.EffectRegistered += AddEffectIcon;
            effects.EffectUnregistered += RemoveEffectIcon;
            foreach (EffectInstance effect in effects.Effects) AddEffectIcon(effect);
        }

        /// <summary>有 HUD 图标配置的效果首次登记时领取一个槽位。</summary>
        /// <param name="effect">登记的效果实例。</param>
        private void AddEffectIcon(EffectInstance effect)
        {
            if (effect == null || !effect.IsRegistered || effect.Host != boundEffects
                || string.IsNullOrWhiteSpace(effect.Definition.HudIcon) || icons.ContainsKey(effect)) return;

            GameObject item = ObjectsPool.Instance.Get(iconPoolName, effectIconPrefab.gameObject, effectContent, worldPositionStays: false);
            Image icon = item.GetComponent<Image>();
            item.SetActive(false);
            item.transform.SetAsLastSibling();
            icons.Add(effect, icon);
            LoadIcon(effect, icon, effect.Definition.HudIcon, iconVersion);
        }

        /// <summary>从右侧裁剪填充，保留预制体上的矩形尺寸和九宫格图形。</summary>
        /// <param name="mask">承载填充图的遮罩。</param>
        /// <param name="ratio">填充比例，零表示隐藏。</param>
        private static void SetFillClip(RectMask2D mask, float ratio)
        {
            bool visible = ratio > 0f;
            if (visible)
            {
                Vector4 padding = mask.padding;
                float rightPadding = Mathf.Max(0f, mask.rectTransform.rect.width - padding.x) * (1f - ratio);
                if (!Mathf.Approximately(padding.z, rightPadding))
                {
                    padding.z = rightPadding;
                    mask.padding = padding;
                }
            }
            if (mask.gameObject.activeSelf != visible) mask.gameObject.SetActive(visible);
        }

        /// <summary>把单位世界坐标投影到屏幕，并将血条底部中点放到该位置。</summary>
        /// <param name="unit">血条对应的战斗单位。</param>
        /// <param name="camera">用于投影世界坐标的战斗相机。</param>
        /// <param name="uiCamera">承载 Canvas 的相机，Overlay 模式传 null。</param>
        internal void UpdatePosition(BattleUnitState unit, Camera camera, Camera uiCamera)
        {
            if (unit.Stats.IsBoss)
            {
                SetActive(true);
                return;
            }

            if (target != null && camera != null && unit.IsAlive)
            {
                Vector3 screen = camera.WorldToScreenPoint(target.position + Vector3.up * hudHeight);
                if (screen.z > 0f && RectTransformUtility.ScreenPointToWorldPointInRectangle(
                        (RectTransform)root.parent, screen, uiCamera, out Vector3 position))
                {
                    Vector3 barBottom = hpBar.TransformPoint(new Vector2(hpBar.rect.center.x, hpBar.rect.yMin));
                    root.position = position + (root.position - barBottom);
                    SetActive(true);
                    return;
                }
            }

            SetActive(false);
        }

        /// <summary>清理绑定并回收图标，准备复用血条。</summary>
        internal void Release()
        {
            iconVersion++;
            SetActive(false);
            target = null;
            if (boundEffects != null)
            {
                boundEffects.EffectRegistered -= AddEffectIcon;
                boundEffects.EffectUnregistered -= RemoveEffectIcon;
                boundEffects = null;
            }
            foreach (Image icon in icons.Values) RecycleIcon(icon);
            icons.Clear();
            owner = null;
        }

        /// <summary>异步加载图标，并在绑定未变化时显示。</summary>
        /// <param name="effect">持有此图标的效果实例。</param>
        /// <param name="icon">绑定到该效果的图标控件。</param>
        /// <param name="address">图标地址。</param>
        /// <param name="version">请求发起时的血条绑定版本。</param>
        private async void LoadIcon(EffectInstance effect, Image icon, string address, int version)
        {
            if (owner == null) return;
            Sprite sprite = await owner.LoadSpriteAsync(address);
            if (this == null || owner == null || icon == null || sprite == null || version != iconVersion || !effect.IsRegistered
                || !icons.TryGetValue(effect, out Image current) || current != icon) return;
            icon.sprite = sprite;
            icon.gameObject.SetActive(true);
        }

        /// <summary>按注销的效果实例查找并归还对应图标。</summary>
        /// <param name="effect">注销的效果实例。</param>
        private void RemoveEffectIcon(EffectInstance effect)
        {
            if (!icons.TryGetValue(effect, out Image icon)) return;
            icons.Remove(effect);
            RecycleIcon(icon);
        }

        /// <summary>清空图标并归还公共对象池。</summary>
        /// <param name="icon">待清理的图标控件。</param>
        private void RecycleIcon(Image icon)
        {
            if (icon == null) return;
            icon.sprite = null;
            ObjectsPool.Existing?.Put(iconPoolName, icon.gameObject, worldPositionStays: false);
        }
    }
}
