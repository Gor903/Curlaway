using Curlaway.Ads;
using NUnit.Framework;

namespace Curlaway.Tests.Ads
{
    // One failed load used to mean no ads until the game was restarted.
    public class AdRetryTests
    {
        // Schedules a retry and returns how many seconds it waits.
        static int FailAndWait(AdRetry retry, bool online = true)
        {
            Assert.IsTrue(retry.TrySchedule(online));
            int seconds = 1;
            while (!retry.Tick(1f, online)) seconds++;
            return seconds;
        }

        [Test]
        public void EveryFailure_GetsAnotherTry_LessOftenUpToTheLimit()
        {
            var retry = new AdRetry();
            int previous = FailAndWait(retry);
            Assert.AreEqual((int)AdRetry.FirstDelaySeconds, previous);
            for (int i = 0; i < 20; i++)
            {
                int delay = FailAndWait(retry);
                Assert.GreaterOrEqual(delay, previous);
                Assert.LessOrEqual(delay, (int)AdRetry.LongestDelaySeconds);
                previous = delay;
            }
            Assert.AreEqual((int)AdRetry.LongestDelaySeconds, previous);
        }

        [Test]
        public void OnlyOneRetry_WaitsAtATime()
        {
            var retry = new AdRetry();
            Assert.IsTrue(retry.TrySchedule(true));
            Assert.IsFalse(retry.TrySchedule(true));
            Assert.IsTrue(retry.Tick(AdRetry.FirstDelaySeconds, true));
            Assert.IsFalse(retry.Tick(AdRetry.FirstDelaySeconds, true), "Nothing is waiting any more.");
            Assert.IsTrue(retry.TrySchedule(true));
        }

        [Test]
        public void ALoadedAd_StartsTheDelaysOver()
        {
            var retry = new AdRetry();
            FailAndWait(retry);
            FailAndWait(retry);
            retry.NoteLoaded();
            Assert.AreEqual((int)AdRetry.FirstDelaySeconds, FailAndWait(retry));
        }

        [Test]
        public void WhenTheInternetReturns_RetriesAtOnce_AndStartsTheDelaysOver()
        {
            var retry = new AdRetry();
            for (int i = 0; i < 6; i++) FailAndWait(retry, online: false);
            Assert.IsTrue(retry.TrySchedule(false));
            Assert.IsFalse(retry.Tick(1f, false));
            Assert.IsTrue(retry.Tick(1f, true));
            Assert.AreEqual((int)AdRetry.FirstDelaySeconds, FailAndWait(retry), "The first try after a reconnect can fail too.");
        }

        [Test]
        public void ALoadThatFailsJustAfterAReconnect_DoesNotKeepTheLongDelay()
        {
            var retry = new AdRetry();
            for (int i = 0; i < 6; i++) FailAndWait(retry, online: false);
            Assert.AreEqual((int)AdRetry.FirstDelaySeconds, FailAndWait(retry, online: true));
        }
    }
}
