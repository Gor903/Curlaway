using System;
using System.Collections.Generic;

namespace Curlaway.Core
{
    // The drawn centreline of a line: straight through cells, quarter arcs of radius half a cell at every turn,
    // ending on the head cell's edge where the arrow tip sits. Logic never uses this; only views and taps do.
    // headStraight keeps the last stretch before the tip straight, so an arrowhead drawn over it points the way the line leaves:
    // a turn inside the head cell then uses a tighter arc of radius ArcRadius - headStraight.
    public static class LineShape
    {
        public const float ArcRadius = 0.5f;
        // A turn needs some radius left, so the straight stretch stays inside the cell.
        public const float MaxHeadStraight = 0.45f;
        // Points closer than this are one point: a zero-length segment has no direction, and line renderers draw a pinch or a spike there.
        public const float MinGap = 1e-4f;
        // Unity's LineRenderer flattens short steps next to one about ten times longer, so neighbours stay well inside that.
        public const float MaxStepRatio = 8f;

        public static Polyline Build(Line line, int arcSegments, float headStraight = 0f)
        {
            if (line == null) throw new ArgumentNullException(nameof(line));
            if (arcSegments < 1) throw new ArgumentException("arcSegments must be at least 1.");
            if (headStraight < 0f || headStraight > MaxHeadStraight)
                throw new ArgumentException("headStraight must be between 0 and " + MaxHeadStraight + ".");

            var points = new List<Vec2> { Vec2.CenterOf(line.Cells[0]) };
            for (int i = 0; i < line.Length; i++)
            {
                Vec2 center = Vec2.CenterOf(line.Cells[i]);
                Direction exit = i + 1 < line.Length ? line.Cells[i].DirectionTo(line.Cells[i + 1]).Value : line.HeadDirection;
                bool isHead = i == line.Length - 1;

                if (i == 0)
                {
                    if (isHead) Add(points, center + Vec2.Of(exit) * ArcRadius);
                    continue;
                }

                Direction entry = line.Cells[i - 1].DirectionTo(line.Cells[i]).Value;
                if (entry == exit)
                {
                    Add(points, center);
                    if (isHead) Add(points, center + Vec2.Of(exit) * ArcRadius);
                }
                else if (isHead && headStraight > 0f)
                {
                    float radius = ArcRadius - headStraight;
                    // The cell edge splits the straight in, which would otherwise dwarf the tighter arc's steps.
                    Add(points, center - Vec2.Of(entry) * ArcRadius);
                    Add(points, center - Vec2.Of(entry) * radius);
                    AddArc(points, center, entry, exit, ArcSteps(arcSegments, radius, headStraight), radius);
                    Add(points, center + Vec2.Of(exit) * ArcRadius);
                }
                else
                {
                    AddArc(points, center, entry, exit, ArcSteps(arcSegments, ArcRadius, ArcRadius), ArcRadius);
                }
            }
            return new Polyline(points);
        }

        // Fewer steps when they would come out more than MaxStepRatio shorter than the straight beside the arc.
        static int ArcSteps(int segments, float radius, float neighbour)
        {
            while (segments > 1 && 2 * radius * Math.Sin(Math.PI / 4 / segments) * MaxStepRatio < neighbour) segments--;
            return segments;
        }

        // Quarter circle tangent to the cell's entry and exit axes; at ArcRadius it pivots on the corner shared by the two edges.
        static void AddArc(List<Vec2> points, Vec2 center, Direction entry, Direction exit, int segments, float radius)
        {
            Vec2 e = Vec2.Of(entry), x = Vec2.Of(exit);
            Vec2 pivot = center - e * radius + x * radius;
            Vec2 from = x * -radius;
            float start = (float)Math.Atan2(from.Y, from.X);
            // Turning left sweeps counter-clockwise around the pivot.
            float cross = -x.X * e.Y + x.Y * e.X;
            float sweep = (float)(Math.PI / 2) * (cross > 0 ? 1 : -1);
            for (int k = 0; k <= segments; k++)
            {
                float a = start + sweep * k / segments;
                Add(points, pivot + new Vec2((float)Math.Cos(a), (float)Math.Sin(a)) * radius);
            }
        }

        // An arc starts where the stretch before it ended, so adding blindly would repeat that point.
        static void Add(List<Vec2> points, Vec2 p)
        {
            if (points.Count > 0 && Vec2.Distance(points[points.Count - 1], p) < MinGap) return;
            points.Add(p);
        }
    }

    // The open arrowhead drawn over a line's tip: two arms from the tip back along the head direction, spread to each side.
    public static class Chevron
    {
        // Writes wing, tip, wing into points[0..2], so a stroke through them draws the chevron.
        public static void Build(Vec2 tip, Direction head, float length, float halfSpan, Vec2[] points)
        {
            if (points == null || points.Length < 3) throw new ArgumentException("points needs room for 3.");
            Vec2 dir = Vec2.Of(head);
            Vec2 side = new Vec2(-dir.Y, dir.X);
            Vec2 back = tip - dir * length;
            points[0] = back + side * halfSpan;
            points[1] = tip;
            points[2] = back - side * halfSpan;
        }

        // How far a body laid just against the arms reaches under them, in half widths: enough to hide a seam, too little to see.
        const float Tuck = 0.02f;

        // Where a body must end so it meets the inside of the arms instead of running under them, both measured back from the tip:
        // it keeps its full width up to shoulder, then narrows to nothing at point.
        public static void BodyEnd(float length, float halfSpan, float halfWidth, out float point, out float shoulder)
        {
            if (halfSpan <= 0f)
            {
                point = shoulder = 0f;
                return;
            }
            float arm = (float)Math.Sqrt(length * length + halfSpan * halfSpan);
            point = halfWidth * (arm / halfSpan - Tuck);
            shoulder = Math.Min(length, point + halfWidth * length / halfSpan);
            point = Math.Min(point, shoulder);
        }
    }

    // A line leaving the board: the body follows its own curve, then runs straight off past the edge.
    public sealed class SlideOut
    {
        readonly Polyline track;

        public float BodyLength { get; }
        // Distance travelled when the tail has cleared the board edge by the margin.
        public float Travel { get; }

        public SlideOut(Line line, int boardWidth, int boardHeight, int arcSegments, float margin, float headStraight = 0f)
        {
            Polyline body = LineShape.Build(line, arcSegments, headStraight);
            BodyLength = body.Length;
            Vec2 tip = body.Points[body.Points.Count - 1];
            Vec2 dir = Vec2.Of(line.HeadDirection);
            float toEdge = DistanceToEdge(tip, dir, boardWidth, boardHeight);
            Travel = toEdge + BodyLength + margin;

            var points = new List<Vec2>(body.Points);
            points.Add(tip + dir * (Travel + 0.001f));
            track = new Polyline(points);
        }

        // The visible centreline after travelling s along the track, tail first.
        public List<Vec2> Frame(float s)
        {
            s = Math.Max(0, Math.Min(s, Travel));
            return track.Slice(s, s + BodyLength);
        }

        // Largest point count Frame can return, so one buffer serves every frame.
        public int MaxFramePoints => track.Points.Count + 2;

        // Same points as Frame without allocating; returns the count and throws when the buffer is too small.
        public int Frame(float s, Vec2[] buffer)
        {
            s = Math.Max(0, Math.Min(s, Travel));
            return track.Slice(s, s + BodyLength, buffer);
        }

        static float DistanceToEdge(Vec2 p, Vec2 dir, int w, int h)
        {
            if (dir.X > 0) return w - p.X;
            if (dir.X < 0) return p.X;
            if (dir.Y > 0) return h - p.Y;
            return p.Y;
        }
    }

    public static class HitTest
    {
        const float Epsilon = 1e-4f;

        // The line under a touch: nearest cell within radius, ties broken by the closest centreline.
        // Board.Empty for a miss or a tie that cannot be broken, so an unclear tap never costs a life.
        public static int Pick(Board board, Vec2 touch, float radius, int arcSegments)
        {
            if (board == null) throw new ArgumentNullException(nameof(board));
            var nearest = new List<int>();
            float best = float.MaxValue;
            foreach (Line line in board.Lines)
            {
                float d = float.MaxValue;
                foreach (GridPos cell in line.Cells) d = Math.Min(d, CellDistance(touch, cell));
                if (d > radius) continue;
                // Inside a cell is exact: the epsilon must not let a neighbour within a hair of the border compete.
                if (d == 0 && best > 0)
                {
                    best = 0;
                    nearest.Clear();
                    nearest.Add(line.Id);
                }
                else if (best == 0)
                {
                    if (d == 0) nearest.Add(line.Id);
                }
                else if (d < best - Epsilon)
                {
                    best = d;
                    nearest.Clear();
                    nearest.Add(line.Id);
                }
                else if (d <= best + Epsilon)
                {
                    nearest.Add(line.Id);
                }
            }

            if (nearest.Count == 0) return Board.Empty;
            if (nearest.Count == 1) return nearest[0];

            int pick = Board.Empty;
            float closest = float.MaxValue;
            bool tied = false;
            foreach (int id in nearest)
            {
                float d = LineShape.Build(board.GetLine(id), arcSegments).DistanceTo(touch);
                if (d < closest - Epsilon)
                {
                    closest = d;
                    pick = id;
                    tied = false;
                }
                else if (d <= closest + Epsilon)
                {
                    tied = true;
                }
            }
            return tied ? Board.Empty : pick;
        }

        static float CellDistance(Vec2 p, GridPos cell)
        {
            float dx = Math.Max(Math.Max(cell.X - p.X, 0), p.X - (cell.X + 1));
            float dy = Math.Max(Math.Max(cell.Y - p.Y, 0), p.Y - (cell.Y + 1));
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }
    }
}
