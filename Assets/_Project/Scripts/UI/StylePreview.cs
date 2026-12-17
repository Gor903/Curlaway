using Curlaway.Core;
using Curlaway.Gameplay;
using Curlaway.Themes;
using UnityEngine;
using UnityEngine.UI;

namespace Curlaway.UI
{
    // A sample board drawn in one style, as a UI mesh; it mirrors the line look closely enough to choose by, with no caps.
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
            float halfHead = config.arrowSize * scale * 0.5f;
            float outline = config.arrowOutlineWidth * scale;

            foreach (Line line in board.Lines)
            {
                Polyline path = LineShape.Build(line, Mathf.Max(1, style.arcSegments), config.HeadStraight);
                float headLength = Mathf.Min(config.HeadStraight, path.Length);
                var body = path.Slice(0f, path.Length - headLength);
                Vec2 split = path.PointAt(path.Length - headLength);
                Vec2 tip = path.PointAt(path.Length);

                for (int i = 1; i < body.Count; i++)
                    AddSegment(vh, Place(body[i - 1], origin, scale), Place(body[i], origin, scale), halfBody, style.Accent(line.Id));

                Vector2 s = Place(split, origin, scale);
                Vector2 t = Place(tip, origin, scale);
                Vector2 dir = (t - s).normalized;
                if (dir == Vector2.zero) continue;
                float apex = ViewMath.OutlineApex(headLength * scale, halfHead, outline);
                AddTriangle(vh, s - dir * outline, t + dir * apex, ViewMath.OutlineBaseHalfWidth(headLength * scale, halfHead, outline), style.Outline);
                AddTriangle(vh, s, t, halfHead, style.Foreground);
            }
        }

        static Vector2 Place(Vec2 p, Vector2 origin, float scale)
        {
            return origin + new Vector2(p.X, p.Y) * scale;
        }

        void AddSegment(VertexHelper vh, Vector2 a, Vector2 b, float half, Color c)
        {
            Vector2 dir = (b - a).normalized;
            if (dir == Vector2.zero) return;
            Vector2 side = new Vector2(-dir.y, dir.x) * half;
            int start = vh.currentVertCount;
            Color32 color = Faded(c);
            vh.AddVert(a - side, color, Vector2.zero);
            vh.AddVert(a + side, color, Vector2.zero);
            vh.AddVert(b + side, color, Vector2.zero);
            vh.AddVert(b - side, color, Vector2.zero);
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start, start + 2, start + 3);
        }

        // Base across the start, apex at the end; the base is half wide on each side.
        void AddTriangle(VertexHelper vh, Vector2 from, Vector2 to, float half, Color c)
        {
            Vector2 dir = (to - from).normalized;
            Vector2 side = new Vector2(-dir.y, dir.x) * half;
            int start = vh.currentVertCount;
            Color32 color = Faded(c);
            vh.AddVert(from - side, color, Vector2.zero);
            vh.AddVert(from + side, color, Vector2.zero);
            vh.AddVert(to, color, Vector2.zero);
            vh.AddTriangle(start, start + 1, start + 2);
        }

        Color Faded(Color c)
        {
            c.a *= color.a;
            return c;
        }
    }
}
