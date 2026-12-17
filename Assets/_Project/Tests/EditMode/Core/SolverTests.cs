using System;
using Curlaway.Core;
using NUnit.Framework;
using static Curlaway.Tests.Core.TestBoards;

namespace Curlaway.Tests.Core
{
    public class SolverTests
    {
        [Test]
        public void ChainIsSolvedInOrder()
        {
            // 0 waits for 1, which waits for 2
            Board board = B(3, 1, L(0, Direction.Right, 0, 0), L(1, Direction.Right, 1, 0), L(2, Direction.Right, 2, 0));
            SolveResult result = Solver.Solve(board);
            Assert.IsTrue(result.Solvable);
            CollectionAssert.AreEqual(new[] { 2, 1, 0 }, new[] { result.Steps[0].LineId, result.Steps[1].LineId, result.Steps[2].LineId });
            Assert.AreEqual(1, result.Steps[0].FreeCount);
        }

        [Test]
        public void FacingPairIsUnsolvable()
        {
            Board board = B(2, 1, L(0, Direction.Right, 0, 0), L(1, Direction.Left, 1, 0));
            SolveResult result = Solver.Solve(board);
            Assert.IsFalse(result.Solvable);
            CollectionAssert.AreEquivalent(new[] { 0, 1 }, result.Stuck);
        }

        [Test]
        public void SolverDoesNotTouchTheInputBoard()
        {
            Board board = B(2, 1, L(0, Direction.Right, 1, 0));
            Solver.Solve(board);
            Assert.IsTrue(board.HasLine(0));
        }

        [Test]
        public void NextStepPrefersTheNearestFreeHead()
        {
            Board board = B(5, 1, L(0, Direction.Up, 0, 0), L(1, Direction.Up, 4, 0), L(2, Direction.Up, 1, 0));
            SolveResult result = Solver.Solve(board);
            Assert.AreEqual(0, result.Steps[0].LineId);
            Assert.AreEqual(2, result.Steps[1].LineId);
            Assert.AreEqual(1, result.Steps[1].Distance);
        }

        [Test]
        public void EmptyBoardIsSolved()
        {
            Assert.IsTrue(Solver.Solve(B(2, 2)).Solvable);
        }
    
        [Test]
        public void SelfBlockedLineIsStuck()
        {
            Board board = B(3, 2, L(0, Direction.Down, 1, 0, 2, 0, 2, 1, 1, 1));
            SolveResult result = Solver.Solve(board);
            Assert.IsFalse(result.Solvable);
            CollectionAssert.AreEqual(new[] { 0 }, result.Stuck);
        }

        [Test]
        public void TiesGoToTheLowestId()
        {
            Board board = B(3, 1, L(4, Direction.Up, 0, 0), L(1, Direction.Up, 2, 0), L(3, Direction.Up, 1, 0));
            SolveResult result = Solver.Solve(board);
            Assert.AreEqual(1, result.Steps[0].LineId);
        }

        // Removal only frees cells, so every order must end in the same stuck set; checked by brute force on small random boards.
        [Test]
        public void OutcomeDoesNotDependOnOrder()
        {
            var random = new Random(1234);
            for (int round = 0; round < 200; round++)
            {
                Board board = RandomBoard(random, 4, 4);
                SolveResult greedy = Solver.Solve(board);
                Board other = board.Clone();
                while (true)
                {
                    var free = other.FreeLines();
                    if (free.Count == 0) break;
                    other.Remove(free[random.Next(free.Count)]);
                }
                var stuck = new System.Collections.Generic.List<int>();
                foreach (Line line in other.Lines) stuck.Add(line.Id);
                CollectionAssert.AreEquivalent(greedy.Stuck, stuck);
            }
        }

        static Board RandomBoard(Random random, int width, int height)
        {
            var taken = new bool[width, height];
            var lines = new System.Collections.Generic.List<Line>();
            for (int attempt = 0; attempt < 12; attempt++)
            {
                int x = random.Next(width), y = random.Next(height);
                if (taken[x, y]) continue;
                var path = new System.Collections.Generic.List<GridPos> { new GridPos(x, y) };
                taken[x, y] = true;
                int length = 1 + random.Next(3);
                while (path.Count < length)
                {
                    GridPos next = path[path.Count - 1].Step((Direction)random.Next(4));
                    if (next.X < 0 || next.Y < 0 || next.X >= width || next.Y >= height || taken[next.X, next.Y]) break;
                    taken[next.X, next.Y] = true;
                    path.Add(next);
                }
                Direction head;
                do head = (Direction)random.Next(4);
                while (path.Count > 1 && path[path.Count - 1].Step(head) == path[path.Count - 2]);
                lines.Add(new Line(lines.Count, path, head));
            }
            return new Board(width, height, lines);
        }
    }
}
