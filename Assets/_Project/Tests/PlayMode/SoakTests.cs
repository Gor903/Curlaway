using System;
using System.Collections;
using System.Text;
using Curlaway.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.TestTools;

namespace Curlaway.Tests.PlayMode
{
    // Plays many levels in a row the way a player does (clear, Next, clear...) and checks that nothing piles up between levels.
    public class SoakTests : GameTestFixture
    {
        const int Levels = 40;
        const int WarmLevels = 5;
        const int IdleFrames = 20;

        [UnityTest]
        public IEnumerator ManyLevelsInARow_NothingAccumulates()
        {
            yield return Boot();
            yield return OpenLevel(0);
            var hud = UnityEngine.Object.FindAnyObjectByType<Hud>();

            var gameObjects = new int[Levels];
            var allObjects = new int[Levels];
            var managed = new long[Levels];
            var native = new long[Levels];
            var frameMs = new float[Levels];
            var log = new StringBuilder("level gameObjects allObjects managedKB nativeKB idleFrameMs\n");

            for (int level = 0; level < Levels; level++)
            {
                Assert.AreEqual(level, controller.LevelIndex);
                yield return ClearBoardWithBot();
                yield return WaitFor(() => controller.IsWinShown, "the win overlay");

                float sum = 0f;
                for (int i = 0; i < IdleFrames; i++)
                {
                    yield return null;
                    sum += Time.unscaledDeltaTime * 1000f;
                }
                frameMs[level] = sum / IdleFrames;
                GC.Collect();
                gameObjects[level] = UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
                allObjects[level] = Resources.FindObjectsOfTypeAll<UnityEngine.Object>().Length;
                managed[level] = GC.GetTotalMemory(true);
                native[level] = Profiler.GetTotalAllocatedMemoryLong();
                log.Append(level + 1).Append(' ').Append(gameObjects[level]).Append(' ').Append(allObjects[level]).Append(' ')
                    .Append(managed[level] / 1024).Append(' ').Append(native[level] / 1024).Append(' ').Append(frameMs[level].ToString("F2")).Append('\n');

                hud.NextButton.onClick.Invoke();
                yield return null;
            }

            TestContext.WriteLine("SOAK\n" + log);
            Assert.AreEqual(gameObjects[WarmLevels], gameObjects[Levels - 1], "GameObjects pile up between levels.");
            Assert.LessOrEqual(allObjects[Levels - 1] - allObjects[WarmLevels], 50, "Unity objects pile up between levels.");
            Assert.Less(managed[Levels - 1] - managed[WarmLevels], 2L * 1024 * 1024, "Managed memory grows level after level.");
        }
    }
}
