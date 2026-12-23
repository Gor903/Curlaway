using System;

namespace Curlaway.Ads
{
    // No store at all: nothing can be bought.
    public sealed class NullPurchaseService : IPurchaseService
    {
        public event Action RemoveAdsOwned
        {
            add { }
            remove { }
        }

        public event Action Changed
        {
            add { }
            remove { }
        }

        public void Init() { }

        public bool CanBuy => false;

        public string RemoveAdsPrice => "";

        public void BuyRemoveAds() { }

        public void Restore(Action<RestoreResult> onDone) => onDone?.Invoke(RestoreResult.Failed);

        public void CheckRemoveAds(Action<bool> onAnswer) { }
    }
}
