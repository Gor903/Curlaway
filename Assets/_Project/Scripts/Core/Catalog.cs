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
        // Hand-made levels that open the chapter in this order (onboarding); the generator fills the rest.
        [NonSerialized] public LevelData[] fixedLevels;
        // What each fixed level teaches, same order; missing entries mean Lesson.None.
        [NonSerialized] public Lesson[] fixedLessons;
        public GateSettings fixedGate = new GateSettings();
    }

    [Serializable]
    public sealed class ChapterLevels
    {
        public LevelData[] levels = new LevelData[0];
        public double[] scores = new double[0];
        public long[] seeds = new long[0];
        public Lesson[] lessons = new Lesson[0];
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
            LevelData[] fixedLevels = spec.fixedLevels ?? new LevelData[0];
            for (int f = 0; f < fixedLevels.Length; f++)
            {
                List<string> problems = LevelGate.Check(fixedLevels[f], spec.fixedGate);
                if (problems.Count > 0)
                    throw new InvalidOperationException("Chapter " + (index + 1) + " fixed level " + (f + 1) + ": " + string.Join("; ", problems.ToArray()));
                if (!seen.Add(LevelGate.CanonicalKey(fixedLevels[f])))
                    throw new InvalidOperationException("Chapter " + (index + 1) + " fixed level " + (f + 1) + " duplicates another level.");
            }

            int wanted = spec.levelCount - fixedLevels.Length;
            if (wanted < 0) throw new InvalidOperationException("Chapter " + (index + 1) + " has more fixed levels than levelCount.");
            var levels = new List<LevelData>();
            var scores = new List<double>();
            var seeds = new List<long>();

            for (int i = 0; i < spec.maxSeeds && levels.Count < wanted; i++)
            {
                long seed = spec.firstSeed + i;
                LevelData level = Generator.Generate(spec.generator, (ulong)seed);
                if (level == null || LevelGate.Check(level, spec.gate).Count > 0) continue;
                if (!seen.Add(LevelGate.CanonicalKey(level))) continue;
                levels.Add(level);
                scores.Add(Difficulty.Score(Difficulty.Measure(level.ToBoard()), weights));
                seeds.Add(seed);
            }

            if (levels.Count < wanted)
                throw new InvalidOperationException("Chapter " + (index + 1) + " found " + levels.Count + " of " + wanted
                    + " levels in " + spec.maxSeeds + " seeds; loosen its settings or allow more seeds.");

            int[] order = ChapterOrder.Arrange(scores, spec.hardRun);
            int n = fixedLevels.Length + order.Length;
            var result = new ChapterLevels { levels = new LevelData[n], scores = new double[n], seeds = new long[n], lessons = new Lesson[n] };
            for (int f = 0; f < fixedLevels.Length; f++)
            {
                result.levels[f] = fixedLevels[f];
                result.scores[f] = 0;
                // Hand-made levels have no seed.
                result.seeds[f] = -1;
                result.lessons[f] = spec.fixedLessons != null && f < spec.fixedLessons.Length ? spec.fixedLessons[f] : Lesson.None;
            }
            for (int i = 0; i < order.Length; i++)
            {
                result.levels[fixedLevels.Length + i] = levels[order[i]];
                result.scores[fixedLevels.Length + i] = scores[order[i]];
                result.seeds[fixedLevels.Length + i] = seeds[order[i]];
            }
            return result;
        }
    }
}
