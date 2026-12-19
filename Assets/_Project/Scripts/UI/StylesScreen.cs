using System;
using System.Collections.Generic;
using Curlaway.Core;
using Curlaway.Gameplay;
using Curlaway.Themes;
using UnityEngine;
using UnityEngine.UI;

namespace Curlaway.UI
{
    // Every style as a card; locked ones show which chapter opens them, or that an ad does. It reports presses, the app changes the style.
    public sealed class StylesScreen : MonoBehaviour
    {
        [SerializeField] RectTransform grid;
        [SerializeField] StyleCard cardTemplate;
        [SerializeField] Button backButton;
        [SerializeField] GameplayConfig config;
        [SerializeField] float lockedAlpha;

        readonly List<StyleCard> cards = new List<StyleCard>();
        StyleCatalog catalog;
        Progress progress;
        int chosen;
        Board sample;
        bool unlockAdOffered;

        public event Action<int> StylePressed;
        public event Action BackPressed;

        public Button BackButton => backButton;

        void Awake()
        {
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

        public void Show(StyleCatalog styles, Progress current, int chosenIndex, Board sampleBoard, bool adOffered)
        {
            catalog = styles;
            progress = current;
            chosen = chosenIndex;
            sample = sampleBoard;
            unlockAdOffered = adOffered;
            Refresh();
        }

        public Button Card(int index)
        {
            return cards[index].Button;
        }

        public bool IsLocked(int index)
        {
            return !progress.IsStyleUnlocked(index);
        }

        public string LockLabel(int index)
        {
            return cards[index].LockText;
        }

        void Refresh()
        {
            if (catalog == null) return;
            while (cards.Count < catalog.Count) cards.Add(NewCard(cards.Count));
            for (int i = 0; i < catalog.Count; i++)
            {
                bool unlocked = progress.IsStyleUnlocked(i);
                string lockKey = unlockAdOffered ? Strings.Key.StyleLockedOrAd : Strings.Key.StyleLocked;
                string lockText = unlocked ? "" : Strings.Get(lockKey, progress.StyleUnlockChapter(i) + 1);
                cards[i].Show(catalog[i], unlocked, unlockAdOffered, i == chosen, lockText, sample, config, lockedAlpha);
            }
        }

        StyleCard NewCard(int index)
        {
            StyleCard card = Instantiate(cardTemplate, grid);
            card.gameObject.SetActive(true);
            card.Button.onClick.AddListener(() => StylePressed?.Invoke(index));
            return card;
        }
    }
}
