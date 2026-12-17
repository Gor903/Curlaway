using System;
using Curlaway.Core;
using NUnit.Framework;
using static Curlaway.Tests.Core.TestBoards;

namespace Curlaway.Tests.Core
{
    public class BoardTests
    {
        [Test]
        public void LineWithClearPathToEdgeIsFree()
        {
            Board board = B(3, 3, L(0, Direction.Right, 0, 1, 1, 1));
            Assert.IsTrue(board.IsFree(0));
        }

        [Test]
        public void LineAtEdgePointingOutIsFree()
        {
            Board board = B(3, 3, L(0, Direction.Right, 2, 0));
            Assert.IsTrue(board.IsFree(0));
        }

        [Test]
        public void FarBlockerStillBlocks()
        {
            Board board = B(5, 1, L(0, Direction.Right, 0, 0), L(1, Direction.Up, 4, 0));
            Assert.AreEqual(1, board.FindBlocker(0));
        }

        [Test]
        public void BlockerBehindTheTailDoesNotBlock()
        {
            Board board = B(3, 1, L(0, Direction.Right, 0, 0), L(1, Direction.Right, 1, 0, 2, 0));
            Assert.IsTrue(board.IsFree(1));
        }

        [Test]
        public void OwnBodyInTheWayBlocks()
        {
            // a hook whose arrow points back across its own first cell
            Board board = B(3, 2, L(0, Direction.Down, 1, 0, 2, 0, 2, 1, 1, 1));
            Assert.AreEqual(0, board.FindBlocker(0));
        }

        [Test]
        public void RemovingALineFreesItsCells()
        {
            Board board = B(3, 1, L(0, Direction.Right, 0, 0), L(1, Direction.Up, 1, 0, 2, 0));
            Assert.AreEqual(1, board.FindBlocker(0));
            board.Remove(1);
            Assert.IsTrue(board.IsFree(0));
            Assert.AreEqual(Board.Empty, board.LineAt(new GridPos(2, 0)));
            Assert.IsFalse(board.HasLine(1));
        }

        [Test]
        public void FreeLinesAreSortedById()
        {
            Board board = B(3, 3, L(5, Direction.Up, 0, 2), L(2, Direction.Up, 2, 2), L(7, Direction.Up, 0, 0));
            CollectionAssert.AreEqual(new[] { 2, 5 }, board.FreeLines());
        }

        [Test]
        public void RejectsOverlap()
        {
            Assert.Throws<ArgumentException>(() => B(2, 2, L(0, Direction.Up, 0, 0), L(1, Direction.Up, 0, 0)));
        }

        [Test]
        public void RejectsLineOffTheBoard()
        {
            Assert.Throws<ArgumentException>(() => B(2, 2, L(0, Direction.Up, 1, 1, 2, 1)));
        }

        [Test]
        public void RejectsDuplicateIds()
        {
            Assert.Throws<ArgumentException>(() => B(2, 2, L(0, Direction.Up, 0, 0), L(0, Direction.Up, 1, 1)));
        }

        [Test]
        public void CloneIsIndependent()
        {
            Board board = B(2, 1, L(0, Direction.Right, 1, 0));
            Board copy = board.Clone();
            copy.Remove(0);
            Assert.IsTrue(board.HasLine(0));
            Assert.AreEqual(0, board.LineAt(new GridPos(1, 0)));
        }
    
        [Test]
        public void PerpendicularLineCrossingTheRayBlocks()
        {
            Board board = B(3, 3, L(0, Direction.Right, 0, 1), L(1, Direction.Up, 2, 0, 2, 1, 2, 2));
            Assert.AreEqual(1, board.FindBlocker(0));
        }

        [Test]
        public void UnknownIdsThrow()
        {
            Board board = B(2, 2);
            Assert.Throws<System.Collections.Generic.KeyNotFoundException>(() => board.Remove(3));
            Assert.Throws<System.Collections.Generic.KeyNotFoundException>(() => board.GetLine(3));
        }

        [Test]
        public void OutsideCellsAreEmpty()
        {
            Board board = B(2, 3);
            Assert.IsFalse(board.Contains(new GridPos(-1, 0)));
            Assert.IsFalse(board.Contains(new GridPos(2, 0)));
            Assert.IsFalse(board.Contains(new GridPos(0, 3)));
            Assert.AreEqual(Board.Empty, board.LineAt(new GridPos(0, 3)));
        }

        [Test]
        public void RejectsNonPositiveSize()
        {
            Assert.Throws<ArgumentException>(() => B(0, 2));
        }
    }
}
