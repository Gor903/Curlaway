using Curlaway.Ads;
using Curlaway.Editor;
using NUnit.Framework;

namespace Curlaway.Tests.Ads
{
    // Ads wait on the tracking prompt, so its callback must always fire, and the iOS build must carry Apple's sentence.
    public class TrackingPromptTests
    {
        [Test]
        public void NoPromptAnswersAtOnce()
        {
            int calls = 0;
            new NoTrackingPrompt().Ask(() => calls++);
            Assert.AreEqual(1, calls);
        }

        [Test]
        public void IosPromptAnswersAtOnceOutsideIos()
        {
            int calls = 0;
            new IosTrackingPrompt().Ask(() => calls++);
            Assert.AreEqual(1, calls);
        }

        [Test]
        public void TrackingSentenceIsSet()
        {
            Assert.IsFalse(string.IsNullOrWhiteSpace(AdSettings.TrackingUsageDescription));
        }

        [Test]
        public void PluginStillHasTheTrackingField()
        {
            Assert.IsTrue(AdIdsBuildStep.PluginHasField(AdIdsBuildStep.PluginTrackingField));
        }
    }
}
