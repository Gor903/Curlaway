using System;

namespace Curlaway.Ads
{
    public enum RewardedPlacement
    {
        Hint,
        ExtraLife,
        UnlockStyle,
    }

    // The single ad seam, so the game builds, runs and tests with no ad SDK present.
    public interface IAdService
    {
        // Raised when an ad finishes loading or is used up, so offer buttons can appear or hide.
        event Action ReadinessChanged;

        void Init();

        bool IsRewardedReady(RewardedPlacement placement);

        // Called with true only when the player earned the reward; false on no fill, no network or a skipped ad.
        void ShowRewarded(RewardedPlacement placement, Action<bool> onDone);

        bool IsInterstitialReady { get; }

        // onClosed runs once, after the ad closes or fails, so the game always moves on.
        void ShowInterstitial(Action onClosed);

        // True only where the consent rules require a way back to the consent choices (EEA, UK and the like).
        bool PrivacyOptionsRequired { get; }

        void ShowPrivacyOptions();
    }
}
