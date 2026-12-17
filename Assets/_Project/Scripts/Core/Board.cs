using System;
using System.Collections.Generic;

namespace Curlaway.Core
{
    public sealed class Board
    {
        public const int Empty = -1;

        readonly int[] occupant;
        readonly SortedDictionary<int, Line> lines = new SortedDictionary<int, Line>();

        public int Width { get; }
        public int Height { get; }
        public int LineCount => lines.Count;
        public bool IsEmpty => lines.Count == 0;
        // Live view: copy it before removing lines while iterating.
        public IEnumerable<Line> Lines => lines.Values;

        public Board(int width, int height, IEnumerable<Line> startLines)
        {
            if (width <= 0 || height <= 0)
                throw new ArgumentException("Board size must be positive, got " + width + "x" + height + ".");
            if (startLines == null) throw new ArgumentNullException(nameof(startLines));

            Width = width;
            Height = height;
            occupant = new int[width * height];
            for (int i = 0; i < occupant.Length; i++) occupant[i] = Empty;

            foreach (Line line in startLines)
            {
                if (line == null) throw new ArgumentException("Line list contains null.");
                if (line.Id < 0) throw new ArgumentException("Line ids must be non-negative, got " + line.Id + ".");
                if (lines.ContainsKey(line.Id)) throw new ArgumentException("Duplicate line id " + line.Id + ".");
                foreach (GridPos cell in line.Cells)
                {
                    if (!Contains(cell)) throw new ArgumentException("Line " + line.Id + " leaves the board at " + cell + ".");
                    int index = IndexOf(cell);
                    if (occupant[index] != Empty)
                        throw new ArgumentException("Lines " + occupant[index] + " and " + line.Id + " overlap at " + cell + ".");
                    occupant[index] = line.Id;
                }
                lines.Add(line.Id, line);
            }
        }

        Board(Board source)
        {
            Width = source.Width;
            Height = source.Height;
            occupant = (int[])source.occupant.Clone();
            foreach (var pair in source.lines) lines.Add(pair.Key, pair.Value);
        }

        public Board Clone()
        {
            return new Board(this);
        }

        public bool Contains(GridPos cell)
        {
            return cell.X >= 0 && cell.X < Width && cell.Y >= 0 && cell.Y < Height;
        }

        public int LineAt(GridPos cell)
        {
            return Contains(cell) ? occupant[IndexOf(cell)] : Empty;
        }

        public bool HasLine(int id)
        {
            return lines.ContainsKey(id);
        }

        public Line GetLine(int id)
        {
            Line line;
            if (!lines.TryGetValue(id, out line)) throw new KeyNotFoundException("No line " + id + " on the board.");
            return line;
        }

        // First line in the head's path to the edge, Empty when the way out is clear. Its own body counts.
        public int FindBlocker(int id)
        {
            Line line = GetLine(id);
            GridPos cell = line.Head.Step(line.HeadDirection);
            while (Contains(cell))
            {
                int other = occupant[IndexOf(cell)];
                if (other != Empty) return other;
                cell = cell.Step(line.HeadDirection);
            }
            return Empty;
        }

        public bool IsFree(int id)
        {
            return FindBlocker(id) == Empty;
        }

        // Ascending by id, so callers that pick "the first" are deterministic.
        public List<int> FreeLines()
        {
            var free = new List<int>();
            foreach (int id in lines.Keys)
                if (FindBlocker(id) == Empty) free.Add(id);
            return free;
        }

        public void Remove(int id)
        {
            Line line = GetLine(id);
            foreach (GridPos cell in line.Cells) occupant[IndexOf(cell)] = Empty;
            lines.Remove(id);
        }

        int IndexOf(GridPos cell)
        {
            return cell.Y * Width + cell.X;
        }
    }
}
