using System;

namespace Curlaway.Ads
{
    // Stands in for the store in the editor: a fixed price and an instant purchase, so the flow can be tried without a phone.
    public sealed class EditorPurchaseService : IPurchaseService
    {
        public const string Price = "$1.99";

        public event Action RemoveAdsOwned;

        public event Action Changed
        {
            add { }
            remove { }
        }

        public void Init() { }

        public bool CanBuy => true;

        public string RemoveAdsPrice => Price;

        // Off by default, like a new player; tests turn it on to stand in for a purchase made on another phone.
        public bool BoughtBefore { get; set; }

        // Null gives no answer, like a store that cannot be reached; tests set it to stand in for a kept or refunded purchase.
        public bool? StillListed { get; set; }

        public void CheckRemoveAds(Action<bool> onAnswer)
        {
            if (StillListed.HasValue) onAnswer?.Invoke(StillListed.Value);
        }

        public void BuyRemoveAds()
        {
            BoughtBefore = true;
            RemoveAdsOwned?.Invoke();
        }

        public void Restore(Action<RestoreResult> onDone)
        {
            if (BoughtBefore) RemoveAdsOwned?.Invoke();
            onDone?.Invoke(BoughtBefore ? RestoreResult.Restored : RestoreResult.NothingFound);
        }
    }
}
