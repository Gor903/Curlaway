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
            float halfOutline = halfBody + config.arrowOutlineWidth * scale;
            var chevron = new Vec2[3];

            foreach (Line line in board.Lines)
            {
                Polyline path = LineShape.Build(line, Mathf.Max(1, style.arcSegments), config.HeadStraight);
                float headLength = Mathf.Min(config.HeadStraight, path.Length);
                Chevron.Build(path.PointAt(path.Length), line.HeadDirection, headLength, config.arrowSize * 0.5f, chevron);
                Vector2 wingA = Place(chevron[0], origin, scale), tip = Place(chevron[1], origin, scale), wingB = Place(chevron[2], origin, scale);

                AddSegment(vh, wingA, tip, halfOutline, style.Outline);
                AddSegment(vh, tip, wingB, halfOutline, style.Outline);
                for (int i = 1; i < path.Points.Count; i++)
                    AddSegment(vh, Place(path.Points[i - 1], origin, scale), Place(path.Points[i], origin, scale), halfBody, style.Accent(line.Id));
                AddSegment(vh, wingA, tip, halfBody, style.Foreground);
                AddSegment(vh, tip, wingB, halfBody, style.Foreground);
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

        Color Faded(Color c)
        {
            c.a *= color.a;
            return c;
        }
    }
}
