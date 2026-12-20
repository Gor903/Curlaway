using System;
using UnityEngine;
using UnityEngine.UI;

namespace Curlaway.UI
{
    public sealed class HomeScreen : MonoBehaviour
    {
        [SerializeField] Button playButton;
        [SerializeField] Button levelsButton;
        [SerializeField] Button stylesButton;
        [SerializeField] Button settingsButton;
        [SerializeField] Button quitButton;

        public event Action PlayPressed;
        public event Action LevelsPressed;
        public event Action StylesPressed;
        public event Action SettingsPressed;
        public event Action QuitPressed;

        public Button PlayButton => playButton;
        public Button LevelsButton => levelsButton;
        public Button StylesButton => stylesButton;
        public Button SettingsButton => settingsButton;
        public Button QuitButton => quitButton;

        void Awake()
        {
            playButton.onClick.AddListener(() => PlayPressed?.Invoke());
            levelsButton.onClick.AddListener(() => LevelsPressed?.Invoke());
            stylesButton.onClick.AddListener(() => StylesPressed?.Invoke());
            settingsButton.onClick.AddListener(() => SettingsPressed?.Invoke());
            quitButton.onClick.AddListener(() => QuitPressed?.Invoke());
        }
    }
}
