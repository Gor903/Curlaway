using System.Collections;
using Curlaway.Core;
using Curlaway.Gameplay;
using Curlaway.Themes;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Curlaway.Tests.PlayMode
{
    // Choosing, locking and saving styles on the real scene, through real touch input.
    public class StylesTests : GameTestFixture
    {
        const int PressTouchId = 900;
        const string MinimalLightBackground = "#F7F7F5";
        const string MinimalDarkBackground = "#0E0E10";
        const string SumieBackground = "#F1EAD9";
        // Chapter 1 is the first 30 levels; clearing the last one unlocks the third style.
        const int LastChapterOneLevel = 29;

        Color CameraBackground => controller.Camera.GetComponent<Camera>().backgroundColor;

        [UnityTest]
        public IEnumerator ChooseStyle_ChangesBackground_PersistsAcrossReload()
        {
            yield return Boot();
            yield return Click(app.Home.StylesButton);
            Assert.AreEqual(StyleAsset.ToColor(MinimalLightBackground), CameraBackground);

            yield return Click(app.StylesScreen.Card(1));

            Assert.AreEqual(StyleAsset.ToColor(MinimalDarkBackground), CameraBackground);
            Assert.AreEqual("MinimalDark", ReadSave().chosenStyle);

            yield return Reload();
            Assert.AreEqual(1, app.StyleIndex);
            Assert.AreEqual("MinimalDark", controller.View.Style.Name);
            Assert.AreEqual(StyleAsset.ToColor(MinimalDarkBackground), CameraBackground);
        }

        [UnityTest]
        public IEnumerator ChooseStyle_SwitchesTheVoice_AndPlaysAPreview()
        {
            yield return Boot();
            Assert.AreSame(StyleTimbres.For("MinimalLight"), app.SoundOutput.Timbre, "The saved style's voice is loaded at start.");
            AudioClip lightTone = app.SoundOutput.Clip(Curlaway.Audio.Sound.Tone);
            int plays = app.SoundOutput.PlayCount;

            yield return Click(app.Home.StylesButton);
            yield return Click(app.StylesScreen.Card(1));

            Assert.AreSame(StyleTimbres.For("MinimalDark"), app.SoundOutput.Timbre);
            Assert.AreEqual(plays + 1, app.SoundOutput.PlayCount, "Choosing a style plays one note of its voice.");
            Assert.AreEqual(Curlaway.Audio.Sound.Tone, app.SoundOutput.LastSound);
            Assert.AreNotSame(lightTone, app.SoundOutput.Clip(Curlaway.Audio.Sound.Tone), "The new voice has its own clips.");
        }

        [UnityTest]
        public IEnumerator LockedStyle_CannotBeChosen()
        {
            yield return Boot();
            yield return Click(app.Home.StylesButton);
            Assert.IsTrue(app.StylesScreen.Card(1).interactable, "Positive control: an open style is pressable.");
            Assert.IsFalse(app.StylesScreen.Card(2).interactable);
            Assert.IsTrue(app.StylesScreen.IsLocked(2));
            Assert.AreEqual(Strings.Get(Strings.Key.StyleLocked, 1), app.StylesScreen.LockLabel(2));

            yield return Click(app.StylesScreen.Card(2));
            ClickViaEvents(app.StylesScreen.Card(2));
            yield return null;

            Assert.AreEqual(0, app.StyleIndex);
            Assert.AreEqual(StyleAsset.ToColor(MinimalLightBackground), CameraBackground);
            Assert.AreEqual("", app.Progress.Data.chosenStyle);
            Assert.IsFalse(app.ChooseStyle(2));
        }

        [UnityTest]
        public IEnumerator ClearingChapter1_UnlocksSumie()
        {
            yield return Boot(cleared: LastChapterOneLevel);
            app.OpenStyles();
            yield return null;
            Assert.IsTrue(app.StylesScreen.IsLocked(2));

            yield return OpenLevel(LastChapterOneLevel);
            yield return ClearBoardWithBot();
            yield return WaitFor(() => controller.IsWinShown, "the win overlay");
            app.OpenStyles();
            yield return null;

            Assert.IsTrue(app.StylesScreen.Card(2).interactable);
            yield return Click(app.StylesScreen.Card(2));
            Assert.AreEqual(StyleAsset.ToColor(SumieBackground), CameraBackground);
            Assert.AreEqual("Sumie", ReadSave().chosenStyle);
        }

        [UnityTest]
        public IEnumerator PressingALine_MarksItUnderTheFinger()
        {
            // A blocked line stays on the board when tapped, so the release must clear the mark by itself.
            yield return Boot(cleared: 1);
            yield return OpenLevel(1);
            int id = FirstBlockedLine();
            Assert.AreNotEqual(Board.Empty, id);
            Vector2 px = controller.Camera.BoardToScreen(CenterOfFirstCell(controller.Session.Board.GetLine(id)));
            Assert.AreEqual(Board.Empty, controller.View.PressedId);

            BeginTouch(PressTouchId, px);
            yield return null;
            Assert.AreEqual(id, controller.View.PressedId);

            EndTouch(PressTouchId, px);
            yield return null;
            Assert.AreEqual(Board.Empty, controller.View.PressedId);
            Assert.IsTrue(controller.View.Shows(id), "The blocked line must still be on the board.");
        }
    }
}
