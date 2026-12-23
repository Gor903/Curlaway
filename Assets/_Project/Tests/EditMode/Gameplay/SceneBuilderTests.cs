using System.Linq;
using Curlaway.App;
using Curlaway.Audio;
using Curlaway.Core;
using Curlaway.Editor;
using Curlaway.Editor.Styles;
using Curlaway.Gameplay;
using Curlaway.Themes;
using Curlaway.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Curlaway.Tests.Gameplay
{
    public class SceneBuilderTests
    {
        const string GamePath = "Assets/_Project/Scenes/Game.unity";

        [Test]
        public void GameScene_HasControllerWithAllReferences()
        {
            EditorSceneManager.OpenScene(GamePath, OpenSceneMode.Single);
            AssertWired<GameController>();

            Assert.IsNotNull(Object.FindAnyObjectByType<EventSystem>(), "No EventSystem.");
            var canvas = Object.FindAnyObjectByType<Canvas>();
            Assert.AreEqual(RenderMode.ScreenSpaceOverlay, canvas.renderMode);

            var camera = Camera.main;
            Assert.IsTrue(camera.orthographic);
            var catalog = AssetDatabase.LoadAssetAtPath<StyleCatalog>(StyleBuilder.CatalogPath);
            Assert.AreEqual(catalog.styles[0].Background, camera.backgroundColor);
        }

        [Test]
        public void GameScene_AppAndScreensFullyWired()
        {
            EditorSceneManager.OpenScene(GamePath, OpenSceneMode.Single);
            AppController app = AssertWired<AppController>();
            AssertWired<ScreenRouter>();
            HomeScreen home = AssertWired<HomeScreen>();
            LevelsScreen levels = AssertWired<LevelsScreen>();
            ShopScreen shop = AssertWired<ShopScreen>();
            SettingsScreen settings = AssertWired<SettingsScreen>();
            Hud hud = AssertWired<Hud>();
            AssertWired<OnboardingPointer>();
            AssertWired<GameController>();
            StylesScreen styles = AssertWired<StylesScreen>();
            AssertWired<StyleCard>();
            AssertWired<StyleApplier>();
            AssertWired<Backdrop>();
            AssertWired<AudioSourcePool>();

            Assert.IsTrue(home.gameObject.activeSelf, "Home must be the opening screen.");
            Assert.IsFalse(levels.gameObject.activeSelf);
            Assert.IsFalse(shop.gameObject.activeSelf);
            Assert.IsFalse(settings.gameObject.activeSelf);
            Assert.IsFalse(styles.gameObject.activeSelf);
            Assert.IsFalse(hud.gameObject.activeSelf);
            Assert.IsFalse(Object.FindAnyObjectByType<GameController>(FindObjectsInactive.Include).gameObject.activeSelf, "The board world must start hidden.");
            Assert.IsNotNull(app);
        }

        [Test]
        public void GameScene_LocalizedKeys_AreShippedInEveryLanguage()
        {
            EditorSceneManager.OpenScene(GamePath, OpenSceneMode.Single);
            LocalizedText[] texts = Object.FindObjectsByType<LocalizedText>(FindObjectsInactive.Include);
            Assert.Greater(texts.Length, 0, "No localised captions in the scene.");
            foreach (LocalizedText text in texts)
            {
                string key = new SerializedObject(text).FindProperty("key").stringValue;
                Assert.IsTrue(Strings.TryGet(Strings.Lang_English, key, out _), text.name + " key '" + key + "' is missing in en.");
                Assert.IsTrue(Strings.TryGet(Strings.Lang_Russian, key, out _), text.name + " key '" + key + "' is missing in ru.");
            }
        }

        [Test]
        public void EveryUiText_HasStyleTint()
        {
            EditorSceneManager.OpenScene(GamePath, OpenSceneMode.Single);
            Text[] texts = Object.FindObjectsByType<Text>(FindObjectsInactive.Include);
            Assert.Greater(texts.Length, 0, "No UI text in the scene.");
            foreach (Text text in texts)
            {
                if (text.GetComponentInParent<StyleCard>(true) != null) continue;
                Assert.IsNotNull(text.GetComponent<StyleTint>(), text.name + " has no StyleTint, so a style change would not recolour it.");
            }
        }

        // unity/_shared/CROSS-PLATFORM.md section 5: iPhones have no system back, so each screen carries the same arrow.
        [Test]
        public void EveryScreenButHome_HasTheBackArrowTopLeft()
        {
            // 44 pt on a 360 pt wide phone, where the 1080-unit canvas gives 3 units a point.
            const float minTapUnits = 132f;
            EditorSceneManager.OpenScene(GamePath, OpenSceneMode.Single);
            var buttons = new[]
            {
                AssertWired<Hud>().BackButton, AssertWired<LevelsScreen>().BackButton, AssertWired<StylesScreen>().BackButton,
                AssertWired<ShopScreen>().BackButton, AssertWired<SettingsScreen>().BackButton,
            };
            foreach (Button button in buttons)
            {
                string where = button.transform.parent.name;
                Assert.IsInstanceOf<BackArrow>(button.targetGraphic, where);
                Assert.IsTrue(button.targetGraphic.raycastTarget, where);
                Assert.IsNull(button.GetComponentInChildren<Text>(true), where + " still has a word on its back button.");
                var rect = (RectTransform)button.transform;
                Assert.GreaterOrEqual(rect.sizeDelta.x, minTapUnits, where);
                Assert.GreaterOrEqual(rect.sizeDelta.y, minTapUnits, where);
                Assert.AreEqual(0f, rect.anchorMin.x, where);
                Assert.AreEqual(0f, rect.anchorMax.x, where);
                if (where != "TopBar") Assert.Greater(rect.anchorMin.y, 0.9f, where);
            }
        }

        static T AssertWired<T>() where T : Object
        {
            var found = Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);
            Assert.IsNotNull(found, "Game scene has no " + typeof(T).Name + ".");
            var serialized = new SerializedObject(found);
            for (SerializedProperty p = serialized.GetIterator(); p.NextVisible(true);)
            {
                if (p.propertyType != SerializedPropertyType.ObjectReference || p.name == "m_Script") continue;
                Assert.IsNotNull(p.objectReferenceValue, typeof(T).Name + "." + p.name + " is not wired.");
            }
            return found;
        }

        [Test]
        public void BuildScenes_StillOnlyGame()
        {
            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            CollectionAssert.AreEqual(ReleaseSettings.ScenePaths, scenes);
        }
    }
}
