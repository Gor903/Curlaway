using Curlaway.Ads;
using NUnit.Framework;

namespace Curlaway.Tests.Ads
{
    // One failed load used to mean no ads until the game was restarted.
    public class AdRetryTests
    {
        static float FailAndWait(AdRetry retry)
        {
            Assert.IsTrue(retry.TrySchedule(out float delay));
            retry.NoteWaitOver();
            return delay;
        }

        [Test]
        public void EveryFailure_GetsAnotherTry_LessOftenUpToTheLimit()
        {
            var retry = new AdRetry();
            float previous = FailAndWait(retry);
            Assert.AreEqual(AdRetry.FirstDelaySeconds, previous);
            for (int i = 0; i < 20; i++)
            {
                float delay = FailAndWait(retry);
                Assert.GreaterOrEqual(delay, previous);
                Assert.LessOrEqual(delay, AdRetry.LongestDelaySeconds);
                previous = delay;
            }
            Assert.AreEqual(AdRetry.LongestDelaySeconds, previous);
        }

        [Test]
        public void OnlyOneRetry_WaitsAtATime()
        {
            var retry = new AdRetry();
            Assert.IsTrue(retry.TrySchedule(out _));
            Assert.IsFalse(retry.TrySchedule(out _));
            retry.NoteWaitOver();
            Assert.IsTrue(retry.TrySchedule(out _));
        }

        [Test]
        public void ALoadedAd_StartsTheDelaysOver()
        {
            var retry = new AdRetry();
            FailAndWait(retry);
            FailAndWait(retry);
            retry.NoteLoaded();
            Assert.AreEqual(AdRetry.FirstDelaySeconds, FailAndWait(retry));
        }
    }
}
