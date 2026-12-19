using System;
using UnityEngine;

namespace Curlaway.Ads
{
    // No SDK, no network: nothing is ever ready, rewarded calls fail like a no-fill, an interstitial just moves on.
    public sealed class NullAdService : IAdService
    {
        public event Action ReadinessChanged
        {
            add { }
            remove { }
        }

        public void Init() { }

        public bool IsRewardedReady(RewardedPlacement placement) => false;

        public void ShowRewarded(RewardedPlacement placement, Action<bool> onDone) => onDone?.Invoke(false);

        public bool IsInterstitialReady => false;

        public void ShowInterstitial(Action onClosed) => onClosed?.Invoke();

        // Without an ad SDK there is no consent form, so the privacy entry shows the policy itself.
        public bool PrivacyOptionsRequired => false;

        public void ShowPrivacyOptions() => Application.OpenURL(AdSettings.PrivacyPolicyUrl);
    }
}
