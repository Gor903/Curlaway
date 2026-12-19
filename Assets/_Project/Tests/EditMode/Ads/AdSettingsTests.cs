using System;
using System.Collections.Generic;
using Curlaway.Ads;
using NUnit.Framework;

namespace Curlaway.Tests.Ads
{
    // One ad unit per placement, live IDs only from the environment, and test IDs whenever one is missing.
    public class AdSettingsTests
    {
        static Func<string, string> Env(Dictionary<string, string> vars) =>
            name => vars.TryGetValue(name, out string value) ? value : null;

        static Dictionary<string, string> AllLive() => new Dictionary<string, string>
        {
            [AdSettings.AppIdVar] = "app",
            [AdSettings.InterstitialIdVar] = "interstitial",
            [AdSettings.RewardedHintIdVar] = "hint",
            [AdSettings.RewardedExtraLifeIdVar] = "life",
            [AdSettings.RewardedUnlockStyleIdVar] = "style",
        };

        [Test]
        public void EachPlacementGetsItsOwnUnit()
        {
            AdSettings settings = AdSettings.FromEnvironment(Env(AllLive()));
            Assert.AreEqual("interstitial", settings.Interstitial);
            Assert.AreEqual("hint", settings.RewardedId(RewardedPlacement.Hint));
            Assert.AreEqual("life", settings.RewardedId(RewardedPlacement.ExtraLife));
            Assert.AreEqual("style", settings.RewardedId(RewardedPlacement.UnlockStyle));
            Assert.AreEqual("app", AdSettings.AppIdFrom(Env(AllLive())));
        }

        [Test]
        public void EveryPlacementHasAnId()
        {
            var settings = new AdSettings();
            foreach (RewardedPlacement placement in Enum.GetValues(typeof(RewardedPlacement)))
                Assert.IsNotEmpty(settings.RewardedId(placement), $"{placement} has no ad unit.");
        }

        [Test]
        public void MissingOrBlankVars_FallBackToGoogleTestIds()
        {
            var vars = AllLive();
            vars[AdSettings.RewardedHintIdVar] = "  ";
            vars.Remove(AdSettings.InterstitialIdVar);
            vars.Remove(AdSettings.AppIdVar);
            AdSettings settings = AdSettings.FromEnvironment(Env(vars));
            Assert.AreEqual(AdSettings.TestRewardedId, settings.RewardedHint);
            Assert.AreEqual(AdSettings.TestInterstitialId, settings.Interstitial);
            Assert.AreEqual(AdSettings.TestAppId, AdSettings.AppIdFrom(Env(vars)));
        }

        [Test]
        public void LiveIds_NeedEveryVar()
        {
            Assert.IsTrue(AdSettings.HasLiveIds(Env(AllLive())));
            foreach (string name in AdSettings.RequiredVars)
            {
                var vars = AllLive();
                vars.Remove(name);
                Assert.IsFalse(AdSettings.HasLiveIds(Env(vars)), $"Missing {name} still counts as live.");
            }
        }

        [Test]
        public void TestIds_AreGooglesPublisher()
        {
            const string googleTestPublisher = "ca-app-pub-3940256099942544";
            StringAssert.StartsWith(googleTestPublisher, AdSettings.TestAppId);
            StringAssert.StartsWith(googleTestPublisher, AdSettings.TestInterstitialId);
            StringAssert.StartsWith(googleTestPublisher, AdSettings.TestRewardedId);
        }
    }
}
