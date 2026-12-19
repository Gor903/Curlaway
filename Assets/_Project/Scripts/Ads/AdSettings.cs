using System;
using System.Collections.Generic;
using UnityEngine;

namespace Curlaway.Ads
{
    // Live unit IDs are written at build time from env vars (Curlaway.Editor.AdIdsBuildStep); without them a build serves Google's test ads.
    [Serializable]
    public sealed class AdSettings
    {
        public const string ResourceName = "AdUnitIds";

        public const string AppIdVar = "CURLAWAY_ADMOB_APP_ID";
        public const string InterstitialIdVar = "CURLAWAY_ADMOB_INTERSTITIAL_ID";
        public const string RewardedHintIdVar = "CURLAWAY_ADMOB_REWARDED_HINT_ID";
        public const string RewardedExtraLifeIdVar = "CURLAWAY_ADMOB_REWARDED_EXTRA_LIFE_ID";
        public const string RewardedUnlockStyleIdVar = "CURLAWAY_ADMOB_REWARDED_UNLOCK_STYLE_ID";

        public static readonly IReadOnlyList<string> RequiredVars = new[]
        {
            AppIdVar, InterstitialIdVar, RewardedHintIdVar, RewardedExtraLifeIdVar, RewardedUnlockStyleIdVar,
        };

        public const string TestAppId = "ca-app-pub-3940256099942544~3347511713";
        public const string TestInterstitialId = "ca-app-pub-3940256099942544/1033173712";
        public const string TestRewardedId = "ca-app-pub-3940256099942544/5224354917";

        public const string PrivacyPolicyUrl = "https://curlaway-privacy.gor-beglaryan-rw.workers.dev/";

        public string Interstitial = TestInterstitialId;
        // One unit per placement, so AdMob reports each placement's earnings on its own.
        public string RewardedHint = TestRewardedId;
        public string RewardedExtraLife = TestRewardedId;
        public string RewardedUnlockStyle = TestRewardedId;

        public string RewardedId(RewardedPlacement placement) => placement switch
        {
            RewardedPlacement.Hint => RewardedHint,
            RewardedPlacement.ExtraLife => RewardedExtraLife,
            RewardedPlacement.UnlockStyle => RewardedUnlockStyle,
            _ => throw new ArgumentOutOfRangeException(nameof(placement), placement, null),
        };

        public static AdSettings Load()
        {
            var asset = Resources.Load<TextAsset>(ResourceName);
            return asset != null ? JsonUtility.FromJson<AdSettings>(asset.text) : new AdSettings();
        }

        // env returns a variable's value or null; blank counts as unset.
        public static AdSettings FromEnvironment(Func<string, string> env) => new AdSettings
        {
            Interstitial = Read(env, InterstitialIdVar) ?? TestInterstitialId,
            RewardedHint = Read(env, RewardedHintIdVar) ?? TestRewardedId,
            RewardedExtraLife = Read(env, RewardedExtraLifeIdVar) ?? TestRewardedId,
            RewardedUnlockStyle = Read(env, RewardedUnlockStyleIdVar) ?? TestRewardedId,
        };

        public static string AppIdFrom(Func<string, string> env) => Read(env, AppIdVar) ?? TestAppId;

        public static bool HasLiveIds(Func<string, string> env)
        {
            foreach (string name in RequiredVars)
                if (Read(env, name) == null) return false;
            return true;
        }

        static string Read(Func<string, string> env, string name) =>
            env(name) is string value && value.Trim().Length > 0 ? value.Trim() : null;
    }
}
