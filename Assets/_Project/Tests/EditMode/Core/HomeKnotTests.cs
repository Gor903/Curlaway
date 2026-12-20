using System;
using Curlaway.Core;
using NUnit.Framework;

namespace Curlaway.Tests.Core
{
    public class HomeKnotTests
    {
        const float Step = 0.05f;

        static HomeDecorConfig Config()
        {
            return new HomeDecorConfig
            {
                knotWidth = 5, knotHeight = 4, knotDensity = 0.8,
                knotMinLength = 2, knotMaxLength = 5, knotTurnChance = 0.5,
                pauseSeconds = 1f, refillSeconds = 1f, fadeInSeconds = 0.5f,
                slideSpeed = 4f, fadeDistance = 1f,
                edgeStrength = 0.2f, driftCells = 0.1f, driftSeconds = 6f,
            };
        }

        static HomeKnot Knot(ulong seed = 1)
        {
            return new HomeKnot(Config(), seed, 8, 0.24f);
        }

        [Test]
        public void StartsWithAFullKnotAndNothingMoving()
        {
            HomeKnot knot = Knot();
            Assert.Greater(knot.Board.LineCount, 0);
            Assert.AreEqual(Board.Empty, knot.SlidingId);
            Assert.AreEqual(1, knot.Generation);
        }

        [Test]
        public void WaitsThePauseThenSlidesAFreeLine()
        {
            HomeKnot knot = Knot();
            knot.Advance(0.9f);
            Assert.AreEqual(Board.Empty, knot.SlidingId);
            knot.Advance(0.2f);
            Assert.AreNotEqual(Board.Empty, knot.SlidingId);
            Assert.IsTrue(knot.Board.IsFree(knot.SlidingId));
        }

        [Test]
        public void SlidingLineFadesOutThenLeavesTheBoard()
        {
            HomeKnot knot = Knot();
            int lines = knot.Board.LineCount;
            knot.Advance(1.1f);
            int id = knot.SlidingId;
            Assert.AreEqual(1f, knot.SlideAlpha);

            float last = 1f;
            int guard = 0;
            while (knot.SlidingId == id && guard++ < 1000)
            {
                Assert.LessOrEqual(knot.SlideAlpha, last);
                last = knot.SlideAlpha;
                knot.Advance(Step);
            }
            Assert.LessOrEqual(last, 0.2f + 1e-4f, "Last visible frame should be nearly transparent.");
            Assert.IsFalse(knot.Board.HasLine(id));
            Assert.AreEqual(lines - 1, knot.Board.LineCount);
        }

        [Test]
        public void EmptyKnotRefillsAndFadesIn()
        {
            HomeKnot knot = Knot();
            int guard = 0;
            while (knot.Generation == 1 && guard++ < 100000) knot.Advance(Step);
            Assert.AreEqual(2, knot.Generation);
            Assert.Greater(knot.Board.LineCount, 0);
            Assert.AreEqual(0f, knot.Appear);
            knot.Advance(0.25f);
            Assert.AreEqual(0.5f, knot.Appear, 1e-4f);
            knot.Advance(1f);
            Assert.AreEqual(1f, knot.Appear);
        }

        [Test]
        public void KeepsCyclingForAWhileWithoutGettingStuck()
        {
            HomeKnot knot = Knot(7);
            for (int i = 0; i < 20000; i++) knot.Advance(Step);
            Assert.Greater(knot.Generation, 3);
        }

        [Test]
        public void SameSeedPlaysTheSameWay()
        {
            HomeKnot a = Knot(42), b = Knot(42);
            for (int i = 0; i < 400; i++)
            {
                a.Advance(Step);
                b.Advance(Step);
                Assert.AreEqual(a.SlidingId, b.SlidingId);
                Assert.AreEqual(a.Board.LineCount, b.Board.LineCount);
            }
        }

        [Test]
        public void RejectsAStillOrInstantSlide()
        {
            HomeDecorConfig config = Config();
            config.slideSpeed = 0f;
            Assert.Throws<ArgumentException>(() => new HomeKnot(config, 1, 8, 0.24f));
        }
    }
}
