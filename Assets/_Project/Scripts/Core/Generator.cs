using System;
using System.Collections.Generic;

namespace Curlaway.Core
{
    [Serializable]
    public sealed class GeneratorSettings
    {
        public int width;
        public int height;
        // Fraction of cells the level must cover, 0..1.
        public double targetDensity;
        public int minLength;
        public int maxLength;
        // Chance per step that the path turns, 0..1.
        public double turnChance;
        // Failed placements allowed before the attempt is given up.
        public int maxFailures;
        // Tile every cell with winding paths and peel them from the outside in (KnotGenerator); targetDensity is then always met.
        public bool knot;
    }

    public static class Generator
    {
        static readonly Direction[] AllDirections = { Direction.Up, Direction.Right, Direction.Down, Direction.Left };

        // Each new line's way out avoids every earlier line, so removing lines in reverse order always clears the board.
        // Returns null when the target density was not reached; try the next seed.
        public static LevelData Generate(GeneratorSettings s, ulong seed)
        {
            Validate(s);
            if (s.knot) return KnotGenerator.Generate(s, seed);
            var rng = new Rng(seed);
            int cellCount = s.width * s.height;
            int target = (int)Math.Ceiling(s.targetDensity * cellCount);
            var taken = new bool[cellCount];
            var lines = new List<LineData>();
            int covered = 0, failures = 0;

            while (covered < target && failures < s.maxFailures)
            {
                List<GridPos> path = Walk(s, rng, taken);
                LineData line = path == null ? null : Orient(s, rng, taken, path);
                if (line == null)
                {
                    failures++;
                    continue;
                }
                foreach (int index in line.path) taken[index] = true;
                covered += line.path.Length;
                lines.Add(line);
            }

            if (covered < target) covered += Fill(s, taken, lines, target - covered);
            if (covered < target) return null;
            return new LevelData { width = s.width, height = s.height, lines = lines.ToArray() };
        }

        // Grows tails into leftover holes. A cell may join line k only if no later line's way out crosses it,
        // which keeps the reverse-order solution valid.
        static int Fill(GeneratorSettings s, bool[] taken, List<LineData> lines, int needed)
        {
            var lastRay = new int[taken.Length];
            for (int i = 0; i < lastRay.Length; i++) lastRay[i] = -1;
            for (int k = 0; k < lines.Count; k++)
            {
                int headIndex = lines[k].path[lines[k].path.Length - 1];
                GridPos cell = new GridPos(headIndex % s.width, headIndex / s.width).Step(lines[k].head);
                while (Inside(s, cell))
                {
                    lastRay[Index(s, cell)] = k;
                    cell = cell.Step(lines[k].head);
                }
            }

            int added = 0;
            bool grew = true;
            while (grew && added < needed)
            {
                grew = false;
                for (int k = 0; k < lines.Count && added < needed; k++)
                {
                    LineData line = lines[k];
                    if (line.path.Length >= s.maxLength) continue;
                    int tail = line.path[0];
                    var tailPos = new GridPos(tail % s.width, tail / s.width);
                    foreach (Direction d in AllDirections)
                    {
                        GridPos next = tailPos.Step(d);
                        if (!Inside(s, next)) continue;
                        int index = Index(s, next);
                        if (taken[index] || lastRay[index] >= k) continue;
                        var path = new int[line.path.Length + 1];
                        path[0] = index;
                        Array.Copy(line.path, 0, path, 1, line.path.Length);
                        line.path = path;
                        taken[index] = true;
                        added++;
                        grew = true;
                        break;
                    }
                }
            }
            return added;
        }

        static void Validate(GeneratorSettings s)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            if (s.width <= 0 || s.height <= 0) throw new ArgumentException("Generator size must be positive.");
            if (s.minLength < 1 || s.maxLength < s.minLength) throw new ArgumentException("Line length range is empty.");
            if (s.targetDensity <= 0 || s.targetDensity > 1) throw new ArgumentException("targetDensity must be in (0, 1].");
            if (s.maxFailures < 1) throw new ArgumentException("maxFailures must be at least 1.");
        }

        static List<GridPos> Walk(GeneratorSettings s, Rng rng, bool[] taken)
        {
            var empty = new List<int>();
            for (int i = 0; i < taken.Length; i++) if (!taken[i]) empty.Add(i);
            if (empty.Count == 0) return null;

            int start = empty[rng.Next(empty.Count)];
            var path = new List<GridPos> { new GridPos(start % s.width, start / s.width) };
            var inPath = new HashSet<GridPos>(path);
            int length = rng.Range(s.minLength, s.maxLength);
            Direction heading = AllDirections[rng.Next(4)];

            while (path.Count < length)
            {
                var options = (Direction[])AllDirections.Clone();
                rng.Shuffle(options);
                bool turn = rng.NextDouble() < s.turnChance;
                // Keep straight unless turning; perpendicular choices come from the shuffle.
                if (!turn)
                {
                    int i = Array.IndexOf(options, heading);
                    options[i] = options[0];
                    options[0] = heading;
                }

                bool moved = false;
                foreach (Direction d in options)
                {
                    if (path.Count > 1 && d == heading.Opposite()) continue;
                    GridPos next = path[path.Count - 1].Step(d);
                    if (!Inside(s, next) || taken[Index(s, next)] || inPath.Contains(next)) continue;
                    path.Add(next);
                    inPath.Add(next);
                    heading = d;
                    moved = true;
                    break;
                }
                if (!moved) break;
            }

            return path.Count >= s.minLength ? path : null;
        }

        // Picks a head end and direction whose way out is clear of earlier lines and of the line itself.
        static LineData Orient(GeneratorSettings s, Rng rng, bool[] taken, List<GridPos> path)
        {
            bool reverseFirst = rng.Next(2) == 0;
            for (int pass = 0; pass < 2; pass++)
            {
                var ordered = new List<GridPos>(path);
                if ((pass == 0) == reverseFirst) ordered.Reverse();
                var own = new HashSet<GridPos>(ordered);
                GridPos head = ordered[ordered.Count - 1];

                var options = (Direction[])AllDirections.Clone();
                rng.Shuffle(options);
                foreach (Direction d in options)
                {
                    if (ordered.Count > 1 && head.Step(d) == ordered[ordered.Count - 2]) continue;
                    if (!RayClear(s, taken, own, head, d)) continue;
                    var indices = new int[ordered.Count];
                    for (int i = 0; i < indices.Length; i++) indices[i] = Index(s, ordered[i]);
                    return new LineData { path = indices, head = d };
                }
            }
            return null;
        }

        static bool RayClear(GeneratorSettings s, bool[] taken, HashSet<GridPos> own, GridPos head, Direction d)
        {
            GridPos cell = head.Step(d);
            while (Inside(s, cell))
            {
                if (taken[Index(s, cell)] || own.Contains(cell)) return false;
                cell = cell.Step(d);
            }
            return true;
        }

        static bool Inside(GeneratorSettings s, GridPos p)
        {
            return p.X >= 0 && p.X < s.width && p.Y >= 0 && p.Y < s.height;
        }

        static int Index(GeneratorSettings s, GridPos p)
        {
            return p.Y * s.width + p.X;
        }
    }
}
