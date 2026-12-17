using System;

namespace Curlaway.Core
{
    // Fills a mono buffer with a plucked tone or chord; engine-free so the sound is testable without audio hardware.
    public static class ToneSynth
    {
        // Mean of sines keeps the sum inside +-volume however many notes the chord has.
        public static void Fill(float[] samples, int sampleRate, double[] hz, double attackSeconds, double decaySeconds, double releaseSeconds, float volume)
        {
            if (samples == null) throw new ArgumentNullException(nameof(samples));
            if (hz == null || hz.Length == 0) throw new ArgumentException("A tone needs at least one frequency.", nameof(hz));
            if (sampleRate <= 0) throw new ArgumentOutOfRangeException(nameof(sampleRate));

            double total = samples.Length / (double)sampleRate;
            for (int i = 0; i < samples.Length; i++)
            {
                double t = i / (double)sampleRate;
                double sum = 0;
                for (int k = 0; k < hz.Length; k++) sum += Math.Sin(2 * Math.PI * hz[k] * t);

                double envelope = Math.Exp(-t / decaySeconds);
                if (attackSeconds > 0) envelope *= Math.Min(1, t / attackSeconds);
                double left = total - t;
                if (releaseSeconds > 0 && left < releaseSeconds) envelope *= left / releaseSeconds;
                samples[i] = (float)(sum / hz.Length * envelope * volume);
            }
        }
    }
}
