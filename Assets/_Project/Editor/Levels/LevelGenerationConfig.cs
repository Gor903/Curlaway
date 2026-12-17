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

        // Starting values for a new asset: 10 chapters of 30, 5x5 growing to 12x18 (PLAN.md §4).
        void Reset()
        {
            weights = new DifficultyWeights { scarcity = 10, lineCount = 0.05, length = 0.3, corners = 1.0, distance = 0.15 };
            const int count = 10;
            chapters = new ChapterSpec[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)(count - 1);
                int width = 5 + Mathf.RoundToInt(7 * t);
                int height = 5 + Mathf.RoundToInt(13 * t);
                double density = i < 4 ? 0.9 : 0.88;
                int minLength = i == 0 ? 1 : 2;
                chapters[i] = new ChapterSpec
                {
                    generator = new GeneratorSettings
                    {
                        width = width, height = height, targetDensity = density,
                        minLength = minLength, maxLength = Mathf.Min(4 + i, 10),
                        turnChance = 0.25 + 0.03 * i, maxFailures = 400,
                    },
                    gate = new GateSettings { minDensity = density, minLineLength = minLength, maxWidth = 12, maxHeight = 18 },
                    // Teaching levels are small on purpose; they must still be solvable, unique and fit.
                    fixedGate = new GateSettings { minDensity = 0, minLineLength = 1, maxWidth = 12, maxHeight = 18 },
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
