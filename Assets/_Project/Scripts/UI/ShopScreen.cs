using System;
using Curlaway.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Curlaway.UI
{
    // Remove ads and Restore purchases, the same on both stores; it shows what the store and the save say and reports presses.
    public sealed class ShopScreen : MonoBehaviour
    {
        [SerializeField] Button buyButton;
        [SerializeField] Text buyLabel;
        [SerializeField] GameObject statusBox;
        [SerializeField] Text statusLabel;
        [SerializeField] Button restoreButton;
        [SerializeField] Text messageLabel;
        [SerializeField] Button backButton;

        bool owned;
        bool canBuy;
        string price = "";
        string messageKey;

        public event Action BuyPressed;
        public event Action RestorePressed;
        public event Action BackPressed;

        public Button BuyButton => buyButton;
        public Text BuyLabel => buyLabel;
        public GameObject StatusBox => statusBox;
        public Text StatusLabel => statusLabel;
        public Button RestoreButton => restoreButton;
        public Text MessageLabel => messageLabel;
        public Button BackButton => backButton;

        void Awake()
        {
            buyButton.onClick.AddListener(() => BuyPressed?.Invoke());
            restoreButton.onClick.AddListener(() => RestorePressed?.Invoke());
            backButton.onClick.AddListener(() => BackPressed?.Invoke());
        }

        void OnEnable()
        {
            Strings.LanguageChanged += Refresh;
        }

        void OnDisable()
        {
            Strings.LanguageChanged -= Refresh;
        }

        // The price is the store's own text; until it arrives there is nothing to press.
        public void Show(bool adsRemoved, bool canBuyRemoveAds, string removeAdsPrice)
        {
            owned = adsRemoved;
            canBuy = canBuyRemoveAds;
            price = removeAdsPrice ?? "";
            Refresh();
        }

        // The answer to the last Restore press; null clears it.
        public void ShowMessage(string key)
        {
            messageKey = key;
            Refresh();
        }

        void Refresh()
        {
            bool offer = !owned && canBuy;
            buyButton.gameObject.SetActive(offer);
            buyLabel.text = price;
            statusBox.SetActive(!offer);
            statusLabel.text = Strings.Get(owned ? Strings.Key.AdsRemoved : Strings.Key.ShopUnavailable);
            restoreButton.gameObject.SetActive(!owned);
            messageLabel.text = owned || messageKey == null ? "" : Strings.Get(messageKey);
        }
    }
}
