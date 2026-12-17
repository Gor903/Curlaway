using System.Collections;
using System.Collections.Generic;
using Curlaway.Audio;
using Curlaway.App;
using Curlaway.Core;
using Curlaway.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Curlaway.Tests.PlayMode
{
    // Sound and haptics follow the toggles; whether a speaker is really sounding is a device matter and is not asserted.
    public class FeedbackTests : GameTestFixture
    {
        [UnityTest]
        public IEnumerator SoundOff_RemovingALine_PlaysNoAudioSource()
        {
            yield return Boot();
            app.Progress.Data.sound = false;
            yield return OpenLevel(0);

            yield return RemoveOneFreeLine(_ => { });

            Assert.AreEqual(0, app.SoundOutput.PlayCount);
            foreach (AudioSource source in Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include))
                Assert.IsFalse(source.isPlaying);
        }

        [UnityTest]
        public IEnumerator SoundOn_RemovingALine_PlaysOneTone()
        {
            yield return Boot();
            yield return OpenLevel(0);

            yield return RemoveOneFreeLine(_ => { });

            Assert.AreEqual(1, app.SoundOutput.PlayCount);
            Assert.AreEqual(Sound.Tone, app.SoundOutput.LastSound);
        }

        [UnityTest]
        public IEnumerator ClearingLevel1_EndsOnTheChord()
        {
            yield return Boot();
            yield return OpenLevel(0);
            int lines = controller.Session.Board.LineCount;

            yield return ClearBoardWithBot();

            Assert.AreEqual(lines, app.SoundOutput.PlayCount);
            Assert.AreEqual(Sound.Chord, app.SoundOutput.LastSound);
        }

        [UnityTest]
        public IEnumerator BlockedTap_BuzzesOnce_RemovalNeverBuzzes()
        {
            var driver = new FakeHapticsDriver();
            AppController.HapticsDriverOverride = driver;
            yield return Boot(cleared: 1);
            yield return OpenLevel(1);

            int blocked = FirstBlockedLine();
            Assert.AreNotEqual(Board.Empty, blocked, "Level 2 has no blocked line to tap.");
            yield return Tap(CenterOfFirstCell(controller.Session.Board.GetLine(blocked)));
            yield return WaitFor(() => !controller.View.IsAnimating, "the nudge to finish");
            Assert.AreEqual(1, driver.Calls);
            Assert.AreEqual(app.AudioConfig.blockedBuzzMilliseconds, driver.LastMs);

            yield return RemoveOneFreeLine(_ => { });
            Assert.AreEqual(1, driver.Calls, "A removal buzzed.");
        }

        [UnityTest]
        public IEnumerator HapticsOff_BlockedTap_NeverBuzzes()
        {
            var driver = new FakeHapticsDriver();
            AppController.HapticsDriverOverride = driver;
            yield return Boot(cleared: 1);
            app.Progress.Data.haptics = false;
            yield return OpenLevel(1);

            int blocked = FirstBlockedLine();
            Assert.AreNotEqual(Board.Empty, blocked, "Level 2 has no blocked line to tap.");
            int lives = controller.Session.Lives;
            yield return Tap(CenterOfFirstCell(controller.Session.Board.GetLine(blocked)));

            Assert.AreEqual(lives - 1, controller.Session.Lives, "The tap did not land on the blocked line.");
            Assert.AreEqual(Sound.Blocked, app.SoundOutput.LastSound);
            Assert.AreEqual(0, driver.Calls);
        }

        [UnityTest]
        public IEnumerator FullClear_ReportsEveryRemovalInOrder_LastSlideIsSlower()
        {
            yield return Boot();
            yield return OpenLevel(0);
            int total = controller.Session.Board.LineCount;
            var removedBefore = new List<int>();
            var totals = new List<int>();
            var lasts = new List<bool>();
            controller.LineRemoved += (before, count, last) =>
            {
                removedBefore.Add(before);
                totals.Add(count);
                lasts.Add(last);
            };

            float lastElapsed = 0f;
            float lastNormal = 0f;
            while (!controller.Session.Board.IsEmpty)
            {
                int id = controller.Session.Board.FreeLines()[0];
                Line line = controller.Session.Board.GetLine(id);
                float travel = new SlideOut(line, controller.Session.Board.Width, controller.Session.Board.Height, controller.Config.arcSegments, controller.Config.slideMargin, controller.Config.HeadStraight).Travel;
                lastNormal = LineMotion.SlideDurationFor(travel, controller.Config, false);
                float start = Time.time;
                yield return Tap(CenterOfFirstCell(line));
                yield return WaitFor(() => !controller.View.IsAnimating, "the slide to finish");
                lastElapsed = Time.time - start;
            }

            Assert.AreEqual(total, removedBefore.Count);
            for (int i = 0; i < total; i++)
            {
                Assert.AreEqual(i, removedBefore[i], "removedBefore at removal " + i);
                Assert.AreEqual(total, totals[i]);
                Assert.AreEqual(i == total - 1, lasts[i], "last flag at removal " + i);
            }

            float slowdown = controller.Config.lastSlideSlowdown;
            Assert.AreEqual(lastNormal * slowdown, lastElapsed, lastNormal * slowdown * 0.2f, "The final slide did not take the slowed duration.");
        }
    }
}
