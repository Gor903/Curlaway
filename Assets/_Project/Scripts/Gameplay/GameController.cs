using Curlaway.Core;
using UnityEngine;

namespace Curlaway.Gameplay
{
    // Wires session, view, camera, input and HUD together; the rules stay in Core.
    public sealed class GameController : MonoBehaviour
    {
        [SerializeField] GameplayConfig config;
        [SerializeField] TextAsset levels;
        [SerializeField] BoardView view;
        [SerializeField] BoardCamera boardCamera;
        [SerializeField] GestureInput input;
        [SerializeField] Hud hud;

        LevelSet levelSet;
        readonly DoubleTap doubleTap = new DoubleTap();

        public GameSession Session { get; private set; }
        public LevelCursor Cursor { get; private set; }
        public BoardView View => view;
        public BoardCamera Camera => boardCamera;
        public GameplayConfig Config => config;
        public bool IsWinShown { get; private set; }
        public bool IsLoseShown { get; private set; }

        void Start()
        {
            levelSet = JsonUtility.FromJson<LevelSet>(levels.text);
            input.Tapped += OnTapped;
            hud.HintPressed += ShowHint;
            hud.NextPressed += Next;
            hud.RetryPressed += Retry;
            Cursor = new LevelCursor(0, 0);
            StartLevel();
        }

        void OnDestroy()
        {
            if (input != null) input.Tapped -= OnTapped;
        }

        public void Next()
        {
            Cursor = Cursor.Next(levelSet);
            StartLevel();
        }

        public void Retry()
        {
            Session.Restart();
            ShowSession();
        }

        public void ShowHint()
        {
            if (Session.State != SessionState.Playing) return;
            int id = Session.Hint();
            if (id != Board.Empty) view.Hint(id);
        }

        void StartLevel()
        {
            LevelData level = levelSet.chapters[Cursor.Chapter].levels[Cursor.Level];
            Session = new GameSession(level, config.rules);
            ShowSession();
        }

        void ShowSession()
        {
            view.Build(Session.Board);
            boardCamera.Fit(Session.Board.Width, Session.Board.Height);
            hud.SetLevel(Cursor.GlobalNumber(levelSet));
            hud.SetLives(Session.Lives);
            SetOverlays(false, false);
        }

        void SetOverlays(bool win, bool lose)
        {
            IsWinShown = win;
            IsLoseShown = lose;
            hud.ShowWin(win);
            hud.ShowLose(lose);
            input.enabled = !win && !lose;
        }

        void OnTapped(Vector2 px)
        {
            if (Session.State != SessionState.Playing) return;
            Vector2 at = boardCamera.ScreenToBoard(px);
            int id = HitTest.Pick(Session.Board, new Vec2(at.x, at.y), config.hitRadius, config.arcSegments);
            if (id == Board.Empty)
            {
                float slop = config.tapSlopFraction * boardCamera.PixelSize.y;
                if (doubleTap.Register(Time.unscaledTimeAsDouble, px, slop, config.doubleTapSeconds)) boardCamera.ResetView();
                return;
            }

            TapResult result = Session.Tap(id);
            if (result.Outcome == TapOutcome.Removed) view.Remove(id);
            else if (result.Outcome == TapOutcome.Blocked) view.Nudge(id, result.BlockerId);
            hud.SetLives(Session.Lives);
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
