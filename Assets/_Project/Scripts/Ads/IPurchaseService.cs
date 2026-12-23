using System;

namespace Curlaway.Ads
{
    public enum RestoreResult
    {
        Restored,
        NothingFound,
        Failed,
    }

    // The one-time Remove ads purchase, behind a seam so the editor and tests never touch a store.
    public interface IPurchaseService
    {
        // Raised on the main thread when the store says the player owns Remove ads: a new purchase or a restore on launch.
        event Action RemoveAdsOwned;

        // Raised when the price arrives or the store goes away, so the button can update.
        event Action Changed;

        void Init();

        bool CanBuy { get; }

        // The store's localised price, or empty until it is known.
        string RemoveAdsPrice { get; }

        void BuyRemoveAds();

        // Asks the store for earlier purchases; an owned one also raises RemoveAdsOwned. Apple requires a button for this.
        void Restore(Action<RestoreResult> onDone);

        // Asks whether the store still lists Remove ads, which a refund ends. Never answers when offline, on an error or in doubt.
        void CheckRemoveAds(Action<bool> onAnswer);
    }
}
