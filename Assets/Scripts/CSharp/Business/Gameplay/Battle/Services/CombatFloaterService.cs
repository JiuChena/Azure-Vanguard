using System.Collections.Generic;
using UnityEngine;
using UnityEngine.U2D;
using UnityEngine.UI;

namespace Business.Gameplay.Battle
{
    public enum FloaterNumberType { Damage, Heal, Shield }
    public enum FloaterSpecialType { Weak, Resist, Block, Immune, Miss }

    /// <summary>持有跳字对象池并统一推进动画。</summary>
    public sealed class CombatFloaterService : ICombatSubservice
    {
        private const int PrewarmCount = 32;
        private const int MaxActive = 128;
        // 暴击数字原始高度，单位为 Canvas 本地 UI 单位。
        private const float CriticalDigitHeight = 36f;

        // 未单独配置的伤害跳字间距，单位为 Canvas 本地 UI 单位。新跳字读取当前值。
        public static float DamageDigitSpacing = -3f;

        // 活跃跳字与空闲视图由当前 HUD 持有。
        private readonly List<FloaterView> active = new List<FloaterView>(MaxActive);
        private readonly Stack<FloaterView> pool = new Stack<FloaterView>(MaxActive);
        // 缓存当前图集解析的字形和精灵副本。
        private readonly Dictionary<string, FloaterView.Glyph> glyphs = new Dictionary<string, FloaterView.Glyph>();
        private readonly List<Sprite> sprites = new List<Sprite>();
        private readonly FloaterView.Glyph[][] digits = new FloaterView.Glyph[3][];
        private RectTransform root;
        private Canvas canvas;
        private int sequence;
        // 以跳字类型为下标的已解析配置。
        private readonly FloaterStyle[] styles = new FloaterStyle[(int)FloaterStyleId.Miss + 1];
        // 与样式表使用同一下标，只在 HUD 初始化时解析附图。
        private readonly FloaterView.Glyph[] icons = new FloaterView.Glyph[(int)FloaterStyleId.Miss + 1];
        // 当前字形来源，用于检查拖入的 Sprite 是否属于实际图集。
        private SpriteAtlas glyphAtlas;

        /// <summary>在现有 HUD Canvas 下初始化跳字层和对象池。</summary>
        /// <param name="hud">承载战斗 HUD 的 Canvas。</param>
        /// <param name="atlas">跳字图集。</param>
        /// <param name="overrides">StatPanel 保存的外观覆盖，可为空。</param>
        internal void Begin(Canvas hud, SpriteAtlas atlas, FloaterStyle[] overrides)
        {
            Reset();
            if (hud == null || atlas == null) return;
            canvas = hud;
            root = (RectTransform)new GameObject("Floater", typeof(RectTransform)).transform;
            root.SetParent(hud.transform, false);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            // 未自定义的类型沿用原有尺寸。
            for (int i = 0; i < styles.Length; i++) styles[i] = FloaterStyle.DefaultFor((FloaterStyleId)i);
            if (overrides != null)
            {
                foreach (var entry in overrides)
                {
                    var style = entry;
                    style.NormalizeDamageIcon();
                    if ((uint)style.Id < (uint)styles.Length && style.IsValid) styles[(int)style.Id] = style;
                }
            }

            LoadGlyphs(atlas);
            for (int i = 0; i < styles.Length; i++) icons[i] = ResolveIcon(styles[i]);
            for (int i = 0; i < PrewarmCount; i++) pool.Push(CreateView());
        }

        /// <summary>缓存当前图集的字形与数字样式，副本由 Reset 释放。</summary>
        /// <param name="atlas">已打包的跳字图集。</param>
        internal void LoadGlyphs(SpriteAtlas atlas)
        {
            glyphAtlas = atlas;
            var packed = new Sprite[atlas.spriteCount];
            int count = atlas.GetSprites(packed);
            for (int i = 0; i < count; i++)
            {
                Sprite sprite = packed[i];
                sprites.Add(sprite);
                string name = sprite.name.Replace("(Clone)", "");
                glyphs[name] = new FloaterView.Glyph(sprite);
            }
            string[] families = { "Normal", "Weak", "Resist" };
            for (int family = 0; family < families.Length; family++)
            {
                digits[family] = new FloaterView.Glyph[10];
                for (int digit = 0; digit < 10; digit++)
                {
                    if (glyphs.TryGetValue($"D_Font_{families[family]}_{digit}", out var glyph))
                        digits[family][digit] = glyph;
                }
            }
        }

#if UNITY_EDITOR
        // 保存前检查底板能与四套数字合绘，切换到其他样式后也不能绕过。
        internal bool CanDrawCriticalPlate(FloaterStyle style)
        {
            var plate = ResolveIcon(style);
            if (plate == null) return false;
            foreach (var family in digits)
            {
                if (family == null) return false;
                foreach (var digit in family)
                    if (digit == null || digit.Texture != plate.Texture) return false;
            }
            return true;
        }

        /// <summary>用战斗实际字形、尺寸和排版填充编辑器预览网格。</summary>
        /// <param name="mesh">用于读取实际 UI 顶点和索引的网格。</param>
        /// <param name="buffer">复用的十位数字字形缓冲区。</param>
        /// <param name="amount">示例数值，状态样式忽略此参数。</param>
        /// <param name="style">要预览的跳字类型和外观。</param>
        /// <param name="attackAttribute">示例攻击属性，与暴击样式独立。</param>
        /// <param name="bounds">主内容网格边界。</param>
        /// <param name="reference">偏移前的参考点。</param>
        /// <param name="hasIcon">附加图标是否确实绘入预览。</param>
        /// <returns>预览网格使用的图集纹理，缺少字形时为空。</returns>
        internal Texture BuildPreview(VertexHelper mesh, FloaterView.Glyph[] buffer, int amount, FloaterStyle style,
            string attackAttribute, out Rect bounds, out Vector2 reference, out bool hasIcon)
        {
            bounds = default;
            reference = default;
            hasIcon = false;

            // 用与实战相同的字形家族和原始高度生成主内容。
            int first;
            float height;
            float spacing = 0f;
            Color32 tint = Color.white;
            if (IsNumber(style.Id))
            {
                var family = GetNumberAppearance(style.Id, attackAttribute, out height, out tint);
                if (family == null) return null;
                spacing = style.EffectiveDigitSpacing;
                first = FloaterView.WriteDigits(amount, family, buffer);
            }
            else
            {
                if (!glyphs.TryGetValue(SymbolName(style.Id), out var symbol)) return null;
                first = buffer.Length - 1;
                buffer[first] = symbol;
                height = SymbolHeight;
            }
            for (int i = first; i < buffer.Length; i++)
                if (buffer[i] == null) return null;

            // 网格使用主内容的图集页，附图与它合绘。
            var icon = ResolveIcon(style);
            hasIcon = icon != null && icon.Texture == buffer[first].Texture;
            FloaterView.BuildMesh(mesh, buffer, first, height, spacing, tint, icon, style, out bounds, out reference);
            return buffer[first].Texture;
        }
#endif

        /// <summary>在受影响单位的世界坐标上生成一个数值跳字。</summary>
        /// <param name="type">伤害、治疗或护盾。</param>
        /// <param name="amount">实际结算的正整数。</param>
        /// <param name="worldPosition">本次事件发生时单位的世界坐标。</param>
        /// <param name="isCritical">是否播放暴击表现。</param>
        /// <param name="attackAttribute">伤害属性来源的攻击属性，留空显示白字。</param>
        public void ApplyFloater_Number(FloaterNumberType type, int amount, Vector3 worldPosition,
            bool isCritical = false, string attackAttribute = null)
        {
            if (root == null || amount <= 0) return;
            var id = type switch
            {
                FloaterNumberType.Heal => FloaterStyleId.Heal,
                FloaterNumberType.Shield => FloaterStyleId.Shield,
                _ => isCritical ? FloaterStyleId.Critical : FloaterStyleId.Damage
            };

            var family = GetNumberAppearance(id, attackAttribute, out float height, out Color32 tint);
            var style = styles[(int)id];
            var view = TakeView();
            view.SetNumber(amount, family, tint, height, style.EffectiveDigitSpacing, icons[(int)id], style);
            Start(view, worldPosition + Vector3.up * 1.2f, id == FloaterStyleId.Critical, 0f);
        }

        /// <summary>在受影响单位的世界坐标上生成一个状态跳字。</summary>
        /// <param name="type">要显示的状态。</param>
        /// <param name="worldPosition">本次事件发生时单位的世界坐标。</param>
        public void ApplyFloater_Special(FloaterSpecialType type, Vector3 worldPosition)
        {
            if (root == null) return;
            if ((uint)type > (uint)FloaterSpecialType.Miss) return;
            var id = FloaterStyleId.Weak + (int)type;
            if (!glyphs.TryGetValue(SymbolName(id), out var glyph)) return;
            var style = styles[(int)id];
            var view = TakeView();
            view.SetSymbol(glyph, SymbolHeight, icons[(int)id], style);
            Start(view, worldPosition + Vector3.up * 1.2f, false, 32f);
        }

        /// <summary>在镜头更新后投影出生点并更新跳字位置、缩放和透明度。</summary>
        /// <param name="worldCamera">战斗相机。</param>
        /// <param name="deltaTime">受战斗暂停影响的帧时长。</param>
        internal void Tick(Camera worldCamera, float deltaTime)
        {
            if (root == null || active.Count == 0) return;
            Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var view = active[i];
                view.Age += deltaTime;
                if (view.Age >= view.Duration)
                {
                    view.gameObject.SetActive(false);
                    pool.Push(view);
                    active.RemoveAt(i);
                    continue;
                }

                Vector3 screen = worldCamera != null ? worldCamera.WorldToScreenPoint(view.Origin) : Vector3.back;
                if (screen.z <= 0f || !RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, uiCamera, out Vector2 point))
                {
                    view.gameObject.SetActive(false);
                    continue;
                }

                float t = view.Age / view.Duration;
                float pop = Mathf.Max(0f, Mathf.Sin(Mathf.Clamp01(t / 0.28f) * Mathf.PI));
                float lift = 1f - (1f - t) * (1f - t);
                view.rectTransform.anchoredPosition = point + new Vector2(view.Drift * (0.25f + 0.75f * t),
                    view.Lane + 72f * lift);
                view.rectTransform.localScale = Vector3.one * Mathf.Lerp(view.MinScale, view.MaxScale, pop);
                view.canvasRenderer.SetAlpha(1f - Mathf.SmoothStep(0f, 1f, (t - 0.58f) / 0.42f));
                if (!view.gameObject.activeSelf) view.gameObject.SetActive(true);
            }
        }

        // 状态标签缩放前的高度，单位为 Canvas 本地 UI 单位。
        private const float SymbolHeight = 23f;

        /// <summary>判断该样式的主内容是否为数字。</summary>
        /// <param name="id">跳字类型。</param>
        /// <returns>伤害、暴击、回血和护盾返回 true。</returns>
        internal static bool IsNumber(FloaterStyleId id) => id <= FloaterStyleId.Shield;

        /// <summary>按类型确定数字字形、排版参数和颜色。</summary>
        /// <param name="id">数字跳字类型。</param>
        /// <param name="attackAttribute">决定数字颜色的攻击属性。</param>
        /// <param name="height">字形原始高度。</param>
        /// <param name="tint">数字顶点颜色。</param>
        /// <returns>当前样式的十个字形。</returns>
        private FloaterView.Glyph[] GetNumberAppearance(FloaterStyleId id, string attackAttribute,
            out float height, out Color32 tint)
        {
            bool damage = id == FloaterStyleId.Damage || id == FloaterStyleId.Critical;
            height = id == FloaterStyleId.Critical ? CriticalDigitHeight : 28f;
            tint = id switch
            {
                FloaterStyleId.Heal => new Color(0.38f, 1f, 0.45f),
                FloaterStyleId.Shield => new Color(0.46f, 0.84f, 1f),
                _ => Color.white
            };

            if (!damage) return digits[0];

            // 图集旧名仅代表字形。暴击底板和克制标签独立绘制，均不改变数字颜色。
            switch (attackAttribute)
            {
                case "Piercing": return digits[1]; // Weak 黄字
                case "Special": return digits[2];  // Resist 蓝字
                case "Explosive":
                    tint = new Color32(255, 84, 84, 255);
                    return digits[0]; // 白色字面染红，保留深色描边以区分红色暴击底板
                default: return digits[0];
            }
        }

        /// <summary>取得状态标签在图集中的固定主字形名称。</summary>
        /// <param name="id">已验证的状态跳字类型。</param>
        /// <returns>主字形名称。</returns>
        private static string SymbolName(FloaterStyleId id) => id switch
        {
            FloaterStyleId.Weak => "Weak",
            FloaterStyleId.Resist => "Resist",
            FloaterStyleId.Block => "Block_0",
            FloaterStyleId.Immune => "Immune",
            _ => "Miss"
        };

        /// <summary>从缓存解析附加图标。</summary>
        /// <param name="style">当前跳字设置。</param>
        /// <returns>有效图集字形，留空或找不到时返回 null。</returns>
        private FloaterView.Glyph ResolveIcon(FloaterStyle style)
        {
            // 使用已打包字形的纹理与 UV，并验证引用确实属于 Floater 图集。
            string name = style.LegacyIcon;
            if (style.IconSprite != null)
            {
                if (glyphAtlas == null || !glyphAtlas.CanBindTo(style.IconSprite)) return null;
                name = style.IconSprite.name;
            }
            return !string.IsNullOrEmpty(name) && glyphs.TryGetValue(name, out var icon) ? icon : null;
        }

        /// <summary>释放当前战斗的跳字视图和图集副本。</summary>
        public void Reset()
        {
            if (root != null)
            {
                root.gameObject.SetActive(false);
                Destroy(root.gameObject);
            }
            foreach (var sprite in sprites) Destroy(sprite);
            active.Clear();
            pool.Clear();
            sprites.Clear();
            glyphs.Clear();
            System.Array.Clear(digits, 0, digits.Length);
            System.Array.Clear(icons, 0, icons.Length);
            System.Array.Clear(styles, 0, styles.Length);
            glyphAtlas = null;
            root = null;
            canvas = null;
            sequence = 0;
        }

        /// <summary>取空闲视图，达到上限时替换最早播出的跳字。</summary>
        private FloaterView TakeView()
        {
            if (pool.Count > 0) return pool.Pop();
            if (active.Count < MaxActive) return CreateView();
            var view = active[0];
            active.RemoveAt(0);
            view.gameObject.SetActive(false);
            return view;
        }

        /// <summary>创建池中可复用的单组件字形视图。</summary>
        private FloaterView CreateView()
        {
            var go = new GameObject("Floater", typeof(RectTransform), typeof(CanvasRenderer));
            go.SetActive(false);
            go.transform.SetParent(root, false);
            var view = go.AddComponent<FloaterView>();
            view.raycastTarget = false;
            view.maskable = false;
            return view;
        }

        /// <summary>设置播放状态，首次投影后才显示视图。</summary>
        private void Start(FloaterView view, Vector3 origin, bool critical, float lane)
        {
            sequence = (sequence + 1) % 7;
            view.Origin = origin;
            view.Drift = (sequence - 3) * 12f;
            view.Age = 0f;
            view.Duration = critical ? 0.97f : 0.78f;
            view.Lane = lane;
            view.transform.SetAsLastSibling();
            active.Add(view);
        }

        /// <summary>根据当前编辑器模式释放服务创建的对象。</summary>
        private static void Destroy(Object instance)
        {
            if (Application.isPlaying) Object.Destroy(instance);
            else Object.DestroyImmediate(instance);
        }
    }
}
