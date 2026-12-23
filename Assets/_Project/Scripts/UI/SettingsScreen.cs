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
        [SerializeField] Button adChoicesButton;
        [SerializeField] Button backButton;

        SaveData data;

        public event Action SoundPressed;
        public event Action HapticsPressed;
        public event Action LanguagePressed;
        public event Action PrivacyPressed;
        public event Action AdChoicesPressed;
        public event Action BackPressed;

        public Button SoundButton => soundButton;
        public Button HapticsButton => hapticsButton;
        public Button LanguageButton => languageButton;
        public Button PrivacyButton => privacyButton;
        public Button AdChoicesButton => adChoicesButton;
        public Button BackButton => backButton;
        public Text SoundLabel => soundLabel;
        public Text LanguageLabel => languageLabel;

        void Awake()
        {
            soundButton.onClick.AddListener(() => SoundPressed?.Invoke());
            hapticsButton.onClick.AddListener(() => HapticsPressed?.Invoke());
            languageButton.onClick.AddListener(() => LanguagePressed?.Invoke());
            privacyButton.onClick.AddListener(() => PrivacyPressed?.Invoke());
            adChoicesButton.onClick.AddListener(() => AdChoicesPressed?.Invoke());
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

        // Ad choices show only where the consent rules call for a way back to them; the policy link shows everywhere, as Apple asks.
        public void Show(SaveData current, bool privacyOptions)
        {
            data = current;
            adChoicesButton.gameObject.SetActive(privacyOptions);
            Refresh();
        }

        void Refresh()
        {
            if (data == null) return;
            soundLabel.text = Strings.Get(Strings.Key.Sound, OnOff(data.sound));
            hapticsLabel.text = Strings.Get(Strings.Key.Haptics, OnOff(data.haptics));
            languageLabel.text = Strings.Get(Strings.Key.Language, LanguageName(data.language));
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
