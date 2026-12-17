using System;
using System.Collections.Generic;

namespace Curlaway.Core
{
    [Serializable]
    public sealed class ChapterSpec
    {
        public GeneratorSettings generator = new GeneratorSettings();
        public GateSettings gate = new GateSettings();
        public int levelCount;
        public long firstSeed;
        // Seeds tried before the chapter is declared impossible with these settings.
        public int maxSeeds;
        public int hardRun;
    }

    [Serializable]
    public sealed class ChapterLevels
    {
        public LevelData[] levels = new LevelData[0];
        public double[] scores = new double[0];
        public long[] seeds = new long[0];
    }

    // The shipped level file: chapters in order, each already sorted for play.
    [Serializable]
    public sealed class LevelSet
    {
        public ChapterLevels[] chapters = new ChapterLevels[0];
    }

    public static class Catalog
    {
        // Deterministic: the same specs and weights always give the same set.
        public static LevelSet Build(IList<ChapterSpec> specs, DifficultyWeights weights)
        {
            if (specs == null) throw new ArgumentNullException(nameof(specs));
            if (weights == null) throw new ArgumentNullException(nameof(weights));

            var seen = new HashSet<string>();
            var set = new LevelSet { chapters = new ChapterLevels[specs.Count] };
            for (int c = 0; c < specs.Count; c++)
                set.chapters[c] = BuildChapter(c, specs[c], weights, seen);
            return set;
        }

        static ChapterLevels BuildChapter(int index, ChapterSpec spec, DifficultyWeights weights, HashSet<string> seen)
        {
            var levels = new List<LevelData>();
            var scores = new List<double>();
            var seeds = new List<long>();

            for (int i = 0; i < spec.maxSeeds && levels.Count < spec.levelCount; i++)
            {
                long seed = spec.firstSeed + i;
                LevelData level = Generator.Generate(spec.generator, (ulong)seed);
                if (level == null || LevelGate.Check(level, spec.gate).Count > 0) continue;
                if (!seen.Add(LevelGate.CanonicalKey(level))) continue;
                levels.Add(level);
                scores.Add(Difficulty.Score(Difficulty.Measure(level.ToBoard()), weights));
                seeds.Add(seed);
            }

            if (levels.Count < spec.levelCount)
                throw new InvalidOperationException("Chapter " + (index + 1) + " found " + levels.Count + " of " + spec.levelCount
                    + " levels in " + spec.maxSeeds + " seeds; loosen its settings or allow more seeds.");

            int[] order = ChapterOrder.Arrange(scores, spec.hardRun);
            var result = new ChapterLevels
            {
                levels = new LevelData[order.Length],
                scores = new double[order.Length],
                seeds = new long[order.Length],
            };
            for (int i = 0; i < order.Length; i++)
            {
                result.levels[i] = levels[order[i]];
                result.scores[i] = scores[order[i]];
                result.seeds[i] = seeds[order[i]];
            }
            return result;
        }
    }
}
