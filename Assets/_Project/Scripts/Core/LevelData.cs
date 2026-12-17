using System;
using System.Collections.Generic;

namespace Curlaway.Core
{
    // Shipped level format; public fields so Unity's serializer can read it without an adapter.
    [Serializable]
    public sealed class LevelData
    {
        public int width;
        public int height;
        public LineData[] lines = new LineData[0];

        // Line ids are array positions; a level stores no ids of its own.
        public Board ToBoard()
        {
            if (width <= 0 || height <= 0)
                throw new ArgumentException("Level size must be positive, got " + width + "x" + height + ".");
            if (lines == null) throw new ArgumentException("Level has no line array.");
            long cellCount = (long)width * height;
            var built = new List<Line>(lines.Length);
            for (int i = 0; i < lines.Length; i++)
            {
                LineData data = lines[i];
                if (data == null || data.path == null) throw new ArgumentException("Line " + i + " has no path.");
                var cells = new GridPos[data.path.Length];
                for (int c = 0; c < cells.Length; c++)
                {
                    int index = data.path[c];
                    if (index < 0 || index >= cellCount)
                        throw new ArgumentException("Line " + i + " cell index " + index + " is off the board.");
                    cells[c] = new GridPos(index % width, index / width);
                }
                built.Add(new Line(i, cells, data.head));
            }
            return new Board(width, height, built);
        }

        // Ids are compacted to positions in ascending id order, which is how ToBoard numbers them back.
        public static LevelData FromBoard(Board board)
        {
            if (board == null) throw new ArgumentNullException(nameof(board));
            var data = new LevelData { width = board.Width, height = board.Height };
            var list = new List<LineData>();
            foreach (Line line in board.Lines)
            {
                var path = new int[line.Length];
                for (int c = 0; c < path.Length; c++) path[c] = line.Cells[c].Y * board.Width + line.Cells[c].X;
                list.Add(new LineData { path = path, head = line.HeadDirection });
            }
            data.lines = list.ToArray();
            return data;
        }
    }

    [Serializable]
    public sealed class LineData
    {
        // Cell indices (y * width + x), tail first, head last.
        public int[] path = new int[0];
        public Direction head;
    }
}
