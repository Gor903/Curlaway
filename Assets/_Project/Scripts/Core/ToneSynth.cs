using System;

namespace Curlaway.Core
{
    // Fills a mono buffer with a plucked tone or chord; engine-free so the sound is testable without audio hardware.
    public static class ToneSynth
    {
        const int MinBits = 2;
        const int MaxBits = 16;
        const uint NoiseSeed = 0x9E3779B9u;

        public static void Fill(float[] samples, int sampleRate, double[] hz, double attackSeconds, double decaySeconds, double releaseSeconds, float volume)
        {
            Fill(samples, sampleRate, hz, attackSeconds, decaySeconds, releaseSeconds, volume, Timbre.Sine);
        }

        // The result peaks at exactly +-volume, whatever the timbre or the chord.
        public static void Fill(float[] samples, int sampleRate, double[] hz, double attackSeconds, double decaySeconds, double releaseSeconds, float volume, Timbre timbre)
        {
            if (samples == null) throw new ArgumentNullException(nameof(samples));
            if (hz == null || hz.Length == 0) throw new ArgumentException("A tone needs at least one frequency.", nameof(hz));
            if (sampleRate <= 0) throw new ArgumentOutOfRangeException(nameof(sampleRate));
            if (timbre == null) throw new ArgumentNullException(nameof(timbre));
            float[] partials = timbre.harmonics != null && timbre.harmonics.Length > 0 ? timbre.harmonics : Timbre.Sine.harmonics;
            if (timbre.bits != 0 && (timbre.bits < MinBits || timbre.bits > MaxBits)) throw new ArgumentOutOfRangeException(nameof(timbre), "bits must be 0 or 2-16.");

            double weight = 0;
            for (int p = 0; p < partials.Length; p++) weight += Math.Abs(partials[p]);
            if (weight <= 0) throw new ArgumentException("A timbre needs at least one non-zero harmonic.", nameof(timbre));

            double noiseShare = Clamp01(timbre.noise);
            double square = Clamp01(timbre.square);
            double attack = attackSeconds * Math.Max(0, timbre.attackScale);
            double decay = decaySeconds * (timbre.decayScale > 0 ? timbre.decayScale : 1);
            double total = samples.Length / (double)sampleRate;
            double levels = timbre.bits > 0 ? (1 << (timbre.bits - 1)) : 0;
            uint noiseState = NoiseSeed;

            for (int i = 0; i < samples.Length; i++)
            {
                double t = i / (double)sampleRate;
                double tone = 0;
                for (int k = 0; k < hz.Length; k++)
                {
                    for (int p = 0; p < partials.Length; p++)
                    {
                        if (partials[p] == 0) continue;
                        int n = p + 1;
                        double f = hz[k] * n * (1 + timbre.inharmonic * (n * n - 1));
                        double wave = Math.Sin(2 * Math.PI * f * t);
                        if (square > 0) wave = (1 - square) * wave + square * Math.Sign(wave);
                        double fade = Math.Exp(-t * timbre.damping * (n - 1) / decay);
                        tone += partials[p] * wave * fade;
                    }
                }
                tone /= weight * hz.Length;

                noiseState = noiseState * 1664525u + 1013904223u;
                double white = (noiseState >> 8) / (double)(1 << 23) - 1;
                double burst = timbre.noiseSeconds > 0 ? Math.Exp(-t / timbre.noiseSeconds) : 0;
                double mixed = (1 - noiseShare) * tone + noiseShare * white * burst;

                double envelope = Math.Exp(-t / decay);
                if (attack > 0) envelope *= Math.Min(1, t / attack);
                double left = total - t;
                if (releaseSeconds > 0 && left < releaseSeconds) envelope *= left / releaseSeconds;

                samples[i] = (float)(mixed * envelope);
            }

            // Every timbre peaks at the same level, so a style change never makes the game louder or quieter.
            float peak = 0f;
            for (int i = 0; i < samples.Length; i++) peak = Math.Max(peak, Math.Abs(samples[i]));
            float scale = peak > 0f ? 1f / peak : 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                double value = samples[i] * scale;
                if (levels > 0) value = Math.Round(value * levels) / levels;
                samples[i] = (float)(value * volume);
            }
        }

        static double Clamp01(float v)
        {
            return v < 0 ? 0 : v > 1 ? 1 : v;
        }
    }
}
