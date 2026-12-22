using System.Collections.Generic;

namespace Curlaway.Ads
{
    // One platform's env-var names and Google test IDs. AdMob treats Android and iOS as separate apps, so an ID is never shared.
    public sealed class AdIds
    {
        public readonly string AppIdVar;
        public readonly string InterstitialIdVar;
        public readonly string RewardedHintIdVar;
        public readonly string RewardedExtraLifeIdVar;
        public readonly string RewardedUnlockStyleIdVar;

        public readonly string TestAppId;
        public readonly string TestInterstitialId;
        public readonly string TestRewardedId;

        public readonly IReadOnlyList<string> RequiredVars;

        public static readonly AdIds Android = new AdIds("CURLAWAY_ADMOB_",
            "ca-app-pub-3940256099942544~3347511713",
            "ca-app-pub-3940256099942544/1033173712",
            "ca-app-pub-3940256099942544/5224354917");

        public static readonly AdIds Ios = new AdIds("CURLAWAY_ADMOB_IOS_",
            "ca-app-pub-3940256099942544~1458002511",
            "ca-app-pub-3940256099942544/4411468910",
            "ca-app-pub-3940256099942544/1712485313");

#if UNITY_IOS
        public static AdIds Current => Ios;
#else
        public static AdIds Current => Android;
#endif

        AdIds(string prefix, string testAppId, string testInterstitialId, string testRewardedId)
        {
            AppIdVar = prefix + "APP_ID";
            InterstitialIdVar = prefix + "INTERSTITIAL_ID";
            RewardedHintIdVar = prefix + "REWARDED_HINT_ID";
            RewardedExtraLifeIdVar = prefix + "REWARDED_EXTRA_LIFE_ID";
            RewardedUnlockStyleIdVar = prefix + "REWARDED_UNLOCK_STYLE_ID";
            RequiredVars = new[] { AppIdVar, InterstitialIdVar, RewardedHintIdVar, RewardedExtraLifeIdVar, RewardedUnlockStyleIdVar };
            TestAppId = testAppId;
            TestInterstitialId = testInterstitialId;
            TestRewardedId = testRewardedId;
        }
    }
}
