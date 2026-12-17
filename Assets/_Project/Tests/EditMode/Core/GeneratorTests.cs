using System;
using Curlaway.Core;
using NUnit.Framework;

namespace Curlaway.Tests.Core
{
    public class GeneratorTests
    {
        static GeneratorSettings Settings(int w, int h, double density)
        {
            return new GeneratorSettings
            {
                width = w, height = h, targetDensity = density,
                minLength = 2, maxLength = 6, turnChance = 0.35, maxFailures = 400,
            };
        }

        [Test]
        public void RngIsDeterministic()
        {
            var a = new Rng(42);
            var b = new Rng(42);
            for (int i = 0; i < 100; i++) Assert.AreEqual(a.NextULong(), b.NextULong());
        }

        [Test]
        public void RngStaysInRange()
        {
            var rng = new Rng(7);
            for (int i = 0; i < 1000; i++)
            {
                int v = rng.Range(2, 5);
                Assert.That(v, Is.InRange(2, 5));
                Assert.That(rng.NextDouble(), Is.GreaterThanOrEqualTo(0.0).And.LessThan(1.0));
            }
        }

        [Test]
        public void SameSeedGivesSameLevel()
        {
            LevelData a = Generator.Generate(Settings(7, 9, 0.85), 3);
            LevelData b = Generator.Generate(Settings(7, 9, 0.85), 3);
            Assert.IsNotNull(a);
            Assert.AreEqual(LevelGate.CanonicalKey(a), LevelGate.CanonicalKey(b));
        }

        // The core promise of the generator: whatever the seed, the level can be cleared.
        [Test]
        public void EveryGeneratedLevelIsSolvableAndMeetsItsSettings()
        {
            int produced = 0;
            foreach (var size in new[] { new[] { 5, 5 }, new[] { 8, 11 }, new[] { 12, 18 } })
            {
                GeneratorSettings s = Settings(size[0], size[1], 0.85);
                for (ulong seed = 1; seed <= 60; seed++)
                {
                    LevelData level = Generator.Generate(s, seed);
                    if (level == null) continue;
                    produced++;
                    Board board = level.ToBoard();
                    Assert.IsTrue(Solver.Solve(board).Solvable, size[0] + "x" + size[1] + " seed " + seed);
                    int covered = 0;
                    foreach (Line line in board.Lines)
                    {
                        covered += line.Length;
                        Assert.That(line.Length, Is.InRange(s.minLength, s.maxLength));
                    }
                    Assert.GreaterOrEqual(covered, (int)Math.Ceiling(s.targetDensity * size[0] * size[1]));
                }
            }
            Assert.Greater(produced, 100, "generator should usually succeed at density 0.85");
        }

        [Test]
        public void ImpossibleTargetGivesNull()
        {
            // a 1x1 board cannot hold a line of length 2
            Assert.IsNull(Generator.Generate(Settings(1, 1, 1.0), 1));
        }

        [Test]
        public void RejectsBadSettings()
        {
            Assert.Throws<ArgumentException>(() => Generator.Generate(Settings(5, 5, 0), 1));
            GeneratorSettings s = Settings(5, 5, 0.8);
            s.maxLength = 1;
            Assert.Throws<ArgumentException>(() => Generator.Generate(s, 1));
        }
    }
}
