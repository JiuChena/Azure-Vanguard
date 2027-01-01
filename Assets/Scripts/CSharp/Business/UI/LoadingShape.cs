using UnityEngine;
using UnityEngine.UI;

namespace Business.UI
{
    /// <summary>Draws static loading decorations with the default UI material.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class LoadingShape : MaskableGraphic
    {
        // Selects the plus grid instead of the rounded triangle.
        [SerializeField, Tooltip("Draw a 3 by 3 grid of plus signs instead of a rounded triangle.")]
        private bool plusSigns;

        /// <summary>Builds the static mesh; the Animator handles all motion.</summary>
        /// <param name="vertices">The UI vertex buffer for this graphic.</param>
        protected override void OnPopulateMesh(VertexHelper vertices)
        {
            vertices.Clear();
            Rect rect = GetPixelAdjustedRect();
            if (!plusSigns)
            {
                if (rect.width <= 0f || rect.height <= 0f) return;

                Vector2 top = new Vector2(rect.center.x, rect.yMax);
                Vector2 right = new Vector2(rect.xMax, rect.yMin);
                Vector2 left = new Vector2(rect.xMin, rect.yMin);
                float trim = Mathf.Min(rect.width, rect.height) * 0.14f;
                vertices.AddVert((top + right + left) / 3f, color, Vector2.zero);
                AddRoundedCorner(vertices, left, top, right, trim);
                AddRoundedCorner(vertices, top, right, left, trim);
                AddRoundedCorner(vertices, right, left, top, trim);

                int last = vertices.currentVertCount - 1;
                for (int index = 1; index < last; index++) vertices.AddTriangle(0, index, index + 1);
                vertices.AddTriangle(0, last, 1);
                return;
            }

            for (int row = 0; row < 3; row++)
            {
                for (int column = 0; column < 3; column++)
                    AddPlus(vertices, rect, 0.2f + column * 0.3f, 0.18f + row * 0.32f, 14f);
            }
        }

        /// <summary>Adds a circular arc tangent to the two straight edges.</summary>
        /// <param name="vertices">The UI vertex buffer.</param>
        /// <param name="previous">The preceding tip in clockwise order.</param>
        /// <param name="tip">The original sharp tip.</param>
        /// <param name="next">The following tip in clockwise order.</param>
        /// <param name="trim">The distance to trim along each adjacent edge, in UI units.</param>
        private void AddRoundedCorner(VertexHelper vertices, Vector2 previous, Vector2 tip, Vector2 next, float trim)
        {
            Vector2 previousEdge = (previous - tip).normalized;
            Vector2 nextEdge = (next - tip).normalized;
            Vector2 start = tip + previousEdge * trim;
            Vector2 end = tip + nextEdge * trim;
            float sine = Mathf.Abs(previousEdge.x * nextEdge.y - previousEdge.y * nextEdge.x);
            float radius = trim * sine / Mathf.Max(1f + Vector2.Dot(previousEdge, nextEdge), 0.001f);
            Vector2 center = start + Vector2.Perpendicular(previousEdge) * radius;
            Vector2 startRadius = start - center;
            float startAngle = Mathf.Atan2(startRadius.y, startRadius.x);
            float sweep = Vector2.SignedAngle(startRadius, end - center) * Mathf.Deg2Rad;

            const int segments = 10;
            for (int step = 0; step <= segments; step++)
            {
                float angle = startAngle + sweep * step / segments;
                Vector2 point = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                vertices.AddVert(point, color, Vector2.zero);
            }
        }

        /// <summary>Adds one thin plus at a normalized position in the graphic.</summary>
        /// <param name="vertices">The UI vertex buffer.</param>
        /// <param name="rect">The stretched decoration area.</param>
        /// <param name="x">Horizontal position from left to right.</param>
        /// <param name="y">Vertical position from bottom to top.</param>
        /// <param name="radius">Half the width and height, in UI units.</param>
        private void AddPlus(VertexHelper vertices, Rect rect, float x, float y, float radius)
        {
            Vector2 center = Rect.NormalizedToPoint(rect, new Vector2(x, y));
            const float halfStroke = 1.1f;
            AddQuad(vertices, center.x - radius, center.y - halfStroke, center.x + radius, center.y + halfStroke);
            AddQuad(vertices, center.x - halfStroke, center.y + halfStroke, center.x + halfStroke, center.y + radius);
            AddQuad(vertices, center.x - halfStroke, center.y - radius, center.x + halfStroke, center.y - halfStroke);
        }

        /// <summary>Adds a rectangle without overlapping neighboring strokes.</summary>
        /// <param name="vertices">The UI vertex buffer.</param>
        /// <param name="left">Left edge.</param>
        /// <param name="bottom">Bottom edge.</param>
        /// <param name="right">Right edge.</param>
        /// <param name="top">Top edge.</param>
        private void AddQuad(VertexHelper vertices, float left, float bottom, float right, float top)
        {
            int index = vertices.currentVertCount;
            vertices.AddVert(new Vector2(left, bottom), color, Vector2.zero);
            vertices.AddVert(new Vector2(left, top), color, Vector2.zero);
            vertices.AddVert(new Vector2(right, top), color, Vector2.zero);
            vertices.AddVert(new Vector2(right, bottom), color, Vector2.zero);
            vertices.AddTriangle(index, index + 1, index + 2);
            vertices.AddTriangle(index + 2, index + 3, index);
        }
    }
}
