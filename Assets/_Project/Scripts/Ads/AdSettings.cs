using System;
using UnityEngine;

namespace Curlaway.Ads
{
    // Live unit IDs are written at build time from env vars (Curlaway.Editor.AdIdsBuildStep); without them a build serves Google's test ads.
    [Serializable]
    public sealed class AdSettings
    {
        public const string ResourceName = "AdUnitIds";

        public const string PrivacyPolicyUrl = "https://curlaway-privacy.gor-beglaryan-rw.workers.dev/";

        // Apple shows this sentence in the tracking prompt; an iOS build without it crashes when the prompt opens.
        public const string TrackingUsageDescription =
            "This lets Google show you ads that are more relevant to you. The game plays the same either way.";

        public string Interstitial = AdIds.Current.TestInterstitialId;
        // One unit per placement, so AdMob reports each placement's earnings on its own.
        public string RewardedHint = AdIds.Current.TestRewardedId;
        public string RewardedExtraLife = AdIds.Current.TestRewardedId;
        public string RewardedUnlockStyle = AdIds.Current.TestRewardedId;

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
        public static AdSettings FromEnvironment(Func<string, string> env, AdIds ids) => new AdSettings
        {
            Interstitial = Read(env, ids.InterstitialIdVar) ?? ids.TestInterstitialId,
            RewardedHint = Read(env, ids.RewardedHintIdVar) ?? ids.TestRewardedId,
            RewardedExtraLife = Read(env, ids.RewardedExtraLifeIdVar) ?? ids.TestRewardedId,
            RewardedUnlockStyle = Read(env, ids.RewardedUnlockStyleIdVar) ?? ids.TestRewardedId,
        };

        public static string AppIdFrom(Func<string, string> env, AdIds ids) => Read(env, ids.AppIdVar) ?? ids.TestAppId;

        public static bool HasLiveIds(Func<string, string> env, AdIds ids)
        {
            foreach (string name in ids.RequiredVars)
                if (Read(env, name) == null) return false;
            return true;
        }

        static string Read(Func<string, string> env, string name) =>
            env(name) is string value && value.Trim().Length > 0 ? value.Trim() : null;
    }
}
