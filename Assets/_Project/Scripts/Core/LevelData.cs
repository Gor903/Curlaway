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

        public Board ToBoard()
        {
            if (lines == null) throw new ArgumentException("Level has no line array.");
            var built = new List<Line>(lines.Length);
            for (int i = 0; i < lines.Length; i++)
            {
                LineData data = lines[i];
                if (data == null || data.path == null) throw new ArgumentException("Line " + i + " has no path.");
                var cells = new GridPos[data.path.Length];
                for (int c = 0; c < cells.Length; c++)
                {
                    int index = data.path[c];
                    if (index < 0 || index >= width * height)
                        throw new ArgumentException("Line " + i + " cell index " + index + " is off the board.");
                    cells[c] = new GridPos(index % width, index / width);
                }
                built.Add(new Line(i, cells, data.head));
            }
            return new Board(width, height, built);
        }

        public static LevelData FromBoard(Board board)
        {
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
