using Curlaway.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Curlaway.Tests.Gameplay
{
    public class GameplayConfigTests
    {
        static GameplayConfig Make()
        {
            var config = ScriptableObject.CreateInstance<GameplayConfig>();
            config.ApplyDefaults();
            return config;
        }

        [Test]
        public void LineWidth_ClampedToRange()
        {
            GameplayConfig config = Make();
            config.lineWidth = 5f;
            Assert.AreEqual(config.lineWidthMax, config.LineWidth);
            config.lineWidth = 0.01f;
            Assert.AreEqual(config.lineWidthMin, config.LineWidth);
            config.lineWidth = 0.3f;
            Assert.AreEqual(0.3f, config.LineWidth, 1e-6f);
        }

        [Test]
        public void Defaults_HitRadiusIs06_Lives3()
        {
            GameplayConfig config = Make();
            Assert.AreEqual(0.6f, config.hitRadius, 1e-6f);
            Assert.AreEqual(3, config.rules.livesPerAttempt);
        }

        [Test]
        public void Defaults_UseMinimalLightPalette()
        {
            GameplayConfig config = Make();
            Assert.AreEqual(new Color32(0xF7, 0xF7, 0xF5, 0xFF), (Color32)config.background);
            Assert.AreEqual(new Color32(0x14, 0x14, 0x14, 0xFF), (Color32)config.arrow);
            Assert.AreEqual(1, config.accents.Length);
        }
    }
}
