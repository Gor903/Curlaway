using System;
using System.Collections;
using System.Collections.Generic;
using Curlaway.Core;
using Curlaway.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Curlaway.Tests.PlayMode
{
    // Plays the real Game scene through injected touch and mouse input, never by calling the controller's tap path.
    public class PlayableTests : InputTestFixture
    {
        const string GameScene = "Game";
        const float TestTimeScale = 4f;
        const float WaitSeconds = 5f;
        const int MaxTaps = 500;
        const float LongTapSeconds = 60f;

        Touchscreen touch;
        GameController controller;
        float savedTimeScale = 1f;
        int nextTouchId = 1;
        GameplayConfig tweakedConfig;
        float savedMaxTapSeconds;

        public override void TearDown()
        {
            Time.timeScale = savedTimeScale;
            if (tweakedConfig != null) tweakedConfig.maxTapSeconds = savedMaxTapSeconds;
            base.TearDown();
        }

        IEnumerator Boot(bool withTouchscreen = true)
        {
            savedTimeScale = Time.timeScale;
            Time.timeScale = TestTimeScale;
            if (withTouchscreen) touch = InputSystem.AddDevice<Touchscreen>();
            SceneManager.LoadScene(GameScene);
            yield return null;
            yield return null;
            controller = UnityEngine.Object.FindAnyObjectByType<GameController>();
            Assert.IsNotNull(controller, "Game scene has no GameController.");
            Assert.IsNotNull(controller.Session, "GameController did not start a session.");

            // A slow CI frame must not turn a tap into a long press; the shipped asset value is restored in TearDown.
            tweakedConfig = controller.Config;
            savedMaxTapSeconds = tweakedConfig.maxTapSeconds;
            tweakedConfig.maxTapSeconds = LongTapSeconds;
            var input = controller.GetComponent<GestureInput>();
            input.enabled = false;
            input.enabled = true;
            yield return null;
        }

        IEnumerator Tap(Vector2 board)
        {
            Vector2 px = controller.Camera.BoardToScreen(board);
            int id = nextTouchId++;
            BeginTouch(id, px);
            yield return null;
            EndTouch(id, px);
            yield return null;
        }

        static IEnumerator WaitFor(Func<bool> condition, string what)
        {
            float deadline = Time.realtimeSinceStartup + WaitSeconds;
            while (!condition())
            {
                if (Time.realtimeSinceStartup > deadline) Assert.Fail("Timed out waiting for " + what + ".");
                yield return null;
            }
        }

        static Vector2 CenterOfFirstCell(Line line)
        {
            Vec2 c = Vec2.CenterOf(line.Cells[0]);
            return new Vector2(c.X, c.Y);
        }

        int FirstBlockedLine()
        {
            foreach (Line line in controller.Session.Board.Lines)
                if (!controller.Session.Board.IsFree(line.Id)) return line.Id;
            return Board.Empty;
        }

        int Pick(Vector2 board)
        {
            return HitTest.Pick(controller.Session.Board, new Vec2(board.x, board.y), controller.Config.hitRadius, controller.Config.arcSegments);
        }

        List<int> LineIds()
        {
            var ids = new List<int>();
            foreach (Line line in controller.Session.Board.Lines) ids.Add(line.Id);
            return ids;
        }

        IEnumerator ClearBoardWithBot()
        {
            for (int taps = 0; !controller.Session.Board.IsEmpty; taps++)
            {
                Assert.Less(taps, MaxTaps, "Bot could not clear the board.");
                int id = controller.Session.Board.FreeLines()[0];
                Vector2 at = CenterOfFirstCell(controller.Session.Board.GetLine(id));
                Assert.AreEqual(id, Pick(at), "Bot's tap point does not pick its line.");
                yield return Tap(at);
                Assert.IsFalse(controller.Session.Board.HasLine(id), "Tapped free line " + id + " is still on the board.");
            }
        }

        // Taps one free line through real input and waits for its slide to end.
        IEnumerator RemoveOneFreeLine(Action<int> tapped)
        {
            int id = controller.Session.Board.FreeLines()[0];
            int before = controller.Session.Board.LineCount;
            yield return Tap(CenterOfFirstCell(controller.Session.Board.GetLine(id)));
            yield return WaitFor(() => !controller.View.IsAnimating, "the slide to finish");
            Assert.AreEqual(before - 1, controller.Session.Board.LineCount);
            Assert.IsFalse(controller.Session.Board.HasLine(id));
            tapped(id);
        }

        [UnityTest]
        public IEnumerator Bot_ClearsChapter1Level1_ReachesWon_ShowsWinOverlay()
        {
            yield return Boot();
            Assert.AreEqual(new LevelCursor(0, 0), controller.Cursor);

            yield return ClearBoardWithBot();

            yield return WaitFor(() => controller.IsWinShown, "the win overlay");
            Assert.AreEqual(SessionState.Won, controller.Session.State);
            Assert.AreEqual(controller.Config.rules.livesPerAttempt, controller.Session.Lives);
            Assert.AreEqual(0, controller.View.ActiveCount);
            Assert.IsFalse(controller.IsLoseShown);
        }

        [UnityTest]
        public IEnumerator Win_Next_StartsTheFollowingLevel()
        {
            yield return Boot();
            yield return ClearBoardWithBot();
            yield return WaitFor(() => controller.IsWinShown, "the win overlay");

            UnityEngine.Object.FindAnyObjectByType<Hud>().NextButton.onClick.Invoke();

            Assert.AreEqual(new LevelCursor(0, 1), controller.Cursor);
            Assert.IsFalse(controller.IsWinShown);
            Assert.AreEqual(SessionState.Playing, controller.Session.State);
            Assert.AreEqual(controller.Session.Board.LineCount, controller.View.ActiveCount);
        }

        [UnityTest]
        public IEnumerator BlockedTap_CostsOneLife_BoardUnchanged()
        {
            yield return Boot();
            int blocked = FirstBlockedLine();
            Assert.AreNotEqual(Board.Empty, blocked, "Level 1 has no blocked line to tap.");
            Vector2 at = CenterOfFirstCell(controller.Session.Board.GetLine(blocked));
            Assert.AreEqual(blocked, Pick(at));
            List<int> before = LineIds();

            yield return Tap(at);
            yield return WaitFor(() => !controller.View.IsAnimating, "the nudge to finish");

            Assert.AreEqual(controller.Config.rules.livesPerAttempt - 1, controller.Session.Lives);
            CollectionAssert.AreEqual(before, LineIds());
            Assert.AreEqual(before.Count, controller.View.ActiveCount);
            Assert.AreEqual(SessionState.Playing, controller.Session.State);
        }

        [UnityTest]
        public IEnumerator EmptyTap_CostsNothing()
        {
            yield return Boot();
            Board board = controller.Session.Board;
            Vector2 px = controller.Camera.PixelSize;
            float top = px.y * (1f - controller.Config.topBarFraction);
            var candidates = new List<Vector2>();
            for (int y = 0; y < board.Height; y++)
                for (int x = 0; x < board.Width; x++)
                    if (board.LineAt(new GridPos(x, y)) == Board.Empty) candidates.Add(new Vector2(x + 0.5f, y + 0.5f));
            candidates.AddRange(new[]
            {
                new Vector2(board.Width * 0.5f, -1f),
                new Vector2(-1f, board.Height * 0.5f),
                new Vector2(board.Width + 1f, board.Height * 0.5f),
                new Vector2(board.Width * 0.5f, board.Height + 1f),
            });
            Vector2 empty = default;
            bool found = false;
            foreach (Vector2 candidate in candidates)
            {
                Vector2 s = controller.Camera.BoardToScreen(candidate);
                if (Pick(candidate) != Board.Empty || s.x < 0 || s.x > px.x || s.y < 0 || s.y > top) continue;
                empty = candidate;
                found = true;
                break;
            }
            Assume.That(found, "No on-screen point outside every line's hit radius.");
            List<int> before = LineIds();

            yield return Tap(empty);

            Assert.AreEqual(controller.Config.rules.livesPerAttempt, controller.Session.Lives);
            CollectionAssert.AreEqual(before, LineIds());

            // Input must still be live after the empty tap.
            int freeId = board.FreeLines()[0];
            yield return Tap(CenterOfFirstCell(board.GetLine(freeId)));
            Assert.IsFalse(board.HasLine(freeId), "A real tap after the empty tap did not remove its line.");
        }

        [UnityTest]
        public IEnumerator OutOfLives_ShowsLose_RetryRestoresLives()
        {
            yield return Boot();
            int lineCount = controller.Session.Board.LineCount;
            int removed = Board.Empty;
            yield return RemoveOneFreeLine(id => removed = id);

            int blocked = FirstBlockedLine();
            Assert.AreNotEqual(Board.Empty, blocked);
            Vector2 at = CenterOfFirstCell(controller.Session.Board.GetLine(blocked));

            for (int i = 0; i < controller.Config.rules.livesPerAttempt; i++) yield return Tap(at);

            yield return WaitFor(() => controller.IsLoseShown, "the lose overlay");
            Assert.AreEqual(SessionState.Lost, controller.Session.State);
            Assert.AreEqual(0, controller.Session.Lives);

            UnityEngine.Object.FindAnyObjectByType<Hud>().RetryButton.onClick.Invoke();

            Assert.AreEqual(controller.Config.rules.livesPerAttempt, controller.Session.Lives);
            Assert.AreEqual(lineCount, controller.Session.Board.LineCount);
            Assert.IsTrue(controller.Session.Board.HasLine(removed), "Retry did not bring back the line removed before the loss.");
            Assert.AreEqual(lineCount, controller.View.ActiveCount);
            Assert.IsFalse(controller.IsLoseShown);
        }

        [UnityTest]
        public IEnumerator MouseClick_AlsoTaps()
        {
            yield return Boot(withTouchscreen: false);
            Mouse mouse = InputSystem.AddDevice<Mouse>();
            int id = controller.Session.Board.FreeLines()[0];
            Vector2 px = controller.Camera.BoardToScreen(CenterOfFirstCell(controller.Session.Board.GetLine(id)));
            int before = controller.Session.Board.LineCount;

            Set(mouse.position, px);
            Press(mouse.leftButton);
            yield return null;
            Release(mouse.leftButton);
            yield return null;

            Assert.AreEqual(before - 1, controller.Session.Board.LineCount);
            Assert.IsFalse(controller.Session.Board.HasLine(id));
        }
    }
}
