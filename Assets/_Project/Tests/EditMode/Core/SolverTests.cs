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
    }
}
