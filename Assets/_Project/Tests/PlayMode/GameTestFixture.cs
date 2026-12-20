using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Curlaway.Ads;
using Curlaway.App;
using Curlaway.Core;
using Curlaway.Gameplay;
using Curlaway.Save;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Curlaway.Tests.PlayMode
{
    // Boots the real Game scene against a throwaway save and drives it through injected input, never through the controller's tap path.
    public abstract class GameTestFixture : InputTestFixture
    {
        const string GameScene = "Game";
        const string TestSaveFolder = "curlaway-tests";
        const string TestSaveFile = "save.json";
        const float TestTimeScale = 4f;
        const float WaitSeconds = 5f;
        const int MaxTaps = 500;
        const float LongTapSeconds = 60f;
        // Matches startingHints in the shipped Gameplay.asset, for seeded saves that name only the cleared count.
        const int SeededHints = 3;

        protected Touchscreen touch;
        protected AppController app;
        protected GameController controller;
        protected string savePath;
        float savedTimeScale = 1f;
        int savedFrameRate = -1;
        int nextTouchId = 1;
        GameplayConfig tweakedConfig;
        float savedMaxTapSeconds;
        string saveDir;

        public override void TearDown()
        {
            Time.timeScale = savedTimeScale;
            Application.targetFrameRate = savedFrameRate;
            if (tweakedConfig != null) tweakedConfig.maxTapSeconds = savedMaxTapSeconds;
            AppController.SavePathOverride = null;
            AppController.HapticsDriverOverride = null;
            AppController.AdServiceOverride = null;
            AppController.PurchaseServiceOverride = null;
            if (saveDir != null && Directory.Exists(saveDir)) Directory.Delete(saveDir, true);
            Strings.SelectLanguage(Strings.Lang_English);
            base.TearDown();
        }

        // Loads the scene on the Home screen; cleared and hints seed a save first, -1 hints means the shipped default.
        protected IEnumerator Boot(int cleared = 0, int hints = -1, bool withTouchscreen = true)
        {
            savedTimeScale = Time.timeScale;
            savedFrameRate = Application.targetFrameRate;
            Time.timeScale = TestTimeScale;
            saveDir = Path.Combine(Application.temporaryCachePath, TestSaveFolder, Guid.NewGuid().ToString("N"));
            savePath = Path.Combine(saveDir, TestSaveFile);
            AppController.SavePathOverride = savePath;
            // No ads and no store unless a test brings its own, so the older flows see the game as it was.
            AppController.AdServiceOverride ??= new NullAdService();
            AppController.PurchaseServiceOverride ??= new NullPurchaseService();
            if (cleared > 0 || hints >= 0) Seed(cleared, hints);
            if (withTouchscreen) touch = InputSystem.AddDevice<Touchscreen>();

            SceneManager.LoadScene(GameScene);
            yield return null;
            yield return null;
            app = UnityEngine.Object.FindAnyObjectByType<AppController>();
            Assert.IsNotNull(app, "Game scene has no AppController.");
            Assert.IsNotNull(app.Progress, "AppController did not start.");
            controller = app.Game;

            // At 4x time scale a 60 fps cap makes each frame 67 ms of game time, too coarse for the timing checks.
            Application.targetFrameRate = -1;

            // A slow CI frame must not turn a tap into a long press; the shipped asset value is restored in TearDown.
            tweakedConfig = controller.Config;
            savedMaxTapSeconds = tweakedConfig.maxTapSeconds;
            tweakedConfig.maxTapSeconds = LongTapSeconds;
        }

        void Seed(int cleared, int hints)
        {
            var data = new SaveData { version = SaveRules.CurrentVersion, cleared = new bool[cleared], hints = hints >= 0 ? hints : SeededHints };
            for (int i = 0; i < cleared; i++) data.cleared[i] = true;
            Directory.CreateDirectory(saveDir);
            File.WriteAllText(savePath, JsonUtility.ToJson(data));
        }

        protected SaveData ReadSave()
        {
            return new SaveService<SaveData>(savePath, d => SaveRules.Normalise(d, controller.Config.progress, app.Progress.LevelCount)).Data;
        }

        protected IEnumerator Reload()
        {
            // The UI module of the old scene still holds the touchscreen's last state, so the device is replaced with the scene.
            InputSystem.RemoveDevice(touch);
            SceneManager.LoadScene("Game");
            touch = InputSystem.AddDevice<Touchscreen>();
            yield return null;
            yield return null;
            app = UnityEngine.Object.FindAnyObjectByType<AppController>();
            controller = app.Game;
        }

        // Opens a level the way the app does and waits until the gesture input is live again.
        protected IEnumerator OpenLevel(int index)
        {
            Assert.IsTrue(app.OpenLevel(index), "Level " + (index + 1) + " is locked.");
            yield return null;
            var input = controller.GetComponent<GestureInput>();
            input.enabled = false;
            input.enabled = true;
            yield return null;
        }

        protected IEnumerator Tap(Vector2 board)
        {
            Vector2 px = controller.Camera.BoardToScreen(board);
            int id = nextTouchId++;
            BeginTouch(id, px);
            yield return null;
            EndTouch(id, px);
            yield return null;
        }

        // A real touch on the button's centre, so the event system and the raycaster are in the path.
        protected IEnumerator Click(Button button)
        {
            // A screen shown in the previous frame is raycastable only one frame later.
            yield return null;
            var rect = (RectTransform)button.transform;
            Vector2 px = rect.TransformPoint(rect.rect.center);
            int id = nextTouchId++;
            BeginTouch(id, px);
            yield return null;
            EndTouch(id, px);
            yield return null;
        }

        // Same press as a click but through the event system's handler, which still honours interactable.
        protected static void ClickViaEvents(Button button)
        {
            ExecuteEvents.Execute(button.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);
        }

        protected static IEnumerator WaitFor(Func<bool> condition, string what)
        {
            float deadline = Time.realtimeSinceStartup + WaitSeconds;
            while (!condition())
            {
                if (Time.realtimeSinceStartup > deadline) Assert.Fail("Timed out waiting for " + what + ".");
                yield return null;
            }
        }

        protected static Vector2 CenterOfFirstCell(Line line)
        {
            Vec2 c = Vec2.CenterOf(line.Cells[0]);
            return new Vector2(c.X, c.Y);
        }

        protected int FirstBlockedLine()
        {
            foreach (Line line in controller.Session.Board.Lines)
                if (!controller.Session.Board.IsFree(line.Id)) return line.Id;
            return Board.Empty;
        }

        protected int Pick(Vector2 board)
        {
            return TapGeometry.Pick(controller.Session.Board, board, controller.Config);
        }

        protected List<int> LineIds()
        {
            var ids = new List<int>();
            foreach (Line line in controller.Session.Board.Lines) ids.Add(line.Id);
            return ids;
        }

        protected IEnumerator ClearBoardWithBot()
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
        protected IEnumerator RemoveOneFreeLine(Action<int> tapped)
        {
            int id = controller.Session.Board.FreeLines()[0];
            int before = controller.Session.Board.LineCount;
            yield return Tap(CenterOfFirstCell(controller.Session.Board.GetLine(id)));
            yield return WaitFor(() => !controller.View.IsAnimating, "the slide to finish");
            Assert.AreEqual(before - 1, controller.Session.Board.LineCount);
            Assert.IsFalse(controller.Session.Board.HasLine(id));
            tapped(id);
        }
    }
}
