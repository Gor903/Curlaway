using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using Curlaway.Core;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.TestTools;

namespace Curlaway.Tests.PlayMode
{
    // The biggest board must animate without allocating once the pools are warm.
    public class PerformanceTests : GameTestFixture
    {
        const int Chapter10 = 9;
        const int Chapter10First = 270;
        const int BoardWidth = 12;
        const int BoardHeight = 18;
        const int IdleFrames = 10;
        const int MeasuredRemovals = 5;
        // The recorder reports the previous frame and the tap frame itself allocates, so measuring starts after these.
        const int SettleFrames = 3;
        const int MaxSamples = 20000;
        const int MaxSteps = 200000;
        const string GameplayAssemblyPrefix = "Curlaway.";

        IEnumerator OpenChapter10()
        {
            yield return Boot(cleared: Chapter10First);
            Assert.AreEqual(Chapter10First, app.Progress.IndexOf(Chapter10, 0));
            yield return OpenLevel(Chapter10First);
            Assert.AreEqual(BoardWidth, controller.Session.Board.Width);
            Assert.AreEqual(BoardHeight, controller.Session.Board.Height);
        }

        // Warms the pools and the first-use paths with one blocked tap and one removal.
        IEnumerator WarmUp()
        {
            yield return TapLine(FirstBlockedLine());
            yield return WaitFor(() => !controller.View.IsAnimating, "the nudge to finish");
            yield return RemoveOneFreeLine(_ => { });
        }

        IEnumerator TapLine(int id)
        {
            Assert.AreNotEqual(Board.Empty, id, "No line to tap.");
            yield return Tap(CenterOfFirstCell(controller.Session.Board.GetLine(id)));
        }

        [UnityTest]
        public IEnumerator Chapter10_Animations_AllocateNothingPerFrame()
        {
            yield return OpenChapter10();
            yield return WarmUp();

            // Start a blocked tap and several removals together, so every animation kind runs at once.
            yield return TapLine(FirstBlockedLine());
            for (int i = 0; i < MeasuredRemovals; i++) yield return TapLine(controller.Session.Board.FreeLines()[0]);
            Assert.IsTrue(controller.View.IsAnimating, "No animation was started.");

            Action[] ticks = GameplayTicks();
            Assert.Greater(ticks.Length, 0, "No gameplay Update found.");

            // GetAllocatedBytesForCurrentThread always reads 0 in Unity's runtime, so the managed heap's used size is the allocation meter.
            long before = GC.GetTotalMemory(false);
            int steps = 0;
            while (controller.View.IsAnimating && steps < MaxSteps)
            {
                for (int i = 0; i < ticks.Length; i++) ticks[i]();
                steps++;
            }
            long allocated = GC.GetTotalMemory(false) - before;

            Assert.IsFalse(controller.View.IsAnimating, "The animations did not finish within " + MaxSteps + " steps.");
            Assert.Greater(steps, 0);
            TestContext.WriteLine("Gameplay Update/LateUpdate: " + ticks.Length + " callbacks, " + steps + " steps, " + allocated + " B allocated");
            Assert.AreEqual(0, allocated, "Gameplay code allocated while animating.");
        }

        [UnityTest]
        public IEnumerator Chapter10_RealFrames_ReportGcAndFrameTime()
        {
            yield return OpenChapter10();

            using (ProfilerRecorder gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame"))
            {
                yield return null;
                Assert.IsTrue(gc.Valid, "The GC Allocated In Frame counter is not available.");
                yield return WarmUp();
                yield return WaitFor(() => !controller.View.IsAnimating, "the animations to finish");

                var idle = new long[IdleFrames];
                for (int i = 0; i < IdleFrames; i++)
                {
                    yield return null;
                    idle[i] = gc.LastValue;
                }

                var allocs = new long[MaxSamples];
                var frameMs = new float[MaxSamples];
                int frames = 0;
                for (int step = 0; step <= MeasuredRemovals; step++)
                {
                    int id = step == 0 ? FirstBlockedLine() : controller.Session.Board.FreeLines()[0];
                    yield return TapLine(id);
                    for (int i = 0; i < SettleFrames; i++) yield return null;
                    while (controller.View.IsAnimating && frames < MaxSamples)
                    {
                        yield return null;
                        allocs[frames] = gc.LastValue;
                        frameMs[frames] = Time.unscaledDeltaTime * 1000f;
                        frames++;
                    }
                }

                float sum = 0f;
                float worst = 0f;
                for (int i = 0; i < frames; i++)
                {
                    sum += frameMs[i];
                    worst = Mathf.Max(worst, frameMs[i]);
                }
                TestContext.WriteLine("EDITOR frame time (not device): avg " + (sum / Mathf.Max(1, frames)).ToString("F2") + " ms, max " + worst.ToString("F2") + " ms over " + frames + " frames");
                TestContext.WriteLine("GC per idle frame (bytes x frames): " + Histogram(idle, IdleFrames));
                TestContext.WriteLine("GC per animation frame (bytes x frames): " + Histogram(allocs, frames));
                Assert.Greater(frames, 0, "No animation frames were measured.");
                Assert.Less(frames, MaxSamples, "The sample cap cut an animation short.");
            }
        }

        // Every gameplay Update and LateUpdate in the scene, bound once so calling them costs nothing.
        static Action[] GameplayTicks()
        {
            var ticks = new List<Action>();
            foreach (MonoBehaviour behaviour in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude))
            {
                Type type = behaviour.GetType();
                if (!type.Assembly.GetName().Name.StartsWith(GameplayAssemblyPrefix, StringComparison.Ordinal)) continue;
                foreach (string name in new[] { "Update", "LateUpdate" })
                {
                    MethodInfo method = type.GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
                    if (method != null) ticks.Add((Action)Delegate.CreateDelegate(typeof(Action), behaviour, method));
                }
            }
            return ticks.ToArray();
        }

        static string Histogram(long[] values, int count)
        {
            var counts = new SortedDictionary<long, int>();
            for (int i = 0; i < count; i++)
            {
                int n;
                counts.TryGetValue(values[i], out n);
                counts[values[i]] = n + 1;
            }
            var text = new StringBuilder();
            foreach (KeyValuePair<long, int> pair in counts) text.Append(pair.Key).Append("x").Append(pair.Value).Append(' ');
            return text.ToString();
        }
    }
}
