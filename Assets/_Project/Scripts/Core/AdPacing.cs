using System;

namespace Curlaway.Core
{
    // Every ad tunable; the values live in the gameplay config asset.
    [Serializable]
    public sealed class AdConfig
    {
        // 1-based: no interstitial after clearing this level or any before it.
        public int interstitialAfterLevel;
        public int levelsBetweenInterstitials;
        public float secondsBetweenAds;
        public int hintsPerAd;
        public int livesPerAd;
        public int revivesPerAttempt;
    }

    // When a between-levels interstitial may show; pure so the pacing players notice first stays under test.
    public sealed class InterstitialPacing
    {
        readonly AdConfig config;
        int levelsSinceAd;
        double lastAdAt = double.NegativeInfinity;

        public InterstitialPacing(AdConfig config)
        {
            this.config = config ?? throw new ArgumentNullException(nameof(config));
        }

        public void NoteLevelCleared()
        {
            levelsSinceAd++;
        }

        // levelNumber is the 1-based level just cleared; the level count restarts each session, so a fresh launch never opens on an ad.
        public bool ShouldShow(int levelNumber, double now, bool adsRemoved)
        {
            if (adsRemoved || levelNumber <= config.interstitialAfterLevel) return false;
            if (levelsSinceAd < config.levelsBetweenInterstitials) return false;
            return now - lastAdAt >= config.secondsBetweenAds;
        }

        public void NoteInterstitialShown(double now)
        {
            lastAdAt = now;
            levelsSinceAd = 0;
        }

        // A rewarded ad the player chose still counts as an ad watched, so the next interstitial waits the full gap.
        public void NoteRewardedShown(double now)
        {
            lastAdAt = now;
        }
    }
}
