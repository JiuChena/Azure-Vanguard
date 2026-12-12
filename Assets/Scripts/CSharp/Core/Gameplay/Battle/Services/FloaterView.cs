using UnityEngine;
using UnityEngine.UI;

#if UNITY_EDITOR
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Assembly-CSharp-Editor")]
#endif

namespace Framework.Gameplay.Battle
{
    /// <summary>用同一张图集的字形在一个 UI Graphic 中绘制跳字。</summary>
    internal sealed class FloaterView : MaskableGraphic
    {
        internal sealed class Glyph
        {
            internal readonly Texture Texture;
            internal readonly Vector2[] Vertices;
            internal readonly Vector2[] Uv;
            internal readonly ushort[] Indices;
            internal readonly float Aspect;
            // 归一化网格的四边边界及精灵轴心。
            internal readonly Rect Bounds;
            internal readonly Vector2 Pivot;

            internal Glyph(Sprite sprite)
            {
                Texture = sprite.texture;
                Vertices = sprite.vertices;
                Uv = sprite.uv;
                Indices = sprite.triangles;
                Rect rect = sprite.rect;
                Aspect = rect.width / rect.height;
                Pivot = (sprite.pivot - rect.size * 0.5f) / rect.height;
                Vector2 min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
                Vector2 max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
                for (int i = 0; i < Vertices.Length; i++)
                {
                    Vector2 vertex = Vertices[i] * (sprite.pixelsPerUnit / rect.height) + Pivot;
                    Vertices[i] = vertex;
                    min = Vector2.Min(min, vertex);
                    max = Vector2.Max(max, vertex);
                }
                Bounds = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            }
        }

        // 正整数最多十位。按从左到右的顺序存储已选字形。
        private readonly Glyph[] content = new Glyph[10];
        private int first;
        private float height;
        // 当前字形之间的额外水平间距，随本次显示内容一起设置。
        private float glyphSpacing;
        // 与当前主内容合绘的附加图标及样式，每次租用时覆盖。
        private Glyph icon;
        private FloaterStyle style;
        private Color32 tint;

        internal Vector3 Origin;
        internal float Age;
        internal float Duration;
        internal float Drift;
        internal float Lane;
        // 同一网格整体参与动画缩放。
        internal float MinScale => style.MinScale;
        internal float MaxScale => style.MaxScale;

        public override Texture mainTexture => content[first]?.Texture ?? base.mainTexture;

        /// <summary>直接从整数读取各位，复用池内缓冲区。</summary>
        /// <param name="amount">要显示的正整数。</param>
        /// <param name="digits">当前样式的 0 到 9 字形。</param>
        /// <param name="color">数字的顶点颜色。</param>
        /// <param name="pixelHeight">字形高度，单位为 UI 单位。</param>
        /// <param name="spacing">相邻字形的额外水平间距，单位为 UI 单位。</param>
        /// <param name="attachment">附加图标，无图标时传空。</param>
        /// <param name="appearance">当前类型的缩放与图标定位。</param>
        internal void SetNumber(int amount, Glyph[] digits, Color color, float pixelHeight, float spacing,
            Glyph attachment, FloaterStyle appearance)
        {
            first = WriteDigits(amount, digits, content);
            height = pixelHeight;
            glyphSpacing = spacing;
            icon = attachment;
            style = appearance;
            tint = color;
            SetAllDirty();
        }

        /// <summary>把整数转换为从左到右的图集字形。</summary>
        /// <param name="amount">要显示的非负整数。</param>
        /// <param name="digits">从 0 到 9 的图集字形。</param>
        /// <param name="buffer">至少十位的复用缓冲区。</param>
        /// <returns>写入的第一个字形下标。</returns>
        internal static int WriteDigits(int amount, Glyph[] digits, Glyph[] buffer)
        {
            int start = buffer.Length;
            do
            {
                buffer[--start] = digits[amount % 10];
                amount /= 10;
            } while (amount > 0);
            return start;
        }

        /// <summary>在同一个 Graphic 内显示单个图集标签。</summary>
        /// <param name="glyph">状态标签的主字形。</param>
        /// <param name="pixelHeight">字形高度，单位为 UI 单位。</param>
        /// <param name="attachment">附加图标，无图标时传空。</param>
        /// <param name="appearance">当前类型的缩放与图标定位。</param>
        internal void SetSymbol(Glyph glyph, float pixelHeight, Glyph attachment, FloaterStyle appearance)
        {
            first = content.Length - 1;
            content[first] = glyph;
            height = pixelHeight;
            glyphSpacing = 0f;
            icon = attachment;
            style = appearance;
            tint = Color.white;
            SetAllDirty();
        }

        /// <summary>按实际图集 UV 绘制精灵网格，兼容紧密打包。</summary>
        /// <param name="mesh">当前视图的 UI 网格。</param>
        protected override void OnPopulateMesh(VertexHelper mesh) =>
            BuildMesh(mesh, content, first, height, glyphSpacing, tint, icon, style,
                out _, out _);

        /// <summary>按实际字形排版并合绘主内容和附加图标，供战斗和预览共用。</summary>
        /// <param name="mesh">要清空并填充的 UI 网格。</param>
        /// <param name="content">待绘制的字形缓冲区。</param>
        /// <param name="first">首个待绘制的字形下标。</param>
        /// <param name="height">主字形高度，单位为 UI 单位。</param>
        /// <param name="spacing">相邻字形额外间距，单位为 UI 单位。</param>
        /// <param name="tint">主内容的顶点颜色。</param>
        /// <param name="attachment">附加图标字形，无图标时传空。</param>
        /// <param name="appearance">附加图标的尺寸和定位。</param>
        /// <param name="contentBounds">有附加图标时，返回主网格边界。</param>
        /// <param name="referencePoint">有附加图标时，返回偏移前的参考点。</param>
        internal static void BuildMesh(VertexHelper mesh, Glyph[] content, int first, float height, float spacing,
            Color32 tint, Glyph attachment, FloaterStyle appearance, out Rect contentBounds,
            out Vector2 referencePoint)
        {
            mesh.Clear();
            contentBounds = default;
            referencePoint = default;

            // 只在实际绘制的字形之间加间距，再用总宽度居中。
            float width = 0f;
            int glyphCount = 0;
            Vector2 min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            Vector2 max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            for (int i = first; i < content.Length; i++)
            {
                var glyph = content[i];
                if (glyph == null) continue;
                if (glyphCount > 0) width += spacing;
                float glyphWidth = glyph.Aspect * height;
                if (attachment != null)
                {
                    var center = new Vector2(width + glyphWidth * 0.5f, 0f);
                    min = Vector2.Min(min, center + glyph.Bounds.min * height);
                    max = Vector2.Max(max, center + glyph.Bounds.max * height);
                }
                width += glyphWidth;
                glyphCount++;
            }

            // 用数字实际顶点边界作参考，将图标轴心定位后先写入网格。
            float left = -width * 0.5f;
            if (attachment != null && glyphCount > 0)
            {
                contentBounds = Rect.MinMaxRect(min.x + left, min.y, max.x + left, max.y);
                referencePoint = appearance.Anchor switch
                {
                    FloaterAnchor.TopLeft => new Vector2(contentBounds.xMin, contentBounds.yMax),
                    FloaterAnchor.TopRight => contentBounds.max,
                    FloaterAnchor.BottomLeft => contentBounds.min,
                    FloaterAnchor.Center => contentBounds.center,
                    _ => new Vector2(contentBounds.xMax, contentBounds.yMin)
                };

                // 图集跨页时依旧只用主内容纹理，避免采样错误和增加材质。
                if (attachment.Texture == content[first]?.Texture)
                {
                    Vector2 center = referencePoint + appearance.Offset - attachment.Pivot * appearance.IconHeight;
                    AppendGlyph(mesh, attachment, center, appearance.IconHeight, Color.white);
                }
            }

            // 主内容最后写入网格，覆盖附加图标。
            for (int i = first; i < content.Length; i++)
            {
                var glyph = content[i];
                if (glyph == null) continue;
                float half = glyph.Aspect * height * 0.5f;
                AppendGlyph(mesh, glyph, new Vector2(left + half, 0f), height, tint);
                left += half * 2f + spacing;
            }
        }

        /// <summary>按指定位置、大小和颜色追加一个图集字形。</summary>
        /// <param name="mesh">当前 UI 网格。</param>
        /// <param name="glyph">要追加的图集字形。</param>
        /// <param name="center">字形中心的网格本地坐标。</param>
        /// <param name="glyphHeight">字形高度，单位为 UI 单位。</param>
        /// <param name="color">字形的顶点颜色。</param>
        private static void AppendGlyph(VertexHelper mesh, Glyph glyph, Vector2 center, float glyphHeight, Color32 color)
        {
            int start = mesh.currentVertCount;
            for (int vertex = 0; vertex < glyph.Vertices.Length; vertex++)
                mesh.AddVert(glyph.Vertices[vertex] * glyphHeight + center, color, glyph.Uv[vertex]);
            for (int triangle = 0; triangle < glyph.Indices.Length; triangle += 3)
                mesh.AddTriangle(start + glyph.Indices[triangle], start + glyph.Indices[triangle + 1],
                    start + glyph.Indices[triangle + 2]);
        }
    }
}
