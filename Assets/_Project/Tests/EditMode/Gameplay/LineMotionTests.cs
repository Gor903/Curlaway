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
        public void SlideDuration_ReachesTravel()
        {
            float t = LineMotion.SlideDuration(12f, 4f, 30f);
            Assert.AreEqual(12f, LineMotion.SlideDistance(t, 4f, 30f), 1e-3f);
            Assert.AreEqual(0f, LineMotion.SlideDuration(0f, 4f, 30f));
        }

        [Test]
        public void SlideDurationFor_LastLine_IsSlowdownTimesLonger()
        {
            GameplayConfig c = Config();
            float normal = LineMotion.SlideDurationFor(12f, c, false);
            Assert.AreEqual(LineMotion.SlideDuration(12f, c.slideSpeed, c.slideAcceleration), normal, 1e-6f);
            Assert.AreEqual(normal * c.lastSlideSlowdown, LineMotion.SlideDurationFor(12f, c, true), 1e-5f);
            Assert.AreEqual(0f, LineMotion.SlideDurationFor(0f, c, true));
        }

        [Test]
        public void SlideDuration_NoAcceleration_IsTravelOverSpeed()
        {
            Assert.AreEqual(3f, LineMotion.SlideDuration(12f, 4f, 0f), 1e-5f);
        }

        [Test]
        public void EasedSlide_LinearHalfway_IsHalfTravel_ClampsOvershoot()
        {
            AnimationCurve linear = AnimationCurve.Linear(0f, 0f, 1f, 1f);
            Assert.AreEqual(5f, LineMotion.EasedSlide(1f, 2f, 10f, linear), 1e-4f);
            Assert.AreEqual(0f, LineMotion.EasedSlide(-1f, 2f, 10f, linear), 1e-4f);
            Assert.AreEqual(10f, LineMotion.EasedSlide(2f, 2f, 10f, linear), 1e-4f);
            Assert.AreEqual(10f, LineMotion.EasedSlide(5f, 2f, 10f, linear), 1e-4f);
            Assert.AreEqual(10f, LineMotion.EasedSlide(0.5f, 0f, 10f, linear), 1e-4f);
            var overshoot = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.5f, 2f), new Keyframe(1f, 1f));
            Assert.AreEqual(10f, LineMotion.EasedSlide(1f, 2f, 10f, overshoot), 1e-3f);
        }

        [Test]
        public void Blink_ZeroAtEnds_PeaksOncePerCycle_StaysInUnitRange()
        {
            Assert.AreEqual(0f, LineMotion.Blink(0f, 0.4f, 2), 1e-5f);
            Assert.AreEqual(0f, LineMotion.Blink(0.4f, 0.4f, 2), 1e-5f);
            Assert.AreEqual(0f, LineMotion.Blink(1f, 0.4f, 2), 1e-5f);
            Assert.AreEqual(0f, LineMotion.Blink(0.1f, 0.4f, 0), 1e-5f);
            Assert.AreEqual(1f, LineMotion.Blink(0.1f, 0.4f, 2), 1e-5f);
            Assert.AreEqual(1f, LineMotion.Blink(0.3f, 0.4f, 2), 1e-5f);
            Assert.AreEqual(0f, LineMotion.Blink(0.2f, 0.4f, 2), 1e-5f);
            for (int i = 1; i < 40; i++)
            {
                float b = LineMotion.Blink(i * 0.01f, 0.4f, 2);
                Assert.GreaterOrEqual(b, 0f);
                Assert.LessOrEqual(b, 1f);
            }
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
