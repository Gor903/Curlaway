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
        public void ClampLineWidth_ClampsToRange()
        {
            GameplayConfig config = Make();
            Assert.AreEqual(config.lineWidthMax, config.ClampLineWidth(5f));
            Assert.AreEqual(config.lineWidthMin, config.ClampLineWidth(0.01f));
            Assert.AreEqual(0.075f, config.ClampLineWidth(0.075f), 1e-6f);
        }

        [Test]
        public void Defaults_HitRadiusIs06_Lives3()
        {
            GameplayConfig config = Make();
            Assert.AreEqual(0.6f, config.hitRadius, 1e-6f);
            Assert.AreEqual(3, config.rules.livesPerAttempt);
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
        public void ShippedAsset_HasOutlineBlinkAndSampleValues()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameplayConfig>("Assets/_Project/Config/Gameplay.asset");
            Assert.AreEqual(0.03f, config.arrowOutlineWidth, 1e-6f);
            Assert.AreEqual(2, config.flashCycles);
            Assert.AreEqual(0.3f, config.flashMinAlpha, 1e-6f);
            Assert.AreEqual(1.3f, config.flashWidthScale, 1e-6f);
            Assert.AreEqual(3, config.styleSampleLevel);
        }

        [Test]
        public void ShippedAsset_LastSlideSlowdownIs2()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameplayConfig>("Assets/_Project/Config/Gameplay.asset");
            Assert.AreEqual(2f, config.lastSlideSlowdown, 1e-6f);
        }

        [Test]
        public void Defaults_TargetFrameRateIs60()
        {
            Assert.AreEqual(60, Make().targetFrameRate);
        }

        // Without an explicit target Unity's Android default is 30, and Samsung's 30 Hz game lock leaves no headroom.
        [Test]
        public void ShippedAsset_TargetFrameRateIs60()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameplayConfig>("Assets/_Project/Config/Gameplay.asset");
            Assert.AreEqual(60, config.targetFrameRate);
        }

        // The ad pacing promised to the player: nothing before level 10, then at most one interstitial every 4 levels and 3 minutes.
        [Test]
        public void ShippedAsset_HasGentleAdPacing()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameplayConfig>("Assets/_Project/Config/Gameplay.asset");
            Assert.AreEqual(10, config.ads.interstitialAfterLevel);
            Assert.AreEqual(4, config.ads.levelsBetweenInterstitials);
            Assert.AreEqual(180f, config.ads.secondsBetweenAds, 1e-6f);
            Assert.AreEqual(2, config.ads.hintsPerAd);
            Assert.AreEqual(1, config.ads.livesPerAd);
            Assert.AreEqual(1, config.ads.revivesPerAttempt);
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
