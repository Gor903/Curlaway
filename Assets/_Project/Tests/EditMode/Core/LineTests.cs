using System;
using Curlaway.Core;
using NUnit.Framework;
using static Curlaway.Tests.Core.TestBoards;

namespace Curlaway.Tests.Core
{
    public class LineTests
    {
        [Test]
        public void HeadIsLastCell()
        {
            Line line = L(0, Direction.Up, 0, 0, 1, 0, 1, 1);
            Assert.AreEqual(new GridPos(1, 1), line.Head);
            Assert.AreEqual(3, line.Length);
        }

        [Test]
        public void RejectsEmptyPath()
        {
            Assert.Throws<ArgumentException>(() => new Line(0, new GridPos[0], Direction.Up));
        }

        [Test]
        public void RejectsDiagonalStep()
        {
            Assert.Throws<ArgumentException>(() => L(0, Direction.Up, 0, 0, 1, 1));
        }

        [Test]
        public void RejectsRevisitedCell()
        {
            Assert.Throws<ArgumentException>(() => L(0, Direction.Up, 0, 0, 1, 0, 0, 0));
        }

        [Test]
        public void RejectsHeadPointingIntoNeck()
        {
            Assert.Throws<ArgumentException>(() => L(0, Direction.Left, 0, 0, 1, 0));
        }

        [Test]
        public void StraightLineHasNoCorners()
        {
            Assert.AreEqual(0, L(0, Direction.Right, 0, 0, 1, 0, 2, 0).Corners);
            Assert.AreEqual(0, L(0, Direction.Up, 3, 3).Corners);
        }

        [Test]
        public void CountsBendsAndTheTurnIntoTheArrow()
        {
            // right, then up, then the arrow turns right again
            Assert.AreEqual(2, L(0, Direction.Right, 0, 0, 1, 0, 1, 1).Corners);
        }
    
        [Test]
        public void RejectsUndefinedDirection()
        {
            Assert.Throws<ArgumentException>(() => L(0, (Direction)7, 0, 0));
        }

        [Test]
        public void CellsCannotBeMutatedThroughTheList()
        {
            Line line = L(0, Direction.Up, 0, 0);
            Assert.IsFalse(line.Cells is GridPos[]);
        }

        [Test]
        public void DirectionHelpers()
        {
            Assert.AreEqual(1, Direction.Up.Dy());
            Assert.AreEqual(-1, Direction.Left.Dx());
            Assert.AreEqual(Direction.Down, Direction.Up.Opposite());
            Assert.AreEqual(Direction.Right, Direction.Left.Opposite());
        }
    }
}
