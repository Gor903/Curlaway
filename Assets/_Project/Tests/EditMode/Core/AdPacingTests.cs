using System;
using Curlaway.Core;
using NUnit.Framework;

namespace Curlaway.Tests.Core
{
    // The ad pacing players notice first, and the rule a later change is most likely to break silently.
    public class AdPacingTests
    {
        static readonly AdConfig Config = new AdConfig
        {
            interstitialAfterLevel = 10,
            levelsBetweenInterstitials = 4,
            secondsBetweenAds = 120f,
        };

        const double Late = 100000;

        static InterstitialPacing AfterLevels(int count)
        {
            var pacing = new InterstitialPacing(Config);
            for (int i = 0; i < count; i++) pacing.NoteLevelCleared();
            return pacing;
        }

        [Test]
        public void NoInterstitial_UpToTheFirstAdLevel()
        {
            InterstitialPacing pacing = AfterLevels(10);
            Assert.IsFalse(pacing.ShouldShow(10, Late, false));
            Assert.IsTrue(pacing.ShouldShow(11, Late, false));
        }

        [Test]
        public void NoInterstitial_UntilEnoughLevelsThisSession()
        {
            Assert.IsFalse(AfterLevels(3).ShouldShow(50, Late, false), "A fresh launch at level 50 still waits.");
            Assert.IsTrue(AfterLevels(4).ShouldShow(50, Late, false));
        }

        [Test]
        public void AfterAnInterstitial_WaitsForBothLevelsAndTime()
        {
            InterstitialPacing pacing = AfterLevels(4);
            pacing.NoteInterstitialShown(1000);
            for (int i = 0; i < 3; i++) pacing.NoteLevelCleared();
            Assert.IsFalse(pacing.ShouldShow(30, Late, false), "3 levels since the last ad.");
            pacing.NoteLevelCleared();
            Assert.IsFalse(pacing.ShouldShow(30, 1000 + Config.secondsBetweenAds - 1, false), "Inside the cooldown.");
            Assert.IsTrue(pacing.ShouldShow(30, 1000 + Config.secondsBetweenAds, false));
        }

        [Test]
        public void ARewardedAd_RestartsTheClockButNotTheLevelCount()
        {
            InterstitialPacing pacing = AfterLevels(4);
            pacing.NoteRewardedShown(500);
            Assert.IsFalse(pacing.ShouldShow(30, 500 + Config.secondsBetweenAds - 1, false));
            Assert.IsTrue(pacing.ShouldShow(30, 500 + Config.secondsBetweenAds, false));
        }

        [Test]
        public void RemovedAds_NeverShowAnInterstitial()
        {
            Assert.IsFalse(AfterLevels(100).ShouldShow(200, Late, true));
        }

        [Test]
        public void NullConfig_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new InterstitialPacing(null));
        }
    }
}
