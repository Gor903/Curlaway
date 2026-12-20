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

        void AddStrip(VertexHelper vh, List<Vector2> points, float half, Color c)
        {
            StripMesh.Add(vh, points, half, Faded(c));
        }

        Color Faded(Color c)
        {
            c.a *= color.a;
            return c;
        }
    }
}
