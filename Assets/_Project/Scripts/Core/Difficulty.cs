using System;

namespace Curlaway.Core
{
    public readonly struct DifficultyMetrics
    {
        public readonly int LineCount;
        public readonly double AverageFree;
        public readonly double AverageLength;
        public readonly double CornersPerLine;
        public readonly double AverageDistance;

        public DifficultyMetrics(int lineCount, double averageFree, double averageLength, double cornersPerLine, double averageDistance)
        {
            LineCount = lineCount;
            AverageFree = averageFree;
            AverageLength = averageLength;
            CornersPerLine = cornersPerLine;
            AverageDistance = averageDistance;
        }
    }

    // Values come from a config asset in the game; Core only defines their meaning.
    [Serializable]
    public sealed class DifficultyWeights
    {
        public double scarcity;
        public double lineCount;
        public double length;
        public double corners;
        public double distance;
    }

    public static class Difficulty
    {
        public static DifficultyMetrics Measure(Board board)
        {
            if (board == null) throw new ArgumentNullException(nameof(board));
            if (board.IsEmpty) throw new ArgumentException("An empty board has no difficulty.");
            SolveResult result = Solver.Solve(board);
            if (!result.Solvable) throw new ArgumentException("Cannot score an unsolvable board.");

            int cells = 0, corners = 0;
            foreach (Line line in board.Lines)
            {
                cells += line.Length;
                corners += line.Corners;
            }

            double free = 0, distance = 0;
            foreach (SolveStep step in result.Steps)
            {
                free += step.FreeCount;
                distance += step.Distance;
            }

            int n = board.LineCount;
            double moves = n > 1 ? n - 1 : 1;
            return new DifficultyMetrics(n, free / n, (double)cells / n, (double)corners / n, distance / moves);
        }

        // Higher is harder. Fewer free lines per step means harder, so it enters as a reciprocal.
        public static double Score(DifficultyMetrics m, DifficultyWeights w)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (m.AverageFree <= 0) throw new ArgumentException("Metrics have no free lines; they did not come from Measure.");
            return w.scarcity / m.AverageFree
                 + w.lineCount * m.LineCount
                 + w.length * m.AverageLength
                 + w.corners * m.CornersPerLine
                 + w.distance * m.AverageDistance;
        }
    }
}
