using System;
using Curlaway.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Curlaway.UI
{
    // Toggles and the language cycle (no music toggle in v1: the game has no music yet); it shows the save's values and reports presses, the app changes the data.
    public sealed class SettingsScreen : MonoBehaviour
    {
        [SerializeField] Button soundButton;
        [SerializeField] Text soundLabel;
        [SerializeField] Button hapticsButton;
        [SerializeField] Text hapticsLabel;
        [SerializeField] Button languageButton;
        [SerializeField] Text languageLabel;
        [SerializeField] Button privacyButton;
        [SerializeField] Button creditsButton;
        [SerializeField] Button removeAdsButton;
        [SerializeField] Text removeAdsLabel;
        [SerializeField] Button backButton;

        SaveData data;
        bool canBuy;
        string price = "";

        public event Action SoundPressed;
        public event Action HapticsPressed;
        public event Action LanguagePressed;
        public event Action PrivacyPressed;
        public event Action RemoveAdsPressed;
        public event Action BackPressed;

        public Button SoundButton => soundButton;
        public Button HapticsButton => hapticsButton;
        public Button LanguageButton => languageButton;
        public Button PrivacyButton => privacyButton;
        public Button RemoveAdsButton => removeAdsButton;
        public Text RemoveAdsLabel => removeAdsLabel;
        public Button BackButton => backButton;
        public Text SoundLabel => soundLabel;
        public Text LanguageLabel => languageLabel;

        void Awake()
        {
            soundButton.onClick.AddListener(() => SoundPressed?.Invoke());
            hapticsButton.onClick.AddListener(() => HapticsPressed?.Invoke());
            languageButton.onClick.AddListener(() => LanguagePressed?.Invoke());
            privacyButton.onClick.AddListener(() => PrivacyPressed?.Invoke());
            removeAdsButton.onClick.AddListener(() => RemoveAdsPressed?.Invoke());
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

        // canBuyRemoveAds and its price come from the store; the button hides until the store answers.
        // The privacy button shows only where the ad consent rules call for a way back to the choices.
        public void Show(SaveData current, bool canBuyRemoveAds, string removeAdsPrice, bool privacyOptions)
        {
            data = current;
            privacyButton.gameObject.SetActive(privacyOptions);
            canBuy = canBuyRemoveAds;
            price = removeAdsPrice ?? "";
            Refresh();
        }

        void Refresh()
        {
            if (data == null) return;
            soundLabel.text = Strings.Get(Strings.Key.Sound, OnOff(data.sound));
            hapticsLabel.text = Strings.Get(Strings.Key.Haptics, OnOff(data.haptics));
            languageLabel.text = Strings.Get(Strings.Key.Language, LanguageName(data.language));
            removeAdsButton.gameObject.SetActive(data.adsRemoved || canBuy);
            removeAdsButton.interactable = !data.adsRemoved && canBuy;
            removeAdsLabel.text = data.adsRemoved ? Strings.Get(Strings.Key.AdsRemoved) : Strings.Get(Strings.Key.RemoveAds, price);
        }

        static string OnOff(bool on)
        {
            return Strings.Get(on ? Strings.Key.On : Strings.Key.Off);
        }

        static string LanguageName(string choice)
        {
            if (choice == Strings.Lang_English) return Strings.Get(Strings.Key.LanguageEnglish);
            if (choice == Strings.Lang_Russian) return Strings.Get(Strings.Key.LanguageRussian);
            return Strings.Get(Strings.Key.LanguageSystem);
        }
    }
}
