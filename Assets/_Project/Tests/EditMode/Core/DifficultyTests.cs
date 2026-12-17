using System;
using Curlaway.Core;
using NUnit.Framework;
using static Curlaway.Tests.Core.TestBoards;

namespace Curlaway.Tests.Core
{
    public class DifficultyTests
    {
        static readonly DifficultyWeights Weights = new DifficultyWeights
        {
            scarcity = 1, lineCount = 1, length = 1, corners = 1, distance = 1,
        };

        [Test]
        public void ChainIsHarderThanIndependentLines()
        {
            Board chain = B(3, 1, L(0, Direction.Right, 0, 0), L(1, Direction.Right, 1, 0), L(2, Direction.Right, 2, 0));
            Board open = B(3, 1, L(0, Direction.Up, 0, 0), L(1, Direction.Up, 1, 0), L(2, Direction.Up, 2, 0));
            DifficultyMetrics hard = Difficulty.Measure(chain);
            DifficultyMetrics easy = Difficulty.Measure(open);
            Assert.AreEqual(1.0, hard.AverageFree, 1e-9);
            Assert.AreEqual(2.0, easy.AverageFree, 1e-9);
            Assert.Greater(Difficulty.Score(hard, Weights), Difficulty.Score(easy, Weights));
        }

        [Test]
        public void MetricsAverageOverLines()
        {
            Board board = B(3, 2, L(0, Direction.Right, 0, 0, 1, 0, 1, 1), L(1, Direction.Up, 2, 0));
            DifficultyMetrics m = Difficulty.Measure(board);
            Assert.AreEqual(2, m.LineCount);
            Assert.AreEqual(2.0, m.AverageLength, 1e-9);
            Assert.AreEqual(1.0, m.CornersPerLine, 1e-9);
        }

        [Test]
        public void MoreCornersScoreHigherWhenAllElseIsEqual()
        {
            var straight = new DifficultyMetrics(10, 2, 3, 0, 1);
            var bent = new DifficultyMetrics(10, 2, 3, 2, 1);
            Assert.Greater(Difficulty.Score(bent, Weights), Difficulty.Score(straight, Weights));
        }

        [Test]
        public void UnsolvableBoardCannotBeScored()
        {
            Board board = B(2, 1, L(0, Direction.Right, 0, 0), L(1, Direction.Left, 1, 0));
            Assert.Throws<ArgumentException>(() => Difficulty.Measure(board));
        }
    }
}
