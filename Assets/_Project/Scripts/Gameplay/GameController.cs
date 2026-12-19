using System;
using Curlaway.Core;
using UnityEngine;

namespace Curlaway.Gameplay
{
    // Wires session, view, camera, input and HUD together; the rules stay in Core and the app decides which level to play.
    public sealed class GameController : MonoBehaviour
    {
        [SerializeField] GameplayConfig config;
        [SerializeField] BoardView view;
        [SerializeField] BoardCamera boardCamera;
        [SerializeField] GestureInput input;
        [SerializeField] Hud hud;
        [SerializeField] OnboardingPointer pointer;

        LevelSet levelSet;
        Progress progress;
        bool hintUsed;
        bool clearRecorded;
        bool advancing;
        bool hintAdOffered;
        bool reviveAdOffered;
        int startLines;
        readonly DoubleTap doubleTap = new DoubleTap();

        public GameSession Session { get; private set; }
        public int LevelIndex { get; private set; }
        public Lesson Lesson { get; private set; }
        public bool HintEarned { get; private set; }
        public BoardView View => view;
        public BoardCamera Camera => boardCamera;
        public GameplayConfig Config => config;
        public OnboardingPointer Pointer => pointer;
        public bool IsWinShown { get; private set; }
        public bool IsLoseShown { get; private set; }

        public event Action ProgressChanged;
        public event Action HomeRequested;
        // Lines removed before this one, lines the level started with, and whether this is the last.
        public event Action<int, int, bool> LineRemoved;
        public event Action LineBlocked;
        // Index of the level just cleared, once per attempt.
        public event Action<int> LevelCleared;
        // The player asked for a rewarded ad; the app shows it and calls GrantAdHints or ReviveFromAd.
        public event Action HintAdRequested;
        public event Action ReviveAdRequested;

        // Runs between Next and the next level with the step that moves on; the app slots an interstitial in here.
        public Action<Action> BeforeNext { get; set; }

        void Awake()
        {
            input.Tapped += OnTapped;
            input.PressChanged += OnPressChanged;
            hud.BackPressed += RequestHome;
            hud.HintPressed += ShowHint;
            hud.NextPressed += Next;
            hud.RetryPressed += Retry;
            hud.RevivePressed += RequestRevive;
        }

        void OnDestroy()
        {
            if (input != null)
            {
                input.Tapped -= OnTapped;
                input.PressChanged -= OnPressChanged;
            }
            if (hud == null) return;
            hud.BackPressed -= RequestHome;
            hud.HintPressed -= ShowHint;
            hud.NextPressed -= Next;
            hud.RetryPressed -= Retry;
            hud.RevivePressed -= RequestRevive;
        }

        // Editor-only test board shown in place of whichever level is opened; set from the Dev menu, never in builds.
        public static LevelData DevLevelOverride { get; set; }

        public void Begin(LevelSet set, Progress current, int index)
        {
            levelSet = set;
            progress = current;
            LevelIndex = index;
            hintUsed = false;
            clearRecorded = false;
            advancing = false;
            HintEarned = false;

            LevelRef at = progress.Locate(index);
            ChapterLevels chapter = levelSet.chapters[at.Chapter];
            Lesson = at.Level < chapter.lessons.Length ? chapter.lessons[at.Level] : Lesson.None;
            Session = new GameSession(DevLevelOverride ?? chapter.levels[at.Level], config.rules);
            ShowSession();
        }

        // A second press while an ad is up must not skip a level.
        public void Next()
        {
            if (advancing) return;
            advancing = true;
            if (BeforeNext != null) BeforeNext(Advance);
            else Advance();
        }

        void Advance()
        {
            if (LevelIndex + 1 < progress.LevelCount) Begin(levelSet, progress, LevelIndex + 1);
            else
            {
                advancing = false;
                HomeRequested?.Invoke();
            }
        }

        public void Retry()
        {
            Session.Restart();
            ShowSession();
        }

        public void ShowHint()
        {
            if (Session.State != SessionState.Playing) return;
            if (progress.Data.hints <= 0)
            {
                if (hintAdOffered) HintAdRequested?.Invoke();
                return;
            }
            int id = Session.Hint();
            if (id == Board.Empty || !progress.TrySpendHint()) return;
            view.Hint(id);
            hintUsed = true;
            RefreshHints();
            RefreshPointer();
            ProgressChanged?.Invoke();
        }

        // The reward for a watched hint ad: the hints are added and the first is shown at once.
        public void GrantAdHints(int count)
        {
            progress.GrantHints(count);
            RefreshHints();
            ProgressChanged?.Invoke();
            ShowHint();
        }

        // The reward for a watched extra-life ad: the lost attempt carries on from the same board.
        public bool ReviveFromAd(int lives)
        {
            if (!Session.Revive(lives)) return false;
            hud.SetLives(Session.Lives);
            SetOverlays(false, false);
            RefreshPointer();
            return true;
        }

        // Which rewarded offers have an ad loaded right now; the buttons follow.
        public void SetAdOffers(bool hint, bool revive)
        {
            hintAdOffered = hint;
            reviveAdOffered = revive;
            if (Session == null) return;
            RefreshHints();
            if (IsLoseShown) hud.ShowLose(true, ReviveLives());
        }

        void RequestRevive()
        {
            if (IsLoseShown && ReviveLives() > 0) ReviveAdRequested?.Invoke();
        }

        int ReviveLives()
        {
            bool offered = reviveAdOffered && Session.Revives < config.ads.revivesPerAttempt;
            return offered ? config.ads.livesPerAd : 0;
        }

        void RefreshHints()
        {
            hud.SetHints(progress.Data.hints, hintAdOffered);
        }

        void RequestHome()
        {
            HomeRequested?.Invoke();
        }

        void ShowSession()
        {
            startLines = Session.Board.LineCount;
            view.Build(Session.Board);
            boardCamera.Fit(Session.Board.Width, Session.Board.Height);
            hud.SetLevel(LevelIndex + 1);
            hud.SetLives(Session.Lives);
            RefreshHints();
            SetOverlays(false, false);
            RefreshPointer();
        }

        void SetOverlays(bool win, bool lose)
        {
            IsWinShown = win;
            IsLoseShown = lose;
            hud.ShowWin(win, HintEarned);
            hud.ShowLose(lose, lose ? ReviveLives() : 0);
            input.enabled = !win && !lose;
        }

        void RefreshPointer()
        {
            if (Lesson == Lesson.None)
            {
                pointer.Hide();
                return;
            }
            PointerTarget target = Onboarding.Target(Lesson, Session, hintUsed || progress.Data.hints == 0);
            pointer.Show(target, Session.Board);
        }

        void OnPressChanged(bool down, Vector2 px)
        {
            bool live = down && Session != null && Session.State == SessionState.Playing;
            view.SetPressed(live ? TapGeometry.Pick(Session.Board, boardCamera.ScreenToBoard(px), config) : Board.Empty);
        }

        void OnTapped(Vector2 px)
        {
            if (Session.State != SessionState.Playing) return;
            Vector2 at = boardCamera.ScreenToBoard(px);
            int id = TapGeometry.Pick(Session.Board, at, config);
            if (id == Board.Empty)
            {
                float slop = config.tapSlopFraction * boardCamera.PixelSize.y;
                if (doubleTap.Register(Time.unscaledTimeAsDouble, px, slop, config.doubleTapSeconds)) boardCamera.ResetView();
                return;
            }

            TapResult result = Session.Tap(id);
            if (result.Outcome == TapOutcome.Removed)
            {
                bool last = Session.Board.IsEmpty;
                view.Remove(id, last);
                LineRemoved?.Invoke(startLines - Session.Board.LineCount - 1, startLines, last);
            }
            else if (result.Outcome == TapOutcome.Blocked)
            {
                view.Nudge(id, result.BlockerId);
                LineBlocked?.Invoke();
            }
            hud.SetLives(Session.Lives);
            if (Session.State == SessionState.Won && !clearRecorded) RecordClear();
            RefreshPointer();
        }

        void RecordClear()
        {
            clearRecorded = true;
            HintEarned = progress.RecordClear(LevelIndex, !Session.LostLifeThisAttempt);
            RefreshHints();
            ProgressChanged?.Invoke();
            LevelCleared?.Invoke(LevelIndex);
        }

        // The overlay waits for the last animation so the win or the final nudge is seen first.
        void Update()
        {
            if (IsWinShown || IsLoseShown || view.IsAnimating) return;
            if (Session.State == SessionState.Won) SetOverlays(true, false);
            else if (Session.State == SessionState.Lost) SetOverlays(false, true);
        }
    }
}
