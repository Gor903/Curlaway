using System.Collections.Generic;
using Curlaway.Core;
using Curlaway.Editor.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Curlaway.Tests.Levels
{
    // The level gate (PLAN.md §4.2) applied to what actually ships.
    public class ShippedLevelsTests
    {
        LevelSet shipped;
        LevelGenerationConfig config;

        [OneTimeSetUp]
        public void Load()
        {
            config = AssetDatabase.LoadAssetAtPath<LevelGenerationConfig>(LevelTool.ConfigPath);
            shipped = LevelTool.LoadShipped();
            Assert.IsNotNull(config, "missing " + LevelTool.ConfigPath);
            Assert.IsNotNull(shipped, "missing " + LevelTool.LevelsPath + "; run Curlaway > Levels > Generate");
        }

        [Test]
        public void HasEveryChapterAndLevel()
        {
            Assert.AreEqual(config.chapters.Length, shipped.chapters.Length);
            for (int c = 0; c < shipped.chapters.Length; c++)
                Assert.AreEqual(config.chapters[c].levelCount, shipped.chapters[c].levels.Length, "chapter " + (c + 1));
        }

        [Test]
        public void EveryLevelPassesItsChapterGate()
        {
            for (int c = 0; c < shipped.chapters.Length; c++)
            {
                LevelData[] levels = shipped.chapters[c].levels;
                for (int i = 0; i < levels.Length; i++)
                {
                    // Hand-made levels carry seed -1 and answer to the looser fixed gate.
                    GateSettings gate = shipped.chapters[c].seeds[i] < 0 ? config.chapters[c].fixedGate : config.chapters[c].gate;
                    List<string> problems = LevelGate.Check(levels[i], gate);
                    Assert.IsEmpty(problems, "chapter " + (c + 1) + " level " + (i + 1) + ": " + string.Join("; ", problems));
                }
            }
        }

        [Test]
        public void OnboardingOpensChapterOneInLessonOrder()
        {
            var expected = new[] { Lesson.TapFree, Lesson.BlockedCostsALife, Lesson.Chains, Lesson.Curves, Lesson.Hints };
            for (int i = 0; i < expected.Length; i++) Assert.AreEqual(expected[i], shipped.chapters[0].lessons[i]);
            Assert.AreEqual(Lesson.None, shipped.chapters[0].lessons[expected.Length]);
        }

        [Test]
        public void NoTwoLevelsAreTheSameBoard()
        {
            var all = new List<LevelData>();
            foreach (ChapterLevels chapter in shipped.chapters) all.AddRange(chapter.levels);
            Assert.IsEmpty(LevelGate.FindDuplicates(all));
        }

        // The file must be exactly what the config produces, so nobody ships a hand-edited or stale level.
        [Test]
        public void FileMatchesTheConfig()
        {
            LevelSet rebuilt = LevelTool.BuildFromConfig(config);
            // Raw text, because JsonUtility reads doubles back at ~15 digits and a parsed round-trip never matches.
            string file = AssetDatabase.LoadAssetAtPath<TextAsset>(LevelTool.LevelsPath).text;
            Assert.AreEqual(LevelTool.ToJson(rebuilt), file);
        }
    }
}
