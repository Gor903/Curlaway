using System.Collections;
using System.Reflection;
using Curlaway.App;
using Curlaway.Core;
using Curlaway.Gameplay;
using Curlaway.Save;
using Curlaway.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Curlaway.Tests.PlayMode
{
    // Walks the menus, the saved progress and the teaching levels through real touch input on the real scene.
    public class ScreenFlowTests : GameTestFixture
    {
        [UnityTest]
        public IEnumerator Play_OpensNextUncleared()
        {
            yield return Boot(cleared: 3);

            yield return Click(app.Home.PlayButton);

            Assert.AreEqual(ScreenId.Game, app.Router.Current);
            Assert.AreEqual(3, controller.LevelIndex);
        }

        [UnityTest]
        public IEnumerator Home_ShowsTitleNextLevelAndALivingKnot()
        {
            yield return Boot(cleared: 3);

            Assert.AreEqual(Application.productName, app.Home.Title.text);
            Assert.AreEqual(Strings.Get(Strings.Key.LevelNumber, 4), app.Home.LevelLabel.text);
            HomeKnot knot = app.Home.Decor.Knot;
            Assert.Greater(knot.Board.LineCount, 0);
            yield return WaitFor(() => knot.SlidingId != Board.Empty, "a line to slide out of the Home knot");

            Strings.SelectLanguage(Strings.Lang_Russian);
            Assert.AreEqual(Strings.Get(Strings.Key.LevelNumber, 4), app.Home.LevelLabel.text);
        }

        [UnityTest]
        public IEnumerator Home_DecorBuildsAVisibleMesh()
        {
            yield return Boot();
            yield return null;

            HomeDecor decor = app.Home.Decor;
            Assert.IsTrue(decor.isActiveAndEnabled, "Decor is not active.");
            Assert.IsNotNull(decor.canvas, "Decor is not under a canvas.");
            Assert.IsFalse(decor.canvasRenderer.cull, "Decor is culled.");
            Rect rect = decor.rectTransform.rect;
            Assert.Greater(rect.width, 0f);
            Assert.Greater(rect.height, 0f);

            var vh = new VertexHelper();
            typeof(HomeDecor).GetMethod("OnPopulateMesh", BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(VertexHelper) }, null)
                .Invoke(decor, new object[] { vh });
            Assert.Greater(vh.currentVertCount, 0, "Decor made no vertices.");
            var vertex = new UIVertex();
            int inside = 0;
            for (int i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref vertex, i);
                if (rect.Contains(new Vector2(vertex.position.x, vertex.position.y)) && vertex.color.a > 0) inside++;
            }
            Assert.Greater(inside, 0, "No decor vertex is on screen with any opacity.");
        }

        [UnityTest]
        public IEnumerator Clear_UnlocksNext_PersistsAcrossReload()
        {
            yield return Boot();
            yield return OpenLevel(0);
            yield return ClearBoardWithBot();
            yield return WaitFor(() => controller.IsWinShown, "the win overlay");

            Assert.IsTrue(ReadSave().cleared[0], "The clear was not saved.");

            yield return Reload();
            Assert.IsTrue(app.Progress.IsCleared(0));
            Assert.IsTrue(app.Progress.IsUnlocked(1));
            yield return Click(app.Home.PlayButton);
            Assert.AreEqual(1, controller.LevelIndex);
        }

        [UnityTest]
        public IEnumerator FlawlessClear_AddsHint_ShowsHintEarned()
        {
            yield return Boot();
            yield return OpenLevel(0);
            int before = app.Progress.Data.hints;
            Assert.AreEqual(3, before);

            yield return ClearBoardWithBot();
            yield return WaitFor(() => controller.IsWinShown, "the win overlay");

            var hud = Object.FindAnyObjectByType<Hud>();
            Assert.AreEqual(before + 1, app.Progress.Data.hints);
            Assert.IsTrue(controller.HintEarned);
            Assert.IsTrue(hud.WinHintLabel.gameObject.activeInHierarchy);
            Assert.AreEqual(Strings.Get(Strings.Key.HintEarned), hud.WinHintLabel.text);
            Assert.AreEqual(before + 1, ReadSave().hints);
        }

        [UnityTest]
        public IEnumerator HintButton_HighlightsFreeLine_Decrements_Saves()
        {
            yield return Boot();
            yield return OpenLevel(0);
            int free = controller.Session.Hint();
            Assert.AreNotEqual(Board.Empty, free);

            yield return Click(Object.FindAnyObjectByType<Hud>().HintButton);

            Assert.IsTrue(controller.View.IsHinting(free), "The free line is not pulsing.");
            Assert.AreEqual(2, app.Progress.Data.hints);
            Assert.AreEqual(2, ReadSave().hints);
        }

        [UnityTest]
        public IEnumerator HintButton_DisabledAtZero()
        {
            yield return Boot(hints: 0);
            yield return OpenLevel(0);
            var hud = Object.FindAnyObjectByType<Hud>();
            Assert.IsFalse(hud.HintButton.interactable);

            ClickViaEvents(hud.HintButton);
            yield return null;

            Assert.AreEqual(0, app.Progress.Data.hints);
            Assert.IsFalse(controller.View.IsHinting(controller.Session.Hint()));
        }

        [UnityTest]
        public IEnumerator LockedLevel_CannotBeOpened()
        {
            yield return Boot();
            yield return Click(app.Home.LevelsButton);
            Assert.AreEqual(ScreenId.Levels, app.Router.Current);
            Assert.AreEqual(CellState.Open, app.LevelsScreen.StateOf(0));
            Assert.AreEqual(CellState.Locked, app.LevelsScreen.StateOf(1));

            // Positive control: the open cell does open its level.
            yield return Click(app.LevelsScreen.Cell(0));
            Assert.AreEqual(ScreenId.Game, app.Router.Current);
            Assert.AreEqual(0, controller.LevelIndex);

            yield return Click(Object.FindAnyObjectByType<Hud>().BackButton);
            Assert.AreEqual(ScreenId.Home, app.Router.Current);
            yield return Click(app.Home.LevelsButton);

            Button locked = app.LevelsScreen.Cell(1);
            Assert.IsFalse(locked.interactable);
            yield return Click(locked);
            ClickViaEvents(locked);
            yield return null;

            Assert.AreEqual(ScreenId.Levels, app.Router.Current);
        }

        [UnityTest]
        public IEnumerator Onboarding_Level2_PointerOnBlockedLine_UntilLifeLost()
        {
            yield return Boot(cleared: 1);
            yield return OpenLevel(1);
            Assert.AreEqual(Lesson.BlockedCostsALife, controller.Lesson);
            int blocked = FirstBlockedLine();
            Assert.AreNotEqual(Board.Empty, blocked);

            OnboardingPointer pointer = controller.Pointer;
            yield return null;
            Assert.IsTrue(pointer.IsVisible);
            Assert.AreEqual(blocked, pointer.Target.LineId);
            Line line = controller.Session.Board.GetLine(blocked);
            Vec2 head = Vec2.CenterOf(line.Cells[line.Length - 1]);
            Vector2 expected = controller.Camera.BoardToScreen(new Vector2(head.X, head.Y));
            Assert.Less(Vector2.Distance(expected, pointer.ScreenPosition), 1f);

            yield return Tap(CenterOfFirstCell(line));
            yield return WaitFor(() => !controller.View.IsAnimating, "the nudge to finish");

            Assert.AreEqual(controller.Config.rules.livesPerAttempt - 1, controller.Session.Lives);
            Assert.AreNotEqual(blocked, pointer.Target.LineId, "The pointer stayed on the blocked line after a life was lost.");
        }

        [UnityTest]
        public IEnumerator Language_Switch_ChangesLabels()
        {
            yield return Boot();
            yield return Click(app.Home.SettingsButton);
            yield return Click(app.Settings.LanguageButton);
            yield return Click(app.Settings.LanguageButton);

            Assert.AreEqual(Strings.Lang_Russian, Strings.CurrentLanguage);
            Strings.TryGet(Strings.Lang_Russian, Strings.Key.Sound, out string sound);
            Strings.TryGet(Strings.Lang_Russian, Strings.Key.On, out string on);
            Assert.AreEqual(string.Format(sound, on), app.Settings.SoundLabel.text);
            Assert.AreEqual(Strings.Lang_Russian, ReadSave().language);

            yield return Click(app.Settings.BackButton);
            Strings.TryGet(Strings.Lang_Russian, Strings.Key.Play, out string play);
            Assert.AreEqual(play, app.Home.PlayButton.GetComponentInChildren<Text>().text);

            yield return Reload();
            Assert.AreEqual(Strings.Lang_Russian, Strings.CurrentLanguage);
            Assert.AreEqual(play, app.Home.PlayButton.GetComponentInChildren<Text>().text);
        }

        [UnityTest]
        public IEnumerator EveryScreen_Opens_BackReturnsHome()
        {
            yield return Boot();
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            Assert.AreEqual(ScreenId.Home, app.Router.Current);

            yield return Click(app.Home.LevelsButton);
            Assert.AreEqual(ScreenId.Levels, app.Router.Current);
            yield return Click(app.LevelsScreen.BackButton);
            Assert.AreEqual(ScreenId.Home, app.Router.Current);

            yield return Click(app.Home.SettingsButton);
            Assert.AreEqual(ScreenId.Settings, app.Router.Current);
            yield return Click(app.Settings.BackButton);
            Assert.AreEqual(ScreenId.Home, app.Router.Current);

            yield return Click(app.Home.StylesButton);
            Assert.AreEqual(ScreenId.Styles, app.Router.Current);
            yield return Click(app.StylesScreen.BackButton);
            Assert.AreEqual(ScreenId.Home, app.Router.Current);

            yield return Click(app.Home.ShopButton);
            Assert.AreEqual(ScreenId.Shop, app.Router.Current);
            yield return Click(app.ShopScreen.BackButton);
            Assert.AreEqual(ScreenId.Home, app.Router.Current);

            yield return Click(app.Home.PlayButton);
            Assert.AreEqual(ScreenId.Game, app.Router.Current);
            yield return Click(Object.FindAnyObjectByType<Hud>().BackButton);
            Assert.AreEqual(ScreenId.Home, app.Router.Current);

            foreach (Button open in new[] { app.Home.LevelsButton, app.Home.StylesButton, app.Home.ShopButton, app.Home.SettingsButton, app.Home.PlayButton })
            {
                yield return Click(open);
                Assert.AreNotEqual(ScreenId.Home, app.Router.Current);
                Press(keyboard.escapeKey);
                yield return null;
                Release(keyboard.escapeKey);
                yield return null;
                Assert.AreEqual(ScreenId.Home, app.Router.Current, "Escape did not return Home.");
            }
        }

        [UnityTest]
        public IEnumerator BackGesture_OnHome_QuitsTheApp()
        {
            yield return Boot();
            int quits = 0;
            app.QuitApp = () => quits++;

            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            Press(keyboard.escapeKey);
            yield return null;
            Release(keyboard.escapeKey);
            yield return null;
            Assert.AreEqual(1, quits);
        }
    }
}
