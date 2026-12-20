using System;
using Curlaway.Core;
using Curlaway.Gameplay;
using Curlaway.Themes;
using UnityEngine;
using UnityEngine.UI;

namespace Curlaway.UI
{
    public sealed class HomeScreen : MonoBehaviour
    {
        // The title band above the buttons (which end at 0.58), as anchors of this screen.
        const float LevelBottom = 0.59f;
        const float TitleBottom = 0.63f;
        const float TitleTop = 0.73f;
        const float TextSideInset = 0.05f;
        const int TitleFontSize = 120;
        const int LevelFontSize = 44;
        const float LevelAlpha = 0.6f;

        [SerializeField] Button playButton;
        [SerializeField] Button levelsButton;
        [SerializeField] Button stylesButton;
        [SerializeField] Button settingsButton;
        [SerializeField] Button quitButton;

        HomeDecor decor;
        Text title;
        Text levelLabel;
        int nextLevel = -1;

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
        public HomeDecor Decor => decor;
        public Text Title => title;
        public Text LevelLabel => levelLabel;

        void Awake()
        {
            playButton.onClick.AddListener(() => PlayPressed?.Invoke());
            levelsButton.onClick.AddListener(() => LevelsPressed?.Invoke());
            stylesButton.onClick.AddListener(() => StylesPressed?.Invoke());
            settingsButton.onClick.AddListener(() => SettingsPressed?.Invoke());
            quitButton.onClick.AddListener(() => QuitPressed?.Invoke());
        }

        void OnEnable()
        {
            Strings.LanguageChanged += RefreshLevel;
        }

        void OnDisable()
        {
            Strings.LanguageChanged -= RefreshLevel;
        }

        // The title, level line and decoration are made here on first use, so the scene needs no rebuild for them.
        public void ShowStyle(StyleAsset style, GameplayConfig config)
        {
            EnsureDecor();
            decor.Show(style, config);
            title.color = style.UiText;
            Color muted = style.UiText;
            muted.a = LevelAlpha;
            levelLabel.color = muted;
        }

        public void ShowNextLevel(int index)
        {
            nextLevel = index;
            RefreshLevel();
        }

        void RefreshLevel()
        {
            if (levelLabel == null) return;
            levelLabel.text = nextLevel < 0 ? "" : Strings.Get(Strings.Key.LevelNumber, nextLevel + 1);
        }

        void EnsureDecor()
        {
            if (decor != null) return;
            var holder = new GameObject("Decor", typeof(RectTransform), typeof(CanvasRenderer));
            Stretch((RectTransform)holder.transform, Vector2.zero, Vector2.one);
            holder.transform.SetAsFirstSibling();
            decor = holder.AddComponent<HomeDecor>();

            Font font = UiSkin.LoadFont();
            title = MakeLabel("Title", font, TitleFontSize, TitleBottom, TitleTop);
            title.text = Application.productName;
            levelLabel = MakeLabel("NextLevel", font, LevelFontSize, LevelBottom, TitleBottom);
            RefreshLevel();
        }

        Text MakeLabel(string name, Font font, int size, float bottom, float top)
        {
            var holder = new GameObject(name, typeof(RectTransform));
            Stretch((RectTransform)holder.transform, new Vector2(TextSideInset, bottom), new Vector2(1f - TextSideInset, top));
            var text = holder.AddComponent<Text>();
            if (font != null) text.font = font;
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        void Stretch(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.SetParent(transform, false);
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
