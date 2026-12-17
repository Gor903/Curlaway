using System;

namespace Curlaway.Core
{
    // Board space: one unit per cell, origin at the bottom-left corner of cell (0,0).
    public readonly struct Vec2
    {
        public readonly float X;
        public readonly float Y;

        public Vec2(float x, float y)
        {
            X = x;
            Y = y;
        }

        public static Vec2 operator +(Vec2 a, Vec2 b) => new Vec2(a.X + b.X, a.Y + b.Y);
        public static Vec2 operator -(Vec2 a, Vec2 b) => new Vec2(a.X - b.X, a.Y - b.Y);
        public static Vec2 operator *(Vec2 a, float k) => new Vec2(a.X * k, a.Y * k);

        public float Length => (float)Math.Sqrt(X * X + Y * Y);

        public static float Distance(Vec2 a, Vec2 b) => (a - b).Length;

        public static Vec2 Lerp(Vec2 a, Vec2 b, float t) => new Vec2(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);

        public static Vec2 Of(Direction d) => new Vec2(d.Dx(), d.Dy());

        public static Vec2 CenterOf(GridPos cell) => new Vec2(cell.X + 0.5f, cell.Y + 0.5f);

        public override string ToString() => "(" + X + ", " + Y + ")";
    }
}
