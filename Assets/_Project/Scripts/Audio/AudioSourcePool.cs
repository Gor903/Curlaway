using Curlaway.Core;
using UnityEngine;

namespace Curlaway.Audio
{
    // Builds the three clips per timbre and plays them on a fixed ring of sources, so a tap allocates nothing; only a style change rebuilds.
    public sealed class AudioSourcePool : MonoBehaviour, ISoundOutput
    {
        [SerializeField] AudioConfig config;

        AudioClip[] clips;
        AudioSource[] sources;
        int next;

        public int PlayCount { get; private set; }
        public Sound LastSound { get; private set; }
        public Timbre Timbre { get; private set; }

        void Awake()
        {
            SetTimbre(Timbre.Sine);
            sources = new AudioSource[config.voices];
            for (int i = 0; i < sources.Length; i++)
            {
                sources[i] = gameObject.AddComponent<AudioSource>();
                sources[i].playOnAwake = false;
            }
        }

        // Same notes, new instrument; the old clips are released so switching styles back and forth leaks nothing.
        public void SetTimbre(Timbre timbre)
        {
            if (timbre == null) timbre = Timbre.Sine;
            if (timbre == Timbre && clips != null) return;
            Timbre = timbre;
            AudioClip[] old = clips;
            clips = new[]
            {
                Build("tone", config.toneSeconds, new double[] { config.tone.baseHz }, config.toneDecay, timbre),
                Build("blocked", config.blockedSeconds, new double[] { config.blockedHz }, config.blockedDecay, timbre),
                Build("chord", config.chordSeconds, ChordHz(), config.chordDecay, timbre),
            };
            if (old == null) return;
            if (sources != null)
                foreach (AudioSource source in sources) source.Stop();
            foreach (AudioClip clip in old) Destroy(clip);
        }

        public AudioClip Clip(Sound sound)
        {
            return clips[(int)sound];
        }

        public void Play(Sound sound, float pitch, float volume)
        {
            AudioSource source = sources[next];
            next = (next + 1) % sources.Length;
            source.clip = clips[(int)sound];
            source.pitch = pitch;
            source.volume = volume;
            source.Play();
            PlayCount++;
            LastSound = sound;
        }

        double[] ChordHz()
        {
            var hz = new double[config.chordSemitones.Length];
            for (int i = 0; i < hz.Length; i++) hz[i] = config.tone.baseHz * System.Math.Pow(2, config.chordSemitones[i] / 12.0);
            return hz;
        }

        // Clips render at full scale because the volume is applied per play.
        AudioClip Build(string name, float seconds, double[] hz, float decay, Timbre timbre)
        {
            var samples = new float[Mathf.CeilToInt(seconds * config.sampleRate)];
            ToneSynth.Fill(samples, config.sampleRate, hz, config.toneAttack, decay, config.toneRelease, 1f, timbre);
            AudioClip clip = AudioClip.Create(name, samples.Length, 1, config.sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
