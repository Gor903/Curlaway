using Curlaway.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Curlaway.Tests.Gameplay
{
    public class LineMotionTests
    {
        static GameplayConfig Config()
        {
            var config = ScriptableObject.CreateInstance<GameplayConfig>();
            config.ApplyDefaults();
            return config;
        }

        [Test]
        public void SlideDistance_Accelerates()
        {
            Assert.AreEqual(0f, LineMotion.SlideDistance(0, 4, 30), 1e-5f);
            Assert.AreEqual(4f * 2 + 0.5f * 30 * 4, LineMotion.SlideDistance(2, 4, 30), 1e-4f);
            float first = LineMotion.SlideDistance(1, 4, 30);
            float second = LineMotion.SlideDistance(2, 4, 30) - first;
            Assert.Greater(second, first);
        }

        [Test]
        public void FadeAlpha_1BeforeFadeZone_0AtTravel()
        {
            Assert.AreEqual(1f, LineMotion.FadeAlpha(0, 10, 2), 1e-5f);
            Assert.AreEqual(1f, LineMotion.FadeAlpha(8, 10, 2), 1e-5f);
            Assert.AreEqual(0.5f, LineMotion.FadeAlpha(9, 10, 2), 1e-5f);
            Assert.AreEqual(0f, LineMotion.FadeAlpha(10, 10, 2), 1e-5f);
            Assert.AreEqual(0f, LineMotion.FadeAlpha(12, 10, 2), 1e-5f);
        }

        [Test]
        public void NudgeOffset_ReturnsToZeroAtEnd_PeaksAtNudgeDistance()
        {
            GameplayConfig c = Config();
            Assert.AreEqual(0f, LineMotion.NudgeOffset(0, c), 1e-5f);
            Assert.AreEqual(c.nudgeDistance, LineMotion.NudgeOffset(c.nudgeSeconds, c), 1e-5f);
            Assert.AreEqual(c.nudgeSeconds + c.shakeSeconds, LineMotion.NudgeDuration(c), 1e-5f);
            Assert.AreEqual(0f, LineMotion.NudgeOffset(LineMotion.NudgeDuration(c), c), 1e-5f);
            Assert.AreEqual(0f, LineMotion.NudgeOffset(LineMotion.NudgeDuration(c) + 1, c), 1e-5f);
        }

        [Test]
        public void FlashBlend_RisesThenFalls()
        {
            Assert.AreEqual(0f, LineMotion.FlashBlend(0, 0.4f), 1e-5f);
            Assert.AreEqual(1f, LineMotion.FlashBlend(0.2f, 0.4f), 1e-5f);
            Assert.AreEqual(0f, LineMotion.FlashBlend(0.4f, 0.4f), 1e-5f);
            Assert.AreEqual(0f, LineMotion.FlashBlend(1f, 0.4f), 1e-5f);
        }
    }
}
