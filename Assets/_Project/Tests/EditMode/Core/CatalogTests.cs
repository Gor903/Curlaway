using System;
using System.Collections.Generic;
using Curlaway.Core;
using NUnit.Framework;

namespace Curlaway.Tests.Core
{
    public class CatalogTests
    {
        static readonly DifficultyWeights Weights = new DifficultyWeights { scarcity = 10, lineCount = 0.1, length = 0.5, corners = 1, distance = 0.2 };

        static ChapterSpec Spec(int w, int h, int count, long seed)
        {
            return new ChapterSpec
            {
                generator = new GeneratorSettings { width = w, height = h, targetDensity = 0.85, minLength = 2, maxLength = 6, turnChance = 0.35, maxFailures = 400 },
                gate = new GateSettings { minDensity = 0.85, minLineLength = 2, maxWidth = 12, maxHeight = 18 },
                levelCount = count, firstSeed = seed, maxSeeds = 500, hardRun = 3,
            };
        }

        [Test]
        public void BuildsUniqueGatedChaptersDeterministically()
        {
            var specs = new[] { Spec(5, 5, 8, 100), Spec(7, 9, 8, 200) };
            LevelSet a = Catalog.Build(specs, Weights);
            LevelSet b = Catalog.Build(specs, Weights);

            var all = new List<LevelData>();
            for (int c = 0; c < specs.Length; c++)
            {
                Assert.AreEqual(8, a.chapters[c].levels.Length);
                CollectionAssert.AreEqual(a.chapters[c].seeds, b.chapters[c].seeds);
                foreach (LevelData level in a.chapters[c].levels)
                {
                    CollectionAssert.IsEmpty(LevelGate.Check(level, specs[c].gate));
                    all.Add(level);
                }
            }
            CollectionAssert.IsEmpty(LevelGate.FindDuplicates(all));
        }

        [Test]
        public void FixedLevelsOpenTheChapterWithTheirLessons()
        {
            ChapterSpec spec = Spec(5, 5, 6, 300);
            var tutorial = LevelData.FromBoard(TestBoards.B(2, 1, TestBoards.L(0, Direction.Up, 0, 0)));
            spec.fixedLevels = new[] { tutorial };
            spec.fixedLessons = new[] { Lesson.TapFree };
            spec.fixedGate = new GateSettings { minDensity = 0, minLineLength = 1, maxWidth = 12, maxHeight = 18 };
            LevelSet set = Catalog.Build(new[] { spec }, Weights);
            Assert.AreEqual(6, set.chapters[0].levels.Length);
            Assert.AreSame(tutorial, set.chapters[0].levels[0]);
            Assert.AreEqual(-1, set.chapters[0].seeds[0]);
            Assert.AreEqual(Lesson.TapFree, set.chapters[0].lessons[0]);
            Assert.AreEqual(Lesson.None, set.chapters[0].lessons[1]);
        }

        [Test]
        public void BrokenFixedLevelIsRefused()
        {
            ChapterSpec spec = Spec(5, 5, 3, 1);
            spec.fixedLevels = new[] { LevelData.FromBoard(TestBoards.B(2, 1, TestBoards.L(0, Direction.Right, 0, 0), TestBoards.L(1, Direction.Left, 1, 0))) };
            spec.fixedGate = new GateSettings { maxWidth = 12, maxHeight = 18 };
            var e = Assert.Throws<InvalidOperationException>(() => Catalog.Build(new[] { spec }, Weights));
            StringAssert.Contains("unsolvable", e.Message);
        }

        [Test]
        public void ImpossibleChapterSaysWhich()
        {
            ChapterSpec spec = Spec(5, 5, 3, 1);
            spec.gate.maxWidth = 4;
            var e = Assert.Throws<InvalidOperationException>(() => Catalog.Build(new[] { spec }, Weights));
            StringAssert.Contains("Chapter 1", e.Message);
        }

        [Test]
        public void ArrangeIsAPermutationWithBreathers()
        {
            var scores = new List<double>();
            var rng = new Rng(5);
            for (int i = 0; i < 30; i++) scores.Add(rng.NextDouble() * 100);
            int[] order = ChapterOrder.Arrange(scores, 4);

            CollectionAssert.AreEquivalent(new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29 }, order);
            // every fifth slot is a breather, no harder than the level just before it
            for (int i = 4; i < order.Length; i += 5)
                Assert.LessOrEqual(scores[order[i]], scores[order[i - 1]]);
            // and the levels between breathers climb
            for (int i = 1; i < order.Length; i++)
                if (i % 5 != 4 && (i - 1) % 5 != 4) Assert.GreaterOrEqual(scores[order[i]], scores[order[i - 1]]);
        }
    }
}
