using System;
using Curlaway.Core;
using NUnit.Framework;

namespace Curlaway.Tests.Core
{
    public class ToneSynthTests
    {
        const int Rate = 44100;

        static float[] Render(double[] hz, double seconds, double decay, float volume)
        {
            var samples = new float[(int)(seconds * Rate)];
            ToneSynth.Fill(samples, Rate, hz, 0.005, decay, 0.02, volume);
            return samples;
        }

        [Test]
        public void StartsAndEndsSilent()
        {
            float[] s = Render(new[] { 440.0 }, 0.35, 0.12, 0.5f);
            Assert.Less(Math.Abs(s[0]), 1e-4f);
            Assert.Less(Math.Abs(s[s.Length - 1]), 1e-4f);
        }

        [Test]
        public void PeakNeverExceedsVolume()
        {
            float[] s = Render(new[] { 440.0 }, 0.35, 1000.0, 0.35f);
            float peak = 0f;
            foreach (float v in s) peak = Math.Max(peak, Math.Abs(v));
            Assert.LessOrEqual(peak, 0.35f + 1e-5f);
            Assert.Greater(peak, 0.3f);
        }

        [Test]
        public void ZeroCrossingsMatchFrequency()
        {
            var s = new float[Rate / 2];
            ToneSynth.Fill(s, Rate, new[] { 440.0 }, 0.001, 1000.0, 0.001, 0.5f);
            int crossings = 0;
            for (int i = 1; i < s.Length; i++)
                if ((s[i - 1] < 0f) != (s[i] < 0f)) crossings++;
            Assert.AreEqual(440, crossings, 4, "Sign changes over 0.5 s of 440 Hz.");
        }

        [Test]
        public void ChordMixesWithoutClipping()
        {
            float[] s = Render(new[] { 392.0, 494.0, 587.0, 784.0 }, 1.2, 1000.0, 0.3f);
            foreach (float v in s) Assert.LessOrEqual(Math.Abs(v), 0.3f + 1e-5f);
        }

        [Test]
        public void RejectsEmptyFrequencies()
        {
            Assert.Throws<ArgumentException>(() => ToneSynth.Fill(new float[10], Rate, new double[0], 0.01, 0.1, 0.01, 0.5f));
        }

        static readonly Timbre Rich = new Timbre { harmonics = new[] { 1f, 0.6f, 0.4f, 0.3f, 0.2f }, inharmonic = 0.01f, damping = 3f, square = 0.5f, noise = 0.4f, noiseSeconds = 0.01f };

        static float[] RenderWith(Timbre timbre, double[] hz, float volume)
        {
            var samples = new float[(int)(0.35 * Rate)];
            ToneSynth.Fill(samples, Rate, hz, 0.005, 1000.0, 0.02, volume, timbre);
            return samples;
        }

        [Test]
        public void SineTimbreSoundsExactlyLikeTheOldTone()
        {
            var plain = new float[Rate / 4];
            var sine = new float[Rate / 4];
            ToneSynth.Fill(plain, Rate, new[] { 392.0 }, 0.005, 0.12, 0.02, 0.35f);
            ToneSynth.Fill(sine, Rate, new[] { 392.0 }, 0.005, 0.12, 0.02, 0.35f, new Timbre());
            CollectionAssert.AreEqual(plain, sine);
        }

        [Test]
        public void EveryTimbrePeaksAtTheVolume()
        {
            foreach (Timbre t in new[] { new Timbre(), Rich, new Timbre { harmonics = new[] { 1f, 0f, 0f, 0.5f }, damping = 8f, noise = 0.3f } })
            {
                float peak = 0f;
                foreach (float v in RenderWith(t, new[] { 392.0 }, 0.35f)) peak = Math.Max(peak, Math.Abs(v));
                Assert.AreEqual(0.35f, peak, 1e-4f);
            }
        }

        [Test]
        public void RichTimbreChordStaysInsideVolume()
        {
            float[] s = RenderWith(Rich, new[] { 392.0, 494.0, 587.0, 784.0 }, 0.3f);
            foreach (float v in s) Assert.LessOrEqual(Math.Abs(v), 0.3f + 1e-5f);
        }

        [Test]
        public void DifferentTimbresGiveDifferentSoundsAtTheSamePitch()
        {
            float[] sine = RenderWith(new Timbre(), new[] { 392.0 }, 0.35f);
            float[] rich = RenderWith(Rich, new[] { 392.0 }, 0.35f);
            double diff = 0;
            for (int i = 0; i < sine.Length; i++) diff += Math.Abs(sine[i] - rich[i]);
            Assert.Greater(diff / sine.Length, 0.01);
        }

        [Test]
        public void TimbreKeepsThePitch()
        {
            var s = new float[Rate / 2];
            var chip = new Timbre { square = 1f };
            ToneSynth.Fill(s, Rate, new[] { 440.0 }, 0.001, 1000.0, 0.001, 0.5f, chip);
            int crossings = 0;
            for (int i = 1; i < s.Length; i++)
                if ((s[i - 1] < 0f) != (s[i] < 0f)) crossings++;
            Assert.AreEqual(440, crossings, 4);
        }

        [Test]
        public void BitsQuantiseTheOutput()
        {
            float[] s = RenderWith(new Timbre { bits = 3 }, new[] { 392.0 }, 1f);
            var levels = new System.Collections.Generic.HashSet<float>(s);
            Assert.LessOrEqual(levels.Count, 9, "3 bits allow -4/4..4/4.");
        }

        [Test]
        public void NoiseIsTheSameEveryTime()
        {
            CollectionAssert.AreEqual(RenderWith(Rich, new[] { 392.0 }, 0.35f), RenderWith(Rich, new[] { 392.0 }, 0.35f));
        }

        [Test]
        public void ScalesStretchAttackAndDecay()
        {
            float[] quick = RenderWith(new Timbre(), new[] { 392.0 }, 1f);
            var longer = new float[quick.Length];
            ToneSynth.Fill(longer, Rate, new[] { 392.0 }, 0.005, 0.05, 0.02, 1f, new Timbre { decayScale = 4f });
            var plain = new float[quick.Length];
            ToneSynth.Fill(plain, Rate, new[] { 392.0 }, 0.005, 0.05, 0.02, 1f, new Timbre());
            Assert.Greater(Energy(longer, Rate / 5), Energy(plain, Rate / 5) * 2);
        }

        static double Energy(float[] s, int from)
        {
            double e = 0;
            for (int i = from; i < s.Length; i++) e += s[i] * s[i];
            return e;
        }

        [Test]
        public void RejectsSilentTimbreAndBadBits()
        {
            Assert.Throws<ArgumentException>(() => ToneSynth.Fill(new float[10], Rate, new[] { 440.0 }, 0.01, 0.1, 0.01, 0.5f, new Timbre { harmonics = new[] { 0f } }));
            Assert.Throws<ArgumentOutOfRangeException>(() => ToneSynth.Fill(new float[10], Rate, new[] { 440.0 }, 0.01, 0.1, 0.01, 0.5f, new Timbre { bits = 1 }));
            Assert.Throws<ArgumentNullException>(() => ToneSynth.Fill(new float[10], Rate, new[] { 440.0 }, 0.01, 0.1, 0.01, 0.5f, null));
        }
    }
}
