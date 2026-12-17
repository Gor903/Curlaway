using System;
using UnityEngine;
using UnityEngine.UI;

namespace Curlaway.Gameplay
{
    // The top bar and the win/lose overlays; it shows state and reports button presses, nothing more.
    public sealed class Hud : MonoBehaviour
    {
        const string LevelPrefix = "Level ";
        const string LivesPrefix = "Lives ";

        [SerializeField] Text levelLabel;
        [SerializeField] Text livesLabel;
        [SerializeField] Button hintButton;
        [SerializeField] GameObject winPanel;
        [SerializeField] Button nextButton;
        [SerializeField] GameObject losePanel;
        [SerializeField] Button retryButton;

        int shownLevel = -1;
        int shownLives = -1;

        public event Action HintPressed;
        public event Action NextPressed;
        public event Action RetryPressed;

        public Button HintButton => hintButton;
        public Button NextButton => nextButton;
        public Button RetryButton => retryButton;

        void Awake()
        {
            hintButton.onClick.AddListener(() => HintPressed?.Invoke());
            nextButton.onClick.AddListener(() => NextPressed?.Invoke());
            retryButton.onClick.AddListener(() => RetryPressed?.Invoke());
        }

        public void SetLevel(int number)
        {
            if (number == shownLevel) return;
            shownLevel = number;
            levelLabel.text = LevelPrefix + number;
        }

        public void SetLives(int lives)
        {
            if (lives == shownLives) return;
            shownLives = lives;
            livesLabel.text = LivesPrefix + lives;
        }

        public void ShowWin(bool visible)
        {
            winPanel.SetActive(visible);
        }

        public void ShowLose(bool visible)
        {
            losePanel.SetActive(visible);
        }
    }
}
