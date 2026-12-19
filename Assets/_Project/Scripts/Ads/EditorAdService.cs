using System;
using UnityEngine;

namespace Curlaway.Ads
{
    // Stands in for AdMob in the editor: every ad is ready and every rewarded ad pays out at once, so the offers can be tried without a phone.
    public sealed class EditorAdService : IAdService
    {
        public event Action ReadinessChanged
        {
            add { }
            remove { }
        }

        public int RewardedShown { get; private set; }
        public int InterstitialsShown { get; private set; }

        public void Init() { }

        public bool IsRewardedReady(RewardedPlacement placement) => true;

        public void ShowRewarded(RewardedPlacement placement, Action<bool> onDone)
        {
            RewardedShown++;
            onDone?.Invoke(true);
        }

        public bool IsInterstitialReady => true;

        public void ShowInterstitial(Action onClosed)
        {
            InterstitialsShown++;
            onClosed?.Invoke();
        }

        // Off by default, like most regions; tests turn it on to stand in for a consent region.
        public bool PrivacyOptionsRequired { get; set; }

        public void ShowPrivacyOptions() => Application.OpenURL(AdSettings.PrivacyPolicyUrl);
    }
}
