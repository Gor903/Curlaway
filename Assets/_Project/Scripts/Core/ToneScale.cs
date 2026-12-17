using System;

namespace Curlaway.Core
{
    [Serializable]
    public sealed class ToneSettings
    {
        public double baseHz;
        // Semitone steps of the scale the pitch climbs, e.g. a major pentatonic { 0, 2, 4, 7, 9 }.
        public int[] scale = new int[0];
        // How many scale steps the pitch climbs from the first removal to the last.
        public int span;
    }

    // The slide-out tone rises as the board empties (PLAN.md §9).
    public static class ToneScale
    {
        // removed: lines already gone before this one; total: lines the level started with.
        public static double PitchHz(ToneSettings s, int removed, int total)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            if (s.scale == null || s.scale.Length == 0) throw new ArgumentException("Tone scale is empty.");
            if (total <= 0 || removed < 0 || removed >= total) throw new ArgumentOutOfRangeException(nameof(removed));

            int step = total == 1 ? 0 : (int)Math.Round((double)removed * s.span / (total - 1));
            int octave = step / s.scale.Length;
            int semitones = octave * 12 + s.scale[step % s.scale.Length];
            return s.baseHz * Math.Pow(2, semitones / 12.0);
        }
    }
}
