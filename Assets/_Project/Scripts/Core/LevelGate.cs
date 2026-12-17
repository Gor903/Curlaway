using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Curlaway.Core
{
    [Serializable]
    public sealed class GateSettings
    {
        public double minDensity;
        public int minLineLength;
        // Largest board that still gives a 48 dp cell at maximum zoom on the smallest supported screen.
        public int maxWidth;
        public int maxHeight;
    }

    // The rules every shipped level must meet (PLAN.md §4.2). An empty problem list means the level passes.
    public static class LevelGate
    {
        public static List<string> Check(LevelData level, GateSettings settings)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            var problems = new List<string>();
            if (level == null)
            {
                problems.Add("level is null");
                return problems;
            }

            Board board;
            try
            {
                board = level.ToBoard();
            }
            catch (ArgumentException e)
            {
                problems.Add("malformed: " + e.Message);
                return problems;
            }

            if (board.IsEmpty) problems.Add("no lines");
            if (!Solver.Solve(board).Solvable) problems.Add("unsolvable");

            int covered = 0;
            foreach (Line line in board.Lines)
            {
                covered += line.Length;
                if (line.Length < settings.minLineLength)
                    problems.Add("line " + line.Id + " is " + line.Length + " cells, minimum " + settings.minLineLength);
            }
            double density = (double)covered / (board.Width * board.Height);
            if (density + 1e-9 < settings.minDensity)
                problems.Add("density " + density.ToString("0.000", CultureInfo.InvariantCulture) + " below " + settings.minDensity.ToString("0.000", CultureInfo.InvariantCulture));

            if (board.Width > settings.maxWidth || board.Height > settings.maxHeight)
                problems.Add("board " + board.Width + "x" + board.Height + " exceeds " + settings.maxWidth + "x" + settings.maxHeight);

            return problems;
        }

        // Same key for a board and any rotation or mirror of it.
        public static string CanonicalKey(LevelData level)
        {
            Board board = level.ToBoard();
            string best = null;
            for (int mirror = 0; mirror < 2; mirror++)
            {
                for (int turns = 0; turns < 4; turns++)
                {
                    string key = Encode(board, turns, mirror == 1);
                    if (best == null || string.CompareOrdinal(key, best) < 0) best = key;
                }
            }
            return best;
        }

        // Pairs of indices whose boards are the same up to rotation and mirroring.
        public static List<KeyValuePair<int, int>> FindDuplicates(IList<LevelData> levels)
        {
            var seen = new Dictionary<string, int>();
            var duplicates = new List<KeyValuePair<int, int>>();
            for (int i = 0; i < levels.Count; i++)
            {
                string key = CanonicalKey(levels[i]);
                int first;
                if (seen.TryGetValue(key, out first)) duplicates.Add(new KeyValuePair<int, int>(first, i));
                else seen.Add(key, i);
            }
            return duplicates;
        }

        static string Encode(Board board, int turns, bool mirror)
        {
            int w = board.Width, h = board.Height;
            int outW = turns % 2 == 0 ? w : h;
            var lineKeys = new List<string>();
            foreach (Line line in board.Lines)
            {
                var sb = new StringBuilder();
                foreach (GridPos cell in line.Cells)
                {
                    GridPos t = TransformCell(cell, w, h, turns, mirror);
                    sb.Append(t.Y * outW + t.X).Append(',');
                }
                sb.Append((int)TransformDirection(line.HeadDirection, turns, mirror));
                lineKeys.Add(sb.ToString());
            }
            lineKeys.Sort(string.CompareOrdinal);
            return outW + "x" + (turns % 2 == 0 ? h : w) + "|" + string.Join(";", lineKeys.ToArray());
        }

        // Mirror across the vertical axis first, then rotate clockwise a quarter turn at a time.
        static GridPos TransformCell(GridPos p, int w, int h, int turns, bool mirror)
        {
            int x = mirror ? w - 1 - p.X : p.X, y = p.Y;
            for (int i = 0; i < turns; i++)
            {
                int nx = y, ny = w - 1 - x;
                x = nx;
                y = ny;
                int t = w;
                w = h;
                h = t;
            }
            return new GridPos(x, y);
        }

        static Direction TransformDirection(Direction d, int turns, bool mirror)
        {
            int dx = d.Dx(), dy = d.Dy();
            if (mirror) dx = -dx;
            for (int i = 0; i < turns; i++)
            {
                int nx = dy, ny = -dx;
                dx = nx;
                dy = ny;
            }
            if (dx == 1) return Direction.Right;
            if (dx == -1) return Direction.Left;
            return dy == 1 ? Direction.Up : Direction.Down;
        }
    }
}
