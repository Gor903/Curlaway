using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Purchasing;

namespace Curlaway.Ads
{
    // Google Play or the App Store through Unity IAP 5: fetches the Remove ads product, restores it on launch and grants it on purchase.
    public sealed class StorePurchaseService : IPurchaseService
    {
        // Named explicitly: with no store named, IAP reads Resources/BillingMode.json, and a build without that file
        // silently falls back to the Fake Store (1.1.2 shipped that way).
#if UNITY_IOS
        const string StoreName = AppleAppStore.Name;
#else
        const string StoreName = GooglePlay.Name;
#endif

        const float RestoreTimeoutSeconds = 15f;

        StoreController store;
        Product removeAds;
        Action<RestoreResult> restoreDone;
        int restoreAttempt;

        public event Action RemoveAdsOwned;
        public event Action Changed;

        public bool CanBuy => store != null && removeAds != null && removeAds.availableToPurchase;

        public string RemoveAdsPrice => removeAds?.metadata?.localizedPriceString ?? "";

        public async void Init()
        {
            store = UnityIAPServices.StoreController(StoreName);
            store.OnPurchasePending += OnPurchasePending;
            store.OnProductsFetched += OnProductsFetched;
            store.OnPurchasesFetched += OnPurchasesFetched;
            store.OnPurchasesFetchFailed += _ => FinishRestore(RestoreResult.Failed);
            store.OnStoreDisconnected += _ => Lost();

            try
            {
                await store.Connect();
            }
            catch (Exception)
            {
                // No store on the device, or no connection: the game simply offers no purchase this session.
                Lost();
                return;
            }

            store.FetchProducts(new List<ProductDefinition> { new ProductDefinition(PurchaseIds.RemoveAds, ProductType.NonConsumable) });
        }

        public void BuyRemoveAds()
        {
            if (CanBuy) store.PurchaseProduct(removeAds);
        }

        public void Restore(Action<RestoreResult> onDone)
        {
            // Set first: a restore that works fetches the purchases again, and that fetch is what tells owned from not owned.
            restoreDone = onDone;
            if (store == null)
            {
                FinishRestore(RestoreResult.Failed);
                return;
            }
            GiveUpLater(++restoreAttempt);
            store.RestoreTransactions((ok, _) =>
            {
                if (!ok) FinishRestore(RestoreResult.Failed);
            });
        }

        // IAP refreshes purchases itself when the game regains focus, and that swallows the answer to a restore still running.
        async void GiveUpLater(int attempt)
        {
            await Awaitable.WaitForSecondsAsync(RestoreTimeoutSeconds);
            if (attempt == restoreAttempt) FinishRestore(RestoreResult.Failed);
        }

        // IAP hands over an empty list when Google Play could not be asked, so empty only means "not bought" once the store has clearly answered.
        public static RestoreResult ResultWhenEmpty(bool productLoaded, bool online) =>
            productLoaded && online ? RestoreResult.NothingFound : RestoreResult.Failed;

        // IAP cannot tell an empty answer from a failed one, so Google Play is asked directly. Apple's purchases are left as they are.
        public void CheckRemoveAds(Action<bool> onAnswer)
        {
#if UNITY_ANDROID
            if (Application.internetReachability == NetworkReachability.NotReachable) return;
            PlayOwnershipCheck.Run(PurchaseIds.RemoveAds, onAnswer);
#endif
        }

        // The answer can come from more than one callback; only the first one counts.
        void FinishRestore(RestoreResult result)
        {
            Action<RestoreResult> done = restoreDone;
            restoreDone = null;
            done?.Invoke(result);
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
            bool owned = false;
            foreach (ConfirmedOrder order in orders.ConfirmedOrders) owned |= Contains(order);
            if (owned) Grant();
            else FinishRestore(ResultWhenEmpty(removeAds != null, Application.internetReachability != NetworkReachability.NotReachable));
        }

        void OnPurchasePending(PendingOrder order)
        {
            if (Contains(order)) Grant();
            // Granted before confirming, so a crash in between only means the store asks again next launch.
            store.ConfirmPurchase(order);
        }

        void Grant()
        {
            RemoveAdsOwned?.Invoke();
            FinishRestore(RestoreResult.Restored);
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
            FinishRestore(RestoreResult.Failed);
            Changed?.Invoke();
        }
    }
}
