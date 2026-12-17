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

        int shownLevel = -1;
        int shownLives = -1;
        int shownHints = -1;

        public event Action BackPressed;
        public event Action HintPressed;
        public event Action NextPressed;
        public event Action RetryPressed;

        public Button BackButton => backButton;
        public Button HintButton => hintButton;
        public Button NextButton => nextButton;
        public Button RetryButton => retryButton;
        public Text WinHintLabel => winHintLabel;

        void Awake()
        {
            backButton.onClick.AddListener(() => BackPressed?.Invoke());
            hintButton.onClick.AddListener(() => HintPressed?.Invoke());
            nextButton.onClick.AddListener(() => NextPressed?.Invoke());
            retryButton.onClick.AddListener(() => RetryPressed?.Invoke());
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

        public void SetHints(int hints)
        {
            hintButton.interactable = hints > 0;
            if (hints == shownHints) return;
            shownHints = hints;
            hintLabel.text = Strings.Get(Strings.Key.Hint, hints);
        }

        public void ShowWin(bool visible, bool hintEarned)
        {
            winPanel.SetActive(visible);
            winHintLabel.gameObject.SetActive(visible && hintEarned);
        }

        public void ShowLose(bool visible)
        {
            losePanel.SetActive(visible);
        }

        // Values are shown only once set, so a language change before the first level leaves the labels alone.
        void Relabel()
        {
            int level = shownLevel, lives = shownLives, hints = shownHints;
            shownLevel = shownLives = shownHints = -1;
            if (level >= 0) SetLevel(level);
            if (lives >= 0) SetLives(lives);
            if (hints >= 0) SetHints(hints);
        }
    }
}
