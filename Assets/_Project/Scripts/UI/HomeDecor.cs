using System.Collections.Generic;
using Curlaway.Core;
using Curlaway.Gameplay;
using Curlaway.Themes;
using UnityEngine;
using UnityEngine.UI;

namespace Curlaway.UI
{
    // The Home screen's decoration as one UI mesh: faint lines entering from the screen edges, drifting in and out,
    // and a small knot above the title that clears itself one line at a time and fills again.
    // This uGUI's Graphic no longer adds a CanvasRenderer by itself, and without one nothing is drawn.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class HomeDecor : MaskableGraphic
    {
        // The knot's box, as fractions of this rect: above the title, between the edge lines.
        static readonly Rect KnotArea = new Rect(0.25f, 0.75f, 0.5f, 0.2f);
        // Edge lines sit on a grid this many cells across; the buttons span columns 2 to 7.
        const int EdgeColumns = 10;
        // Spreads the edge lines' drift so they don't breathe in step.
        const float DriftPhaseStep = 1.3f;

        // x counts from the left edge; y counts up from the bottom edge, or for top lines down from the top edge (row -1 touches it).
        static readonly EdgeLine[] Edges =
        {
            new EdgeLine(true, Direction.Up, -1, -2, 0, -2, 1, -2, 1, -1),
            new EdgeLine(true, Direction.Right, 10, -6, 9, -6, 8, -6, 8, -7, 8, -8, 9, -8),
            new EdgeLine(false, Direction.Up, -1, 2, 0, 2, 1, 2, 1, 3, 1, 4, 1, 5, 1, 6),
            new EdgeLine(false, Direction.Left, 10, 5, 9, 5, 9, 4, 9, 3, 9, 2, 9, 1, 9, 0, 8, 0, 7, 0, 6, 0),
            new EdgeLine(false, Direction.Right, -1, 1, 0, 1, 0, 0, 1, 0, 2, 0, 3, 0),
        };

        StyleAsset style;
        GameplayConfig config;
        HomeKnot knot;
        float clock;

        Polyline[] edgePaths;
        Vec2[][] edgeHeads;
        readonly List<Line> knotLines = new List<Line>();
        readonly Dictionary<int, Polyline> knotPaths = new Dictionary<int, Polyline>();
        int builtGeneration = -1;
        Vec2[] frame = new Vec2[0];
        readonly Vec2[] chevron = new Vec2[3];
        readonly List<Vector2> points = new List<Vector2>();
        readonly List<Vector2> arrow = new List<Vector2>(3);

        public HomeKnot Knot => knot;

        public void Show(StyleAsset newStyle, GameplayConfig newConfig)
        {
            style = newStyle;
            config = newConfig;
            raycastTarget = false;
            if (knot == null)
                knot = new HomeKnot(config.home, (ulong)System.Environment.TickCount, Mathf.Max(1, config.arcSegments), config.HeadStraight);
            BuildEdges();
            builtGeneration = -1;
            SetVerticesDirty();
        }

        void Update()
        {
            if (knot == null) return;
            float seconds = Time.unscaledDeltaTime;
            clock += seconds;
            knot.Advance(seconds);
            SetVerticesDirty();
        }

        void BuildEdges()
        {
            int segments = Mathf.Max(1, style.arcSegments);
            edgePaths = new Polyline[Edges.Length];
            edgeHeads = new Vec2[Edges.Length][];
            for (int i = 0; i < Edges.Length; i++)
            {
                Line line = Edges[i].Line;
                Polyline path = LineShape.Build(line, segments, config.HeadStraight);
                edgePaths[i] = path;
                edgeHeads[i] = new Vec2[3];
                Chevron.Build(path.PointAt(path.Length), line.HeadDirection, Mathf.Min(config.HeadStraight, path.Length), config.arrowSize * 0.5f, edgeHeads[i]);
            }
        }

        void BuildKnot()
        {
            knotLines.Clear();
            knotPaths.Clear();
            int segments = Mathf.Max(1, style.arcSegments);
            foreach (Line line in knot.Board.Lines)
            {
                knotLines.Add(line);
                knotPaths[line.Id] = LineShape.Build(line, segments, config.HeadStraight);
            }
            builtGeneration = knot.Generation;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (style == null || config == null || knot == null) return;
            Rect rect = GetPixelAdjustedRect();
            float halfWidth = config.ClampLineWidth(style.lineWidth) * 0.5f;
            AddEdges(vh, rect, halfWidth);
            AddKnot(vh, rect, halfWidth);
        }

        void AddEdges(VertexHelper vh, Rect rect, float halfWidth)
        {
            HomeDecorConfig home = config.home;
            float cell = rect.width / EdgeColumns;
            // Blended over the background, not see-through, so the chevron and body don't darken where they overlap.
            Color tone = Color.Lerp(style.Background, style.Foreground, home.edgeStrength);
            tone.a = color.a;
            float cycle = home.driftSeconds > 0f ? clock * 2f * Mathf.PI / home.driftSeconds : 0f;
            for (int i = 0; i < Edges.Length; i++)
            {
                EdgeLine edge = Edges[i];
                Vector2 origin = edge.Top ? new Vector2(rect.xMin, rect.yMax) : rect.min;
                Vec2 drift = edge.Entry * (home.driftCells * Mathf.Sin(cycle + i * DriftPhaseStep));

                points.Clear();
                foreach (Vec2 p in edgePaths[i].Points) points.Add(Place(p + drift, origin, cell));
                StripMesh.Add(vh, points, halfWidth * cell, tone);
                arrow.Clear();
                foreach (Vec2 p in edgeHeads[i]) arrow.Add(Place(p + drift, origin, cell));
                StripMesh.Add(vh, arrow, halfWidth * cell, tone);
            }
        }

        void AddKnot(VertexHelper vh, Rect rect, float halfWidth)
        {
            if (builtGeneration != knot.Generation) BuildKnot();
            Board board = knot.Board;
            var area = new Rect(rect.x + KnotArea.x * rect.width, rect.y + KnotArea.y * rect.height, KnotArea.width * rect.width, KnotArea.height * rect.height);
            float scale = Mathf.Min(area.width / board.Width, area.height / board.Height);
            var origin = new Vector2(area.center.x - board.Width * scale * 0.5f, area.center.y - board.Height * scale * 0.5f);
            float halfBody = halfWidth * scale;
            float halfOutline = halfBody + config.arrowOutlineWidth * scale;
            float headLength = config.HeadStraight;

            foreach (Line line in knotLines)
            {
                if (!board.HasLine(line.Id)) continue;
                float alpha = knot.Appear * color.a;
                points.Clear();
                Vec2 tip;
                if (line.Id == knot.SlidingId)
                {
                    alpha *= knot.SlideAlpha;
                    if (frame.Length < knot.Slide.MaxFramePoints) frame = new Vec2[knot.Slide.MaxFramePoints];
                    int count = knot.Slide.Frame(knot.Distance, frame);
                    for (int k = 0; k < count; k++) points.Add(Place(frame[k], origin, scale));
                    tip = frame[count - 1];
                }
                else
                {
                    Polyline path = knotPaths[line.Id];
                    foreach (Vec2 p in path.Points) points.Add(Place(p, origin, scale));
                    tip = path.PointAt(path.Length);
                    headLength = Mathf.Min(config.HeadStraight, path.Length);
                }
                if (alpha <= 0f) continue;

                Chevron.Build(tip, line.HeadDirection, headLength, config.arrowSize * 0.5f, chevron);
                arrow.Clear();
                for (int k = 0; k < 3; k++) arrow.Add(Place(chevron[k], origin, scale));
                StripMesh.Add(vh, arrow, halfOutline, Faded(style.Outline, alpha));
                StripMesh.Add(vh, points, halfBody, Faded(style.Accent(line.Id), alpha));
                StripMesh.Add(vh, arrow, halfBody, Faded(style.Foreground, alpha));
                headLength = config.HeadStraight;
            }
        }

        static Color Faded(Color c, float alpha)
        {
            c.a *= alpha;
            return c;
        }

        static Vector2 Place(Vec2 p, Vector2 origin, float scale)
        {
            return origin + new Vector2(p.X, p.Y) * scale;
        }

        readonly struct EdgeLine
        {
            public readonly bool Top;
            public readonly Line Line;
            // The way the line comes in from the edge; it drifts along this.
            public readonly Vec2 Entry;

            public EdgeLine(bool top, Direction head, params int[] xy)
            {
                var cells = new GridPos[xy.Length / 2];
                for (int i = 0; i < cells.Length; i++) cells[i] = new GridPos(xy[2 * i], xy[2 * i + 1]);
                Top = top;
                Line = new Line(0, cells, head);
                Entry = Vec2.Of(cells[0].DirectionTo(cells[1]).Value);
            }
        }
    }
}
