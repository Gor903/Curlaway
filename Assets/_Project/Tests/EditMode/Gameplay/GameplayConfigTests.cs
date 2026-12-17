using Curlaway.Gameplay;
using NUnit.Framework;
using UnityEditor;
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

        [Test]
        public void Defaults_Progress_3Hints_Cap10_2Styles()
        {
            GameplayConfig config = Make();
            Assert.AreEqual(3, config.progress.startingHints);
            Assert.AreEqual(10, config.progress.hintCap);
            Assert.AreEqual(2, config.progress.stylesAtStart);
        }

        [Test]
        public void ShippedAsset_HasProgressValues()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameplayConfig>("Assets/_Project/Config/Gameplay.asset");
            Assert.AreEqual(3, config.progress.startingHints);
            Assert.AreEqual(10, config.progress.hintCap);
            Assert.AreEqual(2, config.progress.stylesAtStart);
        }

        [Test]
        public void BuiltinFont_HasCyrillic()
        {
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            const string sample = "Ж";
            font.RequestCharactersInTexture(sample);
            Assert.IsTrue(font.HasCharacter(sample[0]), "The built-in font has no Cyrillic glyphs.");
        }
    }
}
