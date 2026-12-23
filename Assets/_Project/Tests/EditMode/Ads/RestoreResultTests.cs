using Curlaway.Ads;
using NUnit.Framework;

namespace Curlaway.Tests.Ads
{
    // A paying player who is offline must never be told that no purchase exists.
    public class RestoreResultTests
    {
        [TestCase(true, true, RestoreResult.NothingFound)]
        [TestCase(true, false, RestoreResult.Failed)]
        [TestCase(false, true, RestoreResult.Failed)]
        [TestCase(false, false, RestoreResult.Failed)]
        public void AnEmptyAnswer_CountsOnlyWhenTheStoreWasReached(bool productLoaded, bool online, RestoreResult expected)
        {
            Assert.AreEqual(expected, StorePurchaseService.ResultWhenEmpty(productLoaded, online));
        }
    }
}
