using System;
using System.Collections.Generic;

namespace Curlaway.Core
{
    public readonly struct SolveStep
    {
        public readonly int LineId;
        public readonly int FreeCount;
        // Manhattan distance from the previous removed head; 0 on the first step.
        public readonly int Distance;

        public SolveStep(int lineId, int freeCount, int distance)
        {
            LineId = lineId;
            FreeCount = freeCount;
            Distance = distance;
        }
    }

    public sealed class SolveResult
    {
        public bool Solvable { get; }
        public IReadOnlyList<SolveStep> Steps { get; }
        public IReadOnlyList<int> Stuck { get; }

        public SolveResult(bool solvable, IReadOnlyList<SolveStep> steps, IReadOnlyList<int> stuck)
        {
            Solvable = solvable;
            Steps = steps;
            Stuck = stuck;
        }
    }

    public static class Solver
    {
        // Removing a line only frees cells, so greedy removal decides solvability; the choice only shapes the trace.
        // The trace always takes the free head nearest the last one (lowest id on ties); stored difficulty scores depend on that.
        public static SolveResult Solve(Board start)
        {
            if (start == null) throw new ArgumentNullException(nameof(start));
            Board board = start.Clone();
            var steps = new List<SolveStep>(board.LineCount);
            GridPos? lastHead = null;

            while (!board.IsEmpty)
            {
                List<int> free = board.FreeLines();
                if (free.Count == 0) break;

                int chosen = free[0];
                int best = int.MaxValue;
                if (lastHead.HasValue)
                {
                    foreach (int id in free)
                    {
                        int d = board.GetLine(id).Head.ManhattanTo(lastHead.Value);
                        if (d < best)
                        {
                            best = d;
                            chosen = id;
                        }
                    }
                }

                GridPos head = board.GetLine(chosen).Head;
                steps.Add(new SolveStep(chosen, free.Count, lastHead.HasValue ? head.ManhattanTo(lastHead.Value) : 0));
                lastHead = head;
                board.Remove(chosen);
            }

            var stuck = new List<int>();
            foreach (Line line in board.Lines) stuck.Add(line.Id);
            return new SolveResult(board.IsEmpty, steps, stuck);
        }
    }
}
