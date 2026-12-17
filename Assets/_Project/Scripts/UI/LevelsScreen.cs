using System;
using System.Collections.Generic;
using Curlaway.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Curlaway.UI
{
    public enum CellState
    {
        Locked,
        Open,
        Cleared,
    }

    // One chapter at a time as a grid of numbered cells; locked cells cannot be pressed.
    public sealed class LevelsScreen : MonoBehaviour
    {
        [SerializeField] Text chapterLabel;
        [SerializeField] Button prevButton;
        [SerializeField] Button nextButton;
        [SerializeField] Button backButton;
        [SerializeField] RectTransform grid;
        [SerializeField] Button cellTemplate;
        [SerializeField] float openAlpha;

        readonly List<Button> cells = new List<Button>();
        Progress progress;
        int chapter;

        public event Action<int> LevelPressed;
        public event Action BackPressed;

        public int Chapter => chapter;
        public Button PrevButton => prevButton;
        public Button NextButton => nextButton;
        public Button BackButton => backButton;

        void Awake()
        {
            prevButton.onClick.AddListener(() => Show(progress, chapter - 1));
            nextButton.onClick.AddListener(() => Show(progress, chapter + 1));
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

        public void Show(Progress p, int chapterIndex)
        {
            progress = p;
            chapter = Mathf.Clamp(chapterIndex, 0, p.ChapterCount - 1);
            Refresh();
        }

        public Button Cell(int slot)
        {
            return cells[slot];
        }

        public CellState StateOf(int slot)
        {
            int index = progress.IndexOf(chapter, slot);
            if (progress.IsCleared(index)) return CellState.Cleared;
            return progress.IsUnlocked(index) ? CellState.Open : CellState.Locked;
        }

        void Refresh()
        {
            if (progress == null) return;
            chapterLabel.text = Strings.Get(Strings.Key.Chapter, chapter + 1);
            prevButton.interactable = chapter > 0;
            nextButton.interactable = chapter < progress.ChapterCount - 1;

            int size = ChapterSize();
            while (cells.Count < size) cells.Add(NewCell(cells.Count));
            for (int slot = 0; slot < cells.Count; slot++)
            {
                Button cell = cells[slot];
                cell.gameObject.SetActive(slot < size);
                if (slot >= size) continue;
                CellState state = StateOf(slot);
                cell.interactable = state != CellState.Locked;
                Color tinted = cell.targetGraphic.color;
                tinted.a = state == CellState.Cleared ? 1f : openAlpha;
                cell.targetGraphic.color = tinted;
                cell.GetComponentInChildren<Text>().text = (progress.IndexOf(chapter, slot) + 1).ToString();
            }
        }

        int ChapterSize()
        {
            int start = progress.IndexOf(chapter, 0);
            int end = chapter + 1 < progress.ChapterCount ? progress.IndexOf(chapter + 1, 0) : progress.LevelCount;
            return end - start;
        }

        Button NewCell(int slot)
        {
            Button cell = Instantiate(cellTemplate, grid);
            cell.onClick.AddListener(() => LevelPressed?.Invoke(progress.IndexOf(chapter, slot)));
            return cell;
        }
    }
}
