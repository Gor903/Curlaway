using System;
using System.Collections.Generic;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

namespace Curlaway.Ads
{
    // AdMob behind the seam: one rewarded unit per placement and one interstitial, all held until UMP allows ad requests.
    public sealed class AdMobAdService : IAdService
    {
        readonly AdSettings settings = AdSettings.Load();
        readonly Dictionary<RewardedPlacement, RewardedAd> rewarded = new Dictionary<RewardedPlacement, RewardedAd>();
        readonly HashSet<RewardedPlacement> loadingRewarded = new HashSet<RewardedPlacement>();
        readonly Dictionary<RewardedPlacement, AdRetry> rewardedRetries = new Dictionary<RewardedPlacement, AdRetry>();
        readonly AdRetry interstitialRetry = new AdRetry();
        InterstitialAd interstitial;
        bool loadingInterstitial;
        bool started;

        public event Action ReadinessChanged;

        public void Init()
        {
            MobileAdsEventExecutor.Initialize();

            ConsentInformation.Update(new ConsentRequestParameters(), updateError => OnMain(() =>
            {
                ReadinessChanged?.Invoke();
                if (updateError != null)
                {
                    StartIfAllowed();
                    return;
                }
                ConsentForm.LoadAndShowConsentFormIfRequired(_ => OnMain(() =>
                {
                    StartIfAllowed();
                    ReadinessChanged?.Invoke();
                }));
            }));

            // Consent given in an earlier session already allows requests, so ads need not wait for the round-trip.
            StartIfAllowed();
        }

        // The SDK calls back on its own threads; the game's UI and state are main-thread only.
        static void OnMain(Action action) => MobileAdsEventExecutor.ExecuteInUpdate(action);

        void StartIfAllowed()
        {
            if (started || !ConsentInformation.CanRequestAds()) return;
            started = true;
            MobileAds.Initialize(_ => OnMain(() =>
            {
                LoadInterstitial();
                foreach (RewardedPlacement placement in Enum.GetValues(typeof(RewardedPlacement)))
                    LoadRewarded(placement);
            }));
        }

        public bool IsRewardedReady(RewardedPlacement placement) =>
            rewarded.TryGetValue(placement, out RewardedAd ad) && ad.CanShowAd();

        public bool IsInterstitialReady => interstitial != null && interstitial.CanShowAd();

        void LoadRewarded(RewardedPlacement placement)
        {
            if (!started || loadingRewarded.Contains(placement) || rewarded.ContainsKey(placement)) return;
            loadingRewarded.Add(placement);
            RewardedAd.Load(settings.RewardedId(placement), new AdRequest(), (ad, error) => OnMain(() =>
            {
                loadingRewarded.Remove(placement);
                if (!rewardedRetries.TryGetValue(placement, out AdRetry retry))
                    rewardedRetries[placement] = retry = new AdRetry();
                if (ad == null)
                {
                    RetryLater(retry, () => LoadRewarded(placement));
                    return;
                }
                retry.NoteLoaded();
                rewarded[placement] = ad;
                ReadinessChanged?.Invoke();
            }));
        }

        void LoadInterstitial()
        {
            if (!started || loadingInterstitial || interstitial != null) return;
            loadingInterstitial = true;
            InterstitialAd.Load(settings.Interstitial, new AdRequest(), (ad, error) => OnMain(() =>
            {
                loadingInterstitial = false;
                if (ad == null)
                {
                    RetryLater(interstitialRetry, LoadInterstitial);
                    return;
                }
                interstitialRetry.NoteLoaded();
                interstitial = ad;
                ReadinessChanged?.Invoke();
            }));
        }

        // No network or no ad to serve is often brief, so a failed load is never the last one of the session.
        static async void RetryLater(AdRetry retry, Action load)
        {
            if (!retry.TrySchedule(out float delay)) return;
            await Awaitable.WaitForSecondsAsync(delay);
            retry.NoteWaitOver();
            load();
        }

        public void ShowRewarded(RewardedPlacement placement, Action<bool> onDone)
        {
            if (!rewarded.TryGetValue(placement, out RewardedAd ad) || !ad.CanShowAd())
            {
                // An expired ad can no longer show, so it is dropped and a fresh one requested.
                if (ad != null)
                {
                    rewarded.Remove(placement);
                    ad.Destroy();
                }
                LoadRewarded(placement);
                ReadinessChanged?.Invoke();
                onDone?.Invoke(false);
                return;
            }

            rewarded.Remove(placement);
            bool earned = false, finished = false;

            // Close and fail can both arrive for one ad, and the reward lands before either.
            void Finish()
            {
                if (finished) return;
                finished = true;
                ad.Destroy();
                onDone?.Invoke(earned);
                LoadRewarded(placement);
                ReadinessChanged?.Invoke();
            }

            ad.OnAdFullScreenContentClosed += () => OnMain(Finish);
            ad.OnAdFullScreenContentFailed += _ => OnMain(Finish);
            ad.Show(_ => OnMain(() => earned = true));
        }

        public void ShowInterstitial(Action onClosed)
        {
            InterstitialAd ad = interstitial;
            interstitial = null;
            if (ad == null || !ad.CanShowAd())
            {
                ad?.Destroy();
                LoadInterstitial();
                onClosed?.Invoke();
                return;
            }

            bool finished = false;
            void Finish()
            {
                if (finished) return;
                finished = true;
                ad.Destroy();
                onClosed?.Invoke();
                LoadInterstitial();
                ReadinessChanged?.Invoke();
            }

            ad.OnAdFullScreenContentClosed += () => OnMain(Finish);
            ad.OnAdFullScreenContentFailed += _ => OnMain(Finish);
            ad.Show();
        }

        public bool PrivacyOptionsRequired =>
            ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;

        public void ShowPrivacyOptions()
        {
            if (ConsentInformation.PrivacyOptionsRequirementStatus != PrivacyOptionsRequirementStatus.Required)
            {
                Application.OpenURL(AdSettings.PrivacyPolicyUrl);
                return;
            }

            ConsentForm.ShowPrivacyOptionsForm(error => OnMain(() =>
            {
                if (error != null) Application.OpenURL(AdSettings.PrivacyPolicyUrl);
                StartIfAllowed();
            }));
        }
    }
}
