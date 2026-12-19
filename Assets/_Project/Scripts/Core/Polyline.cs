using System;
using System.Collections.Generic;

namespace Curlaway.Core
{
    // An open path with arc-length lookup, for drawing and animating lines.
    public sealed class Polyline
    {
        readonly Vec2[] points;
        readonly float[] distance;

        public IReadOnlyList<Vec2> Points => points;
        public float Length => distance[distance.Length - 1];

        public Polyline(IReadOnlyList<Vec2> source)
        {
            if (source == null || source.Count < 2) throw new ArgumentException("A polyline needs at least two points.");
            points = new Vec2[source.Count];
            distance = new float[source.Count];
            for (int i = 0; i < source.Count; i++)
            {
                points[i] = source[i];
                distance[i] = i == 0 ? 0 : distance[i - 1] + Vec2.Distance(source[i - 1], source[i]);
            }
        }

        public Vec2 PointAt(float s)
        {
            if (s <= 0) return points[0];
            if (s >= Length) return points[points.Length - 1];
            int i = Segment(s);
            float span = distance[i + 1] - distance[i];
            return span <= 0 ? points[i] : Vec2.Lerp(points[i], points[i + 1], (s - distance[i]) / span);
        }

        // A slice end this close to a corner would leave a sliver segment whose direction is noise; the end replaces that corner.
        public const float MinGap = 1e-3f;

        // The part between two distances along the path, clamped to the path, endpoints included.
        public List<Vec2> Slice(float from, float to)
        {
            var buffer = new Vec2[points.Length + 2];
            int count = Slice(from, to, buffer);
            var result = new List<Vec2>(count);
            for (int i = 0; i < count; i++) result.Add(buffer[i]);
            return result;
        }

        // Same points as Slice without allocating; returns the count and throws when the buffer is too small.
        // No two neighbours are closer than MinGap, unless the slice itself is that short.
        public int Slice(float from, float to, Vec2[] buffer)
        {
            if (buffer == null) throw new ArgumentNullException(nameof(buffer));
            from = Math.Max(0, Math.Min(from, Length));
            to = Math.Max(from, Math.Min(to, Length));
            int count = 0;
            Put(buffer, ref count, PointAt(from));
            for (int i = 0; i < points.Length; i++)
                if (distance[i] > from && distance[i] < to && Vec2.Distance(buffer[count - 1], points[i]) >= MinGap)
                    Put(buffer, ref count, points[i]);
            Vec2 end = PointAt(to);
            if (count > 1 && Vec2.Distance(buffer[count - 1], end) < MinGap) buffer[count - 1] = end;
            else Put(buffer, ref count, end);
            return count;
        }

        static void Put(Vec2[] buffer, ref int count, Vec2 p)
        {
            if (count >= buffer.Length) throw new ArgumentException("Buffer is too small for the slice.");
            buffer[count++] = p;
        }

        public float DistanceTo(Vec2 p)
        {
            float best = float.MaxValue;
            for (int i = 0; i + 1 < points.Length; i++) best = Math.Min(best, SegmentDistance(p, points[i], points[i + 1]));
            return best;
        }

        int Segment(float s)
        {
            int lo = 0, hi = distance.Length - 2;
            while (lo < hi)
            {
                int mid = (lo + hi + 1) / 2;
                if (distance[mid] <= s) lo = mid;
                else hi = mid - 1;
            }
            return lo;
        }

        static float SegmentDistance(Vec2 p, Vec2 a, Vec2 b)
        {
            Vec2 ab = b - a;
            float len2 = ab.X * ab.X + ab.Y * ab.Y;
            float t = len2 <= 0 ? 0 : ((p.X - a.X) * ab.X + (p.Y - a.Y) * ab.Y) / len2;
            t = Math.Max(0, Math.Min(1, t));
            return Vec2.Distance(p, a + ab * t);
        }
    }
}
