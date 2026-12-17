using Curlaway.Core;
using UnityEngine;

namespace Curlaway.Editor.Levels
{
    // Every number that shapes the shipped levels. Edit the asset, regenerate, commit both.
    [CreateAssetMenu(menuName = "Curlaway/Level Generation Config")]
    public sealed class LevelGenerationConfig : ScriptableObject
    {
        public DifficultyWeights weights = new DifficultyWeights();
        public ChapterSpec[] chapters = new ChapterSpec[0];

        // Starting values for a new asset: 10 chapters of 30 full "knot" boards, 7x7 growing to 17x25 (PLAN.md §4).
        static readonly int[] Widths = { 7, 8, 9, 10, 11, 12, 13, 14, 15, 17 };
        static readonly int[] Heights = { 7, 9, 11, 13, 15, 17, 19, 21, 23, 25 };
        static readonly int[] MaxLengths = { 8, 10, 12, 13, 15, 17, 19, 20, 22, 24 };
        static readonly double[] TurnChances = { 0.45, 0.47, 0.48, 0.5, 0.52, 0.53, 0.55, 0.57, 0.58, 0.6 };
        const int MaxWidth = 17;
        const int MaxHeight = 25;

        void Reset()
        {
            weights = new DifficultyWeights { scarcity = 10, lineCount = 0.05, length = 0.3, corners = 1.0, distance = 0.15 };
            chapters = new ChapterSpec[Widths.Length];
            for (int i = 0; i < chapters.Length; i++)
            {
                int minLength = i == 0 ? 3 : 4;
                chapters[i] = new ChapterSpec
                {
                    generator = new GeneratorSettings
                    {
                        width = Widths[i], height = Heights[i], targetDensity = 1.0,
                        minLength = minLength, maxLength = MaxLengths[i],
                        turnChance = TurnChances[i], maxFailures = 1, knot = true,
                    },
                    gate = new GateSettings { minDensity = 1.0, minLineLength = minLength, maxWidth = MaxWidth, maxHeight = MaxHeight },
                    // Teaching levels are small on purpose; they must still be solvable, unique and fit.
                    fixedGate = new GateSettings { minDensity = 0, minLineLength = 1, maxWidth = MaxWidth, maxHeight = MaxHeight },
                    levelCount = 30,
                    firstSeed = (i + 1) * 100000L,
                    maxSeeds = 5000,
                    hardRun = 4,
                };
            }
        }

        public void ApplyDefaults()
        {
            Reset();
        }
    }
}
