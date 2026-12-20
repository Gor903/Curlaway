using System.Collections.Generic;
using Curlaway.Core;
using Curlaway.Gameplay;
using Curlaway.Themes;
using UnityEngine;
using UnityEngine.UI;

namespace Curlaway.UI
{
    // A sample board drawn in one style, as a UI mesh; it mirrors the line look closely enough to choose by, with mitred joins and no caps.
    public sealed class StylePreview : MaskableGraphic
    {
        StyleAsset style;
        Board board;
        GameplayConfig config;

        public void Set(StyleAsset newStyle, Board sample, GameplayConfig newConfig)
        {
            style = newStyle;
            board = sample;
            config = newConfig;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (style == null || board == null || config == null) return;

            Rect rect = GetPixelAdjustedRect();
            float scale = Mathf.Min(rect.width / board.Width, rect.height / board.Height);
            var origin = new Vector2(rect.center.x - board.Width * scale * 0.5f, rect.center.y - board.Height * scale * 0.5f);
            float halfBody = config.ClampLineWidth(style.lineWidth) * scale * 0.5f;
            float halfOutline = halfBody + config.arrowOutlineWidth * scale;
            var chevron = new Vec2[3];
            var points = new List<Vector2>();
            var arrow = new List<Vector2>(3);

            foreach (Line line in board.Lines)
            {
                Polyline path = LineShape.Build(line, Mathf.Max(1, style.arcSegments), config.HeadStraight);
                float headLength = Mathf.Min(config.HeadStraight, path.Length);
                Chevron.Build(path.PointAt(path.Length), line.HeadDirection, headLength, config.arrowSize * 0.5f, chevron);

                arrow.Clear();
                for (int i = 0; i < 3; i++) arrow.Add(Place(chevron[i], origin, scale));
                AddStrip(vh, arrow, halfOutline, style.Outline);

                points.Clear();
                foreach (Vec2 p in path.Points) points.Add(Place(p, origin, scale));
                AddStrip(vh, points, halfBody, style.Accent(line.Id));
                AddStrip(vh, arrow, halfBody, style.Foreground);
            }
        }

        static Vector2 Place(Vec2 p, Vector2 origin, float scale)
        {
            return origin + new Vector2(p.X, p.Y) * scale;
        }

        // Longest a mitred corner may reach, in half widths: the chevron's point is the sharpest turn drawn and stays under it.
        const float MiterLimit = 2.2f;

        // One strip through every point with mitred joins, so curves have no notch outside a bend and no overlap inside it.
        void AddStrip(VertexHelper vh, List<Vector2> points, float half, Color c)
        {
            if (points.Count < 2) return;
            Color32 color = Faded(c);
            int start = vh.currentVertCount;
            for (int i = 0; i < points.Count; i++)
            {
                Vector2 before = i > 0 ? (points[i] - points[i - 1]).normalized : (points[1] - points[0]).normalized;
                Vector2 after = i + 1 < points.Count ? (points[i + 1] - points[i]).normalized : before;
                if (before == Vector2.zero) before = after;
                if (after == Vector2.zero) after = before;
                Vector2 n1 = new Vector2(-before.y, before.x), n2 = new Vector2(-after.y, after.x);
                Vector2 miter = (n1 + n2).normalized;
                if (miter == Vector2.zero) miter = n1;
                float cos = Vector2.Dot(miter, n1);
                float reach = half / Mathf.Max(cos, 1f / MiterLimit);
                vh.AddVert(points[i] - miter * reach, color, Vector2.zero);
                vh.AddVert(points[i] + miter * reach, color, Vector2.zero);
            }
            for (int i = 0; i + 1 < points.Count; i++)
            {
                int a = start + i * 2;
                vh.AddTriangle(a, a + 1, a + 3);
                vh.AddTriangle(a, a + 3, a + 2);
            }
        }

        Color Faded(Color c)
        {
            c.a *= color.a;
            return c;
        }
    }
}
