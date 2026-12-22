using System;
using System.Collections.Generic;
using System.Linq;
using Curlaway.Ads;
using NUnit.Framework;

namespace Curlaway.Tests.Ads
{
    // One ad unit per placement, live IDs only from the environment, and test IDs whenever one is missing.
    public class AdSettingsTests
    {
        static readonly AdIds[] Platforms = { AdIds.Android, AdIds.Ios };

        static Func<string, string> Env(Dictionary<string, string> vars) =>
            name => vars.TryGetValue(name, out string value) ? value : null;

        static Dictionary<string, string> AllLive(AdIds ids) => new Dictionary<string, string>
        {
            [ids.AppIdVar] = "app",
            [ids.InterstitialIdVar] = "interstitial",
            [ids.RewardedHintIdVar] = "hint",
            [ids.RewardedExtraLifeIdVar] = "life",
            [ids.RewardedUnlockStyleIdVar] = "style",
        };

        [TestCaseSource(nameof(Platforms))]
        public void EachPlacementGetsItsOwnUnit(AdIds ids)
        {
            AdSettings settings = AdSettings.FromEnvironment(Env(AllLive(ids)), ids);
            Assert.AreEqual("interstitial", settings.Interstitial);
            Assert.AreEqual("hint", settings.RewardedId(RewardedPlacement.Hint));
            Assert.AreEqual("life", settings.RewardedId(RewardedPlacement.ExtraLife));
            Assert.AreEqual("style", settings.RewardedId(RewardedPlacement.UnlockStyle));
            Assert.AreEqual("app", AdSettings.AppIdFrom(Env(AllLive(ids)), ids));
        }

        [Test]
        public void EveryPlacementHasAnId()
        {
            var settings = new AdSettings();
            foreach (RewardedPlacement placement in Enum.GetValues(typeof(RewardedPlacement)))
                Assert.IsNotEmpty(settings.RewardedId(placement), $"{placement} has no ad unit.");
        }

        [TestCaseSource(nameof(Platforms))]
        public void MissingOrBlankVars_FallBackToGoogleTestIds(AdIds ids)
        {
            var vars = AllLive(ids);
            vars[ids.RewardedHintIdVar] = "  ";
            vars.Remove(ids.InterstitialIdVar);
            vars.Remove(ids.AppIdVar);
            AdSettings settings = AdSettings.FromEnvironment(Env(vars), ids);
            Assert.AreEqual(ids.TestRewardedId, settings.RewardedHint);
            Assert.AreEqual(ids.TestInterstitialId, settings.Interstitial);
            Assert.AreEqual(ids.TestAppId, AdSettings.AppIdFrom(Env(vars), ids));
        }

        [TestCaseSource(nameof(Platforms))]
        public void LiveIds_NeedEveryVar(AdIds ids)
        {
            Assert.IsTrue(AdSettings.HasLiveIds(Env(AllLive(ids)), ids));
            foreach (string name in ids.RequiredVars)
            {
                var vars = AllLive(ids);
                vars.Remove(name);
                Assert.IsFalse(AdSettings.HasLiveIds(Env(vars), ids), $"Missing {name} still counts as live.");
            }
        }

        [TestCaseSource(nameof(Platforms))]
        public void TestIds_AreGooglesPublisher(AdIds ids)
        {
            const string googleTestPublisher = "ca-app-pub-3940256099942544";
            StringAssert.StartsWith(googleTestPublisher, ids.TestAppId);
            StringAssert.StartsWith(googleTestPublisher, ids.TestInterstitialId);
            StringAssert.StartsWith(googleTestPublisher, ids.TestRewardedId);
        }

        [Test]
        public void AndroidAndIos_ShareNoNameAndNoId()
        {
            CollectionAssert.IsEmpty(new HashSet<string>(AdIds.Android.RequiredVars).Intersect(AdIds.Ios.RequiredVars));
            Assert.AreEqual("CURLAWAY_ADMOB_APP_ID", AdIds.Android.AppIdVar, "The CI secret's name must not change.");
            Assert.AreEqual("CURLAWAY_ADMOB_IOS_APP_ID", AdIds.Ios.AppIdVar);
            Assert.AreNotEqual(AdIds.Android.TestAppId, AdIds.Ios.TestAppId);
            Assert.AreNotEqual(AdIds.Android.TestInterstitialId, AdIds.Ios.TestInterstitialId);
            Assert.AreNotEqual(AdIds.Android.TestRewardedId, AdIds.Ios.TestRewardedId);
        }

        [Test]
        public void AndroidIdsNeverReachAnIosBuild()
        {
            AdSettings settings = AdSettings.FromEnvironment(Env(AllLive(AdIds.Android)), AdIds.Ios);
            Assert.AreEqual(AdIds.Ios.TestInterstitialId, settings.Interstitial);
            Assert.IsFalse(AdSettings.HasLiveIds(Env(AllLive(AdIds.Android)), AdIds.Ios));
        }
    }
}
