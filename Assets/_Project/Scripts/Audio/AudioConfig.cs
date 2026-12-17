using Curlaway.Core;
using UnityEngine;

namespace Curlaway.Audio
{
    // Every tunable of the generated sound and haptics. Edit the asset, not the code.
    [CreateAssetMenu(menuName = "Curlaway/Audio Config")]
    public sealed class AudioConfig : ScriptableObject
    {
        [Header("Voices")]
        public int sampleRate;
        public int voices;

        [Header("Slide tone")]
        public ToneSettings tone = new ToneSettings();
        public float toneSeconds;
        public float toneAttack;
        public float toneDecay;
        public float toneRelease;
        public float toneVolume;

        [Header("Blocked tap")]
        public float blockedHz;
        public float blockedSeconds;
        public float blockedDecay;
        public float blockedVolume;

        [Header("Last line")]
        // Semitones above the tone's base pitch, sounded together.
        public int[] chordSemitones = new int[0];
        public float chordSeconds;
        public float chordDecay;
        public float chordVolume;

        [Header("Haptics")]
        public long blockedBuzzMilliseconds;
        public int blockedBuzzAmplitude;

        void Reset()
        {
            tone = new ToneSettings { baseHz = 392, scale = new[] { 0, 2, 4, 7, 9 }, span = 7 };
            sampleRate = 44100;
            voices = 8;
            toneSeconds = 0.35f;
            toneAttack = 0.005f;
            toneDecay = 0.12f;
            toneRelease = 0.02f;
            toneVolume = 0.35f;
            blockedHz = 196f;
            blockedSeconds = 0.12f;
            blockedDecay = 0.05f;
            blockedVolume = 0.4f;
            chordSemitones = new[] { 0, 4, 7, 12 };
            chordSeconds = 1.2f;
            chordDecay = 0.5f;
            chordVolume = 0.3f;
            blockedBuzzMilliseconds = 22;
            blockedBuzzAmplitude = 120;
        }

        public void ApplyDefaults()
        {
            Reset();
        }
    }
}
