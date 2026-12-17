using Curlaway.Core;

namespace Curlaway.Tests.Core
{
    static class TestBoards
    {
        // Pairs of coordinates, tail first: L(0, Direction.Up, 1,0, 1,1) is a vertical two-cell line at x=1.
        public static Line L(int id, Direction head, params int[] xy)
        {
            var cells = new GridPos[xy.Length / 2];
            for (int i = 0; i < cells.Length; i++) cells[i] = new GridPos(xy[2 * i], xy[2 * i + 1]);
            return new Line(id, cells, head);
        }

        public static Board B(int width, int height, params Line[] lines)
        {
            return new Board(width, height, lines);
        }
    }
}
