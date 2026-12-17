using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Curlaway.Tests.PlayMode
{
    public class SceneSmokeTests
    {
        const string GameScene = "Game";

        [UnityTest]
        public IEnumerator GameScene_Loads_WithACamera()
        {
            SceneManager.LoadScene(GameScene);
            yield return null;

            Assert.AreEqual(GameScene, SceneManager.GetActiveScene().name);
            Assert.IsNotNull(Object.FindFirstObjectByType<Camera>(), "Game scene has no camera.");
        }
    }
}
