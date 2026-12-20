using System;
using System.Collections;
using System.IO;
using Curlaway.App;
using Curlaway.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Curlaway.Tests.PlayMode
{
    // Isolated input state, because the scene's UI module enables the shared default actions and would leak them into later fixtures.
    public class SceneSmokeTests : InputTestFixture
    {
        const string GameScene = "Game";

        string saveDir;

        public override void Setup()
        {
            base.Setup();
            saveDir = Path.Combine(Application.temporaryCachePath, "curlaway-tests", Guid.NewGuid().ToString("N"));
            AppController.SavePathOverride = Path.Combine(saveDir, "save.json");
        }

        public override void TearDown()
        {
            AppController.SavePathOverride = null;
            if (Directory.Exists(saveDir)) Directory.Delete(saveDir, true);
            Strings.SelectLanguage(Strings.Lang_English);
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator GameScene_Loads_WithACamera()
        {
            SceneManager.LoadScene(GameScene);
            yield return null;

            Assert.AreEqual(GameScene, SceneManager.GetActiveScene().name);
            Assert.IsNotNull(UnityEngine.Object.FindFirstObjectByType<Camera>(), "Game scene has no camera.");
        }

        [UnityTest]
        public IEnumerator GameScene_SetsTargetFrameRate_WithoutVSync()
        {
            int savedRate = Application.targetFrameRate;
            int savedVSync = QualitySettings.vSyncCount;
            Application.targetFrameRate = -1;
            QualitySettings.vSyncCount = 1;
            try
            {
                SceneManager.LoadScene(GameScene);
                yield return null;
                yield return null;

                Assert.AreEqual(60, Application.targetFrameRate);
                Assert.AreEqual(0, QualitySettings.vSyncCount);
            }
            finally
            {
                Application.targetFrameRate = savedRate;
                QualitySettings.vSyncCount = savedVSync;
            }
        }
    }
}
