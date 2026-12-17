using System.Collections.Generic;
using Curlaway.Core;
using NUnit.Framework;

namespace Curlaway.Tests.Core
{
    public class KnotGeneratorTests
    {
        static GeneratorSettings Knot(int w, int h, int min, int max)
        {
            return new GeneratorSettings
            {
                width = w, height = h, targetDensity = 1.0,
                minLength = min, maxLength = max, turnChance = 0.5, maxFailures = 1, knot = true,
            };
        }

        static IEnumerable<GeneratorSettings> Sizes()
        {
            yield return Knot(3, 3, 1, 4);
            yield return Knot(7, 7, 3, 8);
            yield return Knot(12, 17, 4, 16);
            yield return Knot(17, 25, 4, 24);
        }

        [Test]
        public void EveryCellIsCoveredExactlyOnce()
        {
            foreach (GeneratorSettings s in Sizes())
            {
                for (ulong seed = 1; seed <= 25; seed++)
                {
                    LevelData level = Generator.Generate(s, seed);
                    var seen = new bool[s.width * s.height];
                    foreach (LineData line in level.lines)
                    {
                        foreach (int cell in line.path)
                        {
                            Assert.IsFalse(seen[cell], $"{s.width}x{s.height} seed {seed}: cell {cell} twice");
                            seen[cell] = true;
                        }
                    }
                    Assert.IsTrue(System.Array.TrueForAll(seen, v => v), $"{s.width}x{s.height} seed {seed}: a cell is empty");
                }
            }
        }

        [Test]
        public void EveryBoardIsSolvableAndLinesStayInLength()
        {
            foreach (GeneratorSettings s in Sizes())
            {
                for (ulong seed = 1; seed <= 25; seed++)
                {
                    LevelData level = Generator.Generate(s, seed);
                    Board board = level.ToBoard();
                    Assert.IsTrue(Solver.Solve(board).Solvable, $"{s.width}x{s.height} seed {seed}");
                    foreach (LineData line in level.lines)
                        Assert.LessOrEqual(line.path.Length, s.maxLength, $"{s.width}x{s.height} seed {seed}");
                }
            }
        }

        [Test]
        public void ReversePlacementOrderClearsTheBoard()
        {
            GeneratorSettings s = Knot(10, 13, 4, 13);
            LevelData level = Generator.Generate(s, 7);
            Board board = level.ToBoard();
            for (int id = level.lines.Length - 1; id >= 0; id--)
            {
                Assert.AreEqual(Board.Empty, board.FindBlocker(id), "line " + id + " is blocked");
                board.Remove(id);
            }
            Assert.IsTrue(board.IsEmpty);
        }

        [Test]
        public void SameSeedGivesTheSameKnot()
        {
            GeneratorSettings s = Knot(12, 17, 4, 16);
            LevelData a = Generator.Generate(s, 99), b = Generator.Generate(s, 99);
            Assert.AreEqual(a.lines.Length, b.lines.Length);
            for (int i = 0; i < a.lines.Length; i++)
            {
                CollectionAssert.AreEqual(a.lines[i].path, b.lines[i].path);
                Assert.AreEqual(a.lines[i].head, b.lines[i].head);
            }
        }

        [Test]
        public void LongLinesOnAverage()
        {
            GeneratorSettings s = Knot(15, 23, 4, 22);
            int lines = 0, cells = 0;
            for (ulong seed = 1; seed <= 20; seed++)
            {
                LevelData level = Generator.Generate(s, seed);
                lines += level.lines.Length;
                foreach (LineData line in level.lines) cells += line.path.Length;
            }
            Assert.Greater(cells / (double)lines, 8.0);
        }
    }
}
