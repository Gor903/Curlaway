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
    }
}
