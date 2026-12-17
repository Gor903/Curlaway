using System.Linq;
using Curlaway.Editor;
using Curlaway.Gameplay;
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
            var controller = Object.FindAnyObjectByType<GameController>();
            Assert.IsNotNull(controller, "Game scene has no GameController.");

            var serialized = new SerializedObject(controller);
            for (SerializedProperty p = serialized.GetIterator(); p.NextVisible(true);)
            {
                if (p.propertyType != SerializedPropertyType.ObjectReference || p.name == "m_Script") continue;
                Assert.IsNotNull(p.objectReferenceValue, "GameController." + p.name + " is not wired.");
            }

            Assert.IsNotNull(Object.FindAnyObjectByType<EventSystem>(), "No EventSystem.");
            var canvas = Object.FindAnyObjectByType<Canvas>();
            Assert.AreEqual(RenderMode.ScreenSpaceOverlay, canvas.renderMode);

            var camera = Camera.main;
            Assert.IsTrue(camera.orthographic);
            var config = AssetDatabase.LoadAssetAtPath<GameplayConfig>("Assets/_Project/Config/Gameplay.asset");
            Assert.AreEqual(config.background, camera.backgroundColor);
        }

        [Test]
        public void BuildScenes_StillOnlyGame()
        {
            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            CollectionAssert.AreEqual(ReleaseSettings.ScenePaths, scenes);
        }
    }
}
