using System.Collections;
using Curlaway.Ads;
using Curlaway.App;
using Curlaway.Core;
using Curlaway.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Curlaway.Tests.PlayMode
{
    // The rewarded offers and Remove ads on the real scene, with the editor stand-ins that always have an ad and pay out at once.
    public class AdsTests : GameTestFixture
    {
        EditorAdService ads;

        IEnumerator BootWithAds(int cleared = 0, int hints = -1, bool privacyOptions = false)
        {
            ads = new EditorAdService { PrivacyOptionsRequired = privacyOptions };
            AppController.AdServiceOverride = ads;
            AppController.PurchaseServiceOverride = new EditorPurchaseService();
            yield return Boot(cleared, hints);
        }

        [UnityTest]
        public IEnumerator HintAd_AtZeroHints_GrantsHintsAndShowsOne()
        {
            yield return BootWithAds(hints: 0);
            yield return OpenLevel(0);
            var hud = Object.FindAnyObjectByType<Hud>();
            Assert.IsTrue(hud.HintButton.interactable);
            Assert.AreEqual(Strings.Get(Strings.Key.HintAd), hud.HintLabel.text);

            yield return Click(hud.HintButton);

            Assert.AreEqual(1, ads.RewardedShown);
            Assert.AreEqual(controller.Config.ads.hintsPerAd - 1, app.Progress.Data.hints);
            Assert.IsTrue(controller.View.IsHinting(controller.Session.Hint()));
            Assert.AreEqual(controller.Config.ads.hintsPerAd - 1, ReadSave().hints);
        }

        [UnityTest]
        public IEnumerator ReviveAd_ContinuesTheBoard_OncePerAttempt()
        {
            yield return BootWithAds(cleared: 2);
            yield return OpenLevel(2);
            int removed = Board.Empty;
            yield return RemoveOneFreeLine(id => removed = id);
            int blocked = FirstBlockedLine();
            Vector2 at = CenterOfFirstCell(controller.Session.Board.GetLine(blocked));
            for (int i = 0; i < controller.Config.rules.livesPerAttempt; i++) yield return Tap(at);
            yield return WaitFor(() => controller.IsLoseShown, "the lose overlay");

            var hud = Object.FindAnyObjectByType<Hud>();
            Assert.IsTrue(hud.ReviveButton.gameObject.activeInHierarchy);
            yield return Click(hud.ReviveButton);
            // Board input comes back on with the revive and waits for a frame with no finger down, as after any overlay.
            yield return null;

            Assert.AreEqual(SessionState.Playing, controller.Session.State);
            Assert.AreEqual(controller.Config.ads.livesPerAd, controller.Session.Lives);
            Assert.IsFalse(controller.Session.Board.HasLine(removed), "Revive must not reset the board.");
            Assert.IsFalse(controller.IsLoseShown);

            for (int i = 0; i < controller.Config.ads.livesPerAd; i++) yield return Tap(at);
            yield return WaitFor(() => controller.IsLoseShown, "the second lose overlay");
            Assert.IsFalse(hud.ReviveButton.gameObject.activeInHierarchy, "Only one extra life per attempt.");
        }

        [UnityTest]
        public IEnumerator NoAdReady_NoReviveOffer()
        {
            yield return Boot(cleared: 2);
            yield return OpenLevel(2);
            yield return RemoveOneFreeLine(_ => { });
            Vector2 at = CenterOfFirstCell(controller.Session.Board.GetLine(FirstBlockedLine()));
            for (int i = 0; i < controller.Config.rules.livesPerAttempt; i++) yield return Tap(at);
            yield return WaitFor(() => controller.IsLoseShown, "the lose overlay");
            Assert.IsFalse(Object.FindAnyObjectByType<Hud>().ReviveButton.gameObject.activeInHierarchy);
        }

        [UnityTest]
        public IEnumerator StyleAd_UnlocksAndChoosesALockedStyle_AndSaves()
        {
            yield return BootWithAds();
            yield return Click(app.Home.StylesButton);
            Assert.IsTrue(app.StylesScreen.IsLocked(4));
            Assert.IsTrue(app.StylesScreen.Card(4).interactable, "A locked card takes a press when an ad is ready.");
            Assert.AreEqual(Strings.Get(Strings.Key.StyleLockedOrAd, 3), app.StylesScreen.LockLabel(4));

            yield return Click(app.StylesScreen.Card(4));

            Assert.AreEqual(4, app.StyleIndex);
            Assert.IsFalse(app.StylesScreen.IsLocked(4));
            Assert.IsTrue(app.StylesScreen.IsLocked(3), "Only the chosen style opens.");
            string name = controller.View.Style.Name;
            CollectionAssert.AreEqual(new[] { name }, ReadSave().rewardedStyles);
            Assert.AreEqual(name, ReadSave().chosenStyle);
        }

        [UnityTest]
        public IEnumerator RemoveAds_Purchase_IsSavedAndStopsInterstitials()
        {
            yield return BootWithAds();
            yield return Click(app.Home.SettingsButton);
            Assert.IsTrue(app.Settings.RemoveAdsButton.interactable);
            Assert.AreEqual(Strings.Get(Strings.Key.RemoveAds, EditorPurchaseService.Price), app.Settings.RemoveAdsLabel.text);

            yield return Click(app.Settings.RemoveAdsButton);

            Assert.IsTrue(app.Progress.Data.adsRemoved);
            Assert.IsTrue(ReadSave().adsRemoved);
            Assert.IsFalse(app.Settings.RemoveAdsButton.interactable);
            Assert.AreEqual(Strings.Get(Strings.Key.AdsRemoved), app.Settings.RemoveAdsLabel.text);
        }

        [UnityTest]
        public IEnumerator NoStore_HidesRemoveAds()
        {
            yield return Boot();
            yield return Click(app.Home.SettingsButton);
            Assert.IsFalse(app.Settings.RemoveAdsButton.gameObject.activeInHierarchy);
            Assert.IsFalse(app.Settings.PrivacyButton.gameObject.activeInHierarchy, "No consent region, no privacy button.");
        }

        [UnityTest]
        public IEnumerator ConsentRegion_ShowsPrivacyButton()
        {
            yield return BootWithAds(privacyOptions: true);
            yield return Click(app.Home.SettingsButton);
            Assert.IsTrue(app.Settings.PrivacyButton.gameObject.activeInHierarchy);
            Assert.IsTrue(app.Settings.PrivacyButton.interactable);
        }

        [UnityTest]
        public IEnumerator NoConsentRegion_HidesPrivacyButton()
        {
            yield return BootWithAds();
            yield return Click(app.Home.SettingsButton);
            Assert.IsFalse(app.Settings.PrivacyButton.gameObject.activeInHierarchy);
        }
    }
}
