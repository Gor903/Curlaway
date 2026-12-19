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

        public void BuyRemoveAds() => RemoveAdsOwned?.Invoke();
    }
}
