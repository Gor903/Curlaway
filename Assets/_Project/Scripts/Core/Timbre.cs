using System;

namespace Curlaway.Core
{
    // The colour of a generated sound, separate from its pitch and rhythm, so every style plays the same notes in its own voice.
    [Serializable]
    public sealed class Timbre
    {
        // Amplitude of each partial, the fundamental first; { 1 } is a plain sine.
        public float[] harmonics = { 1f };
        // Stretches partial n up by inharmonic * (n^2 - 1), which turns a string into a bell.
        public float inharmonic;
        // Higher partials die away faster: partial n decays (1 + damping * (n - 1)) times sooner.
        public float damping;
        // Blends each partial towards a square wave, for a chip sound.
        public float square;
        // Share of a short noise burst at the start, for a struck or plucked attack.
        public float noise;
        public float noiseSeconds = 0.01f;
        // Multiplies the attack and decay the sound would otherwise use.
        public float attackScale = 1f;
        public float decayScale = 1f;
        // Quantises the output to this many bits; 0 leaves it smooth.
        public int bits;

        public static readonly Timbre Sine = new Timbre();
    }
}
