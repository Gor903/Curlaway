#if UNITY_ANDROID
using System;
using System.Threading;
using UnityEngine;
using UnityEngine.Scripting;

namespace Curlaway.Ads
{
    // Asks Google Play once whether a one-time product is owned, over a short-lived billing connection of its own.
    // Only an OK response counts as an answer: anything else, or any exception, stays silent.
    sealed class PlayOwnershipCheck
    {
        // Called by name from C#, so turning on R8 needs a keep rule for this package.
        const string Api = "com.android.billingclient.api.";
        const string OneTimeProduct = "inapp";
        const int ResponseOk = 0;
        const int NoResponse = -1;

        readonly string productId;
        readonly Action<bool> onAnswer;
        readonly SynchronizationContext mainThread = SynchronizationContext.Current;
        AndroidJavaObject client;
        bool finished;

        PlayOwnershipCheck(string productId, Action<bool> onAnswer)
        {
            this.productId = productId;
            this.onAnswer = onAnswer;
        }

        // Call on the main thread; the answer comes back there too.
        public static void Run(string productId, Action<bool> onAnswer)
        {
            var check = new PlayOwnershipCheck(productId, onAnswer);
            check.Try(check.Connect);
        }

        void Connect()
        {
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            using var pendingClass = new AndroidJavaClass(Api + "PendingPurchasesParams");
            using var pendingBuilder = pendingClass.CallStatic<AndroidJavaObject>("newBuilder");
            pendingBuilder.Call<AndroidJavaObject>("enableOneTimeProducts").Dispose();
            using var pending = pendingBuilder.Call<AndroidJavaObject>("build");

            using var clientClass = new AndroidJavaClass(Api + "BillingClient");
            using var builder = clientClass.CallStatic<AndroidJavaObject>("newBuilder", activity);
            builder.Call<AndroidJavaObject>("setListener", new PurchaseListener()).Dispose();
            builder.Call<AndroidJavaObject>("enablePendingPurchases", pending).Dispose();
            client = builder.Call<AndroidJavaObject>("build");
            client.Call("startConnection", new ConnectionListener(this));
        }

        void OnConnected(int responseCode)
        {
            if (responseCode != ResponseOk)
            {
                Finish(null);
                return;
            }
            using var paramsClass = new AndroidJavaClass(Api + "QueryPurchasesParams");
            using var paramsBuilder = paramsClass.CallStatic<AndroidJavaObject>("newBuilder");
            paramsBuilder.Call<AndroidJavaObject>("setProductType", OneTimeProduct).Dispose();
            using var query = paramsBuilder.Call<AndroidJavaObject>("build");
            client.Call("queryPurchasesAsync", query, new QueryListener(this));
        }

        // Listed in any state counts as owned, so a payment still pending is never mistaken for a refund.
        bool Lists(AndroidJavaObject purchases)
        {
            int count = purchases.Call<int>("size");
            for (int i = 0; i < count; i++)
            {
                using var purchase = purchases.Call<AndroidJavaObject>("get", i);
                using var products = purchase.Call<AndroidJavaObject>("getProducts");
                int productCount = products.Call<int>("size");
                for (int j = 0; j < productCount; j++)
                    if (products.Call<string>("get", j) == productId) return true;
            }
            return false;
        }

        // Google Play calls back on its own threads, where an escaped exception would crash the game.
        void Try(Action step)
        {
            try
            {
                step();
            }
            catch (Exception)
            {
                Finish(null);
            }
        }

        void Finish(bool? listed)
        {
            mainThread.Post(_ =>
            {
                if (finished) return;
                finished = true;
                if (client != null)
                {
                    client.Call("endConnection");
                    client.Dispose();
                }
                if (listed.HasValue) onAnswer?.Invoke(listed.Value);
            }, null);
        }

        // A missing result must not read as 0, which means OK.
        static int CodeOf(AndroidJavaObject billingResult) => billingResult?.Call<int>("getResponseCode") ?? NoResponse;

        sealed class ConnectionListener : AndroidJavaProxy
        {
            readonly PlayOwnershipCheck check;

            public ConnectionListener(PlayOwnershipCheck check) : base(Api + "BillingClientStateListener")
            {
                this.check = check;
            }

            [Preserve]
            public void onBillingSetupFinished(AndroidJavaObject billingResult) =>
                check.Try(() => check.OnConnected(CodeOf(billingResult)));

            [Preserve]
            public void onBillingServiceDisconnected() => check.Finish(null);
        }

        sealed class QueryListener : AndroidJavaProxy
        {
            readonly PlayOwnershipCheck check;

            public QueryListener(PlayOwnershipCheck check) : base(Api + "PurchasesResponseListener")
            {
                this.check = check;
            }

            [Preserve]
            public void onQueryPurchasesResponse(AndroidJavaObject billingResult, AndroidJavaObject purchases) =>
                check.Try(() => check.Finish(CodeOf(billingResult) == ResponseOk && purchases != null
                    ? check.Lists(purchases)
                    : (bool?)null));
        }

        // Required by the builder. Purchases themselves are handled by IAP's own connection.
        sealed class PurchaseListener : AndroidJavaProxy
        {
            public PurchaseListener() : base(Api + "PurchasesUpdatedListener") { }

            [Preserve]
            public void onPurchasesUpdated(AndroidJavaObject billingResult, AndroidJavaObject purchases) { }
        }
    }
}
#endif
