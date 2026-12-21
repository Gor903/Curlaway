using System;
using System.Collections.Generic;
using UnityEngine.Purchasing;

namespace Curlaway.Ads
{
    // Google Play Billing through Unity IAP 5: fetches the Remove ads product, restores it on launch and grants it on purchase.
    public sealed class PlayPurchaseService : IPurchaseService
    {
        StoreController store;
        Product removeAds;

        public event Action RemoveAdsOwned;
        public event Action Changed;

        public bool CanBuy => store != null && removeAds != null && removeAds.availableToPurchase;

        public string RemoveAdsPrice => removeAds?.metadata?.localizedPriceString ?? "";

        public async void Init()
        {
            // Named explicitly: with no store named, IAP reads Resources/BillingMode.json, and a build without that file
            // silently falls back to the Fake Store (1.1.2 shipped that way).
            store = UnityIAPServices.StoreController(GooglePlay.Name);
            store.OnPurchasePending += OnPurchasePending;
            store.OnProductsFetched += OnProductsFetched;
            store.OnPurchasesFetched += OnPurchasesFetched;
            store.OnStoreDisconnected += _ => Lost();

            try
            {
                await store.Connect();
            }
            catch (Exception)
            {
                // No Play Store on the device, or no connection: the game simply offers no purchase this session.
                Lost();
                return;
            }

            store.FetchProducts(new List<ProductDefinition> { new ProductDefinition(PurchaseIds.RemoveAds, ProductType.NonConsumable) });
        }

        public void BuyRemoveAds()
        {
            if (CanBuy) store.PurchaseProduct(removeAds);
        }

        void OnProductsFetched(List<Product> products)
        {
            foreach (Product product in products)
                if (product.definition.id == PurchaseIds.RemoveAds) removeAds = product;
            Changed?.Invoke();
            store.FetchPurchases();
        }

        // Purchases made earlier or on another device come back here, which is how Remove ads survives a reinstall.
        void OnPurchasesFetched(Orders orders)
        {
            foreach (ConfirmedOrder order in orders.ConfirmedOrders)
                if (Contains(order)) RemoveAdsOwned?.Invoke();
        }

        void OnPurchasePending(PendingOrder order)
        {
            if (Contains(order)) RemoveAdsOwned?.Invoke();
            // Granted before confirming, so a crash in between only means the store asks again next launch.
            store.ConfirmPurchase(order);
        }

        static bool Contains(Order order)
        {
            foreach (IPurchasedProductInfo info in order.Info.PurchasedProductInfo)
                if (info.productId == PurchaseIds.RemoveAds) return true;
            return false;
        }

        void Lost()
        {
            removeAds = null;
            Changed?.Invoke();
        }
    }
}
