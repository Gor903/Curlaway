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

        public event Action PlayPressed;
        public event Action LevelsPressed;
        public event Action StylesPressed;
        public event Action SettingsPressed;

        public Button PlayButton => playButton;
        public Button LevelsButton => levelsButton;
        public Button StylesButton => stylesButton;
        public Button SettingsButton => settingsButton;

        void Awake()
        {
            playButton.onClick.AddListener(() => PlayPressed?.Invoke());
            levelsButton.onClick.AddListener(() => LevelsPressed?.Invoke());
            stylesButton.onClick.AddListener(() => StylesPressed?.Invoke());
            settingsButton.onClick.AddListener(() => SettingsPressed?.Invoke());
        }
    }
}
