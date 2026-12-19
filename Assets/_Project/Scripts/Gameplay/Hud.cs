using System;
using Curlaway.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Curlaway.Gameplay
{
    // The top bar and the win/lose overlays; it shows state and reports button presses, nothing more.
    public sealed class Hud : MonoBehaviour
    {
        [SerializeField] Button backButton;
        [SerializeField] Text levelLabel;
        [SerializeField] Text livesLabel;
        [SerializeField] Button hintButton;
        [SerializeField] Text hintLabel;
        [SerializeField] GameObject winPanel;
        [SerializeField] Text winHintLabel;
        [SerializeField] Button nextButton;
        [SerializeField] GameObject losePanel;
        [SerializeField] Button retryButton;
        [SerializeField] Button reviveButton;
        [SerializeField] Text reviveLabel;

        int shownLevel = -1;
        int shownLives = -1;
        int shownHints = -1;
        bool shownHintAd;
        int shownReviveLives = -1;

        public event Action BackPressed;
        public event Action HintPressed;
        public event Action NextPressed;
        public event Action RetryPressed;
        public event Action RevivePressed;

        public Button BackButton => backButton;
        public Button HintButton => hintButton;
        public Button NextButton => nextButton;
        public Button RetryButton => retryButton;
        public Button ReviveButton => reviveButton;
        public Text HintLabel => hintLabel;
        public Text WinHintLabel => winHintLabel;

        void Awake()
        {
            backButton.onClick.AddListener(() => BackPressed?.Invoke());
            hintButton.onClick.AddListener(() => HintPressed?.Invoke());
            nextButton.onClick.AddListener(() => NextPressed?.Invoke());
            retryButton.onClick.AddListener(() => RetryPressed?.Invoke());
            reviveButton.onClick.AddListener(() => RevivePressed?.Invoke());
        }

        void OnEnable()
        {
            Strings.LanguageChanged += Relabel;
            Relabel();
        }

        void OnDisable()
        {
            Strings.LanguageChanged -= Relabel;
        }

        public void SetLevel(int number)
        {
            if (number == shownLevel) return;
            shownLevel = number;
            levelLabel.text = Strings.Get(Strings.Key.LevelNumber, number);
        }

        public void SetLives(int lives)
        {
            if (lives == shownLives) return;
            shownLives = lives;
            livesLabel.text = Strings.Get(Strings.Key.Lives, lives);
        }

        // With no hints left the button offers a rewarded ad instead, when one is ready.
        public void SetHints(int hints, bool adOffered)
        {
            bool showAd = hints <= 0 && adOffered;
            hintButton.interactable = hints > 0 || showAd;
            if (hints == shownHints && showAd == shownHintAd) return;
            shownHints = hints;
            shownHintAd = showAd;
            hintLabel.text = showAd ? Strings.Get(Strings.Key.HintAd) : Strings.Get(Strings.Key.Hint, hints);
        }

        public void ShowWin(bool visible, bool hintEarned)
        {
            winPanel.SetActive(visible);
            winHintLabel.gameObject.SetActive(visible && hintEarned);
        }

        // reviveLives of 0 hides the extra-life offer.
        public void ShowLose(bool visible, int reviveLives)
        {
            losePanel.SetActive(visible);
            reviveButton.gameObject.SetActive(visible && reviveLives > 0);
            if (reviveLives > 0 && reviveLives != shownReviveLives)
            {
                shownReviveLives = reviveLives;
                reviveLabel.text = Strings.Get(Strings.Key.ReviveAd, reviveLives);
            }
        }

        // Values are shown only once set, so a language change before the first level leaves the labels alone.
        void Relabel()
        {
            int level = shownLevel, lives = shownLives, hints = shownHints, revive = shownReviveLives;
            bool hintAd = shownHintAd;
            shownLevel = shownLives = shownHints = shownReviveLives = -1;
            if (level >= 0) SetLevel(level);
            if (lives >= 0) SetLives(lives);
            if (hints >= 0) SetHints(hints, hintAd);
            if (revive > 0) reviveLabel.text = Strings.Get(Strings.Key.ReviveAd, shownReviveLives = revive);
        }
    }
}
