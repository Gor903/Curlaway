using System.Collections.Generic;
using Curlaway.Core;
using NUnit.Framework;
using static Curlaway.Tests.Core.TestBoards;

namespace Curlaway.Tests.Core
{
    public class LevelGateTests
    {
        static readonly GateSettings Gate = new GateSettings { minDensity = 1.0, minLineLength = 2, maxWidth = 12, maxHeight = 18 };

        // 2x2, fully covered, two vertical lines that are both free.
        static LevelData Good()
        {
            return LevelData.FromBoard(B(2, 2, L(0, Direction.Up, 0, 0, 0, 1), L(1, Direction.Up, 1, 0, 1, 1)));
        }

        [Test]
        public void GoodLevelPasses()
        {
            CollectionAssert.IsEmpty(LevelGate.Check(Good(), Gate));
        }

        [Test]
        public void FlagsUnsolvable()
        {
            var level = LevelData.FromBoard(B(2, 1, L(0, Direction.Right, 0, 0), L(1, Direction.Left, 1, 0)));
            StringAssert.Contains("unsolvable", string.Join("|", LevelGate.Check(level, new GateSettings { maxWidth = 9, maxHeight = 9 })));
        }

        [Test]
        public void FlagsShortLinesLowDensityAndOversize()
        {
            var level = LevelData.FromBoard(B(13, 2, L(0, Direction.Up, 0, 0)));
            string problems = string.Join("|", LevelGate.Check(level, Gate));
            StringAssert.Contains("minimum 2", problems);
            StringAssert.Contains("density", problems);
            StringAssert.Contains("exceeds", problems);
        }

        [Test]
        public void FlagsMalformedLevels()
        {
            var level = new LevelData { width = 2, height = 2, lines = new[] { new LineData { path = new[] { 0, 3 } } } };
            StringAssert.StartsWith("malformed", LevelGate.Check(level, Gate)[0]);
        }

        [Test]
        public void RotationsAndMirrorsShareAKey()
        {
            // an asymmetric 3x2 board
            Board board = B(3, 2, L(0, Direction.Right, 0, 0, 1, 0, 1, 1), L(1, Direction.Down, 2, 1, 2, 0));
            Board turned = B(2, 3, L(0, Direction.Down, 0, 2, 0, 1, 1, 1), L(1, Direction.Left, 1, 0, 0, 0));
            Board mirrored = B(3, 2, L(0, Direction.Left, 2, 0, 1, 0, 1, 1), L(1, Direction.Down, 0, 1, 0, 0));
            string key = LevelGate.CanonicalKey(LevelData.FromBoard(board));
            Assert.AreEqual(key, LevelGate.CanonicalKey(LevelData.FromBoard(turned)));
            Assert.AreEqual(key, LevelGate.CanonicalKey(LevelData.FromBoard(mirrored)));
        }

        [Test]
        public void DifferentBoardsHaveDifferentKeys()
        {
            var a = LevelData.FromBoard(B(3, 1, L(0, Direction.Up, 0, 0, 1, 0)));
            var b = LevelData.FromBoard(B(3, 1, L(0, Direction.Down, 0, 0, 1, 0)));
            var c = LevelData.FromBoard(B(3, 1, L(0, Direction.Right, 0, 0, 1, 0)));
            Assert.AreNotEqual(LevelGate.CanonicalKey(a), LevelGate.CanonicalKey(c));
            // up and down are mirror images of each other on a 1-row board
            Assert.AreEqual(LevelGate.CanonicalKey(a), LevelGate.CanonicalKey(b));
        }

        [Test]
        public void FindsDuplicatePairs()
        {
            var levels = new List<LevelData> { Good(), LevelData.FromBoard(B(2, 1, L(0, Direction.Up, 0, 0))), Good() };
            var dups = LevelGate.FindDuplicates(levels);
            Assert.AreEqual(1, dups.Count);
            Assert.AreEqual(0, dups[0].Key);
            Assert.AreEqual(2, dups[0].Value);
        }
    }
}
