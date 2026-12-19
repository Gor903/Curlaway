using System;
using Curlaway.Core;

namespace Curlaway.Audio
{
    // Decides which sound a game event makes; the output only plays what it is told.
    public sealed class AudioService
    {
        readonly AudioConfig config;
        readonly ISoundOutput output;
        readonly Func<bool> soundOn;

        public AudioService(AudioConfig config, ISoundOutput output, Func<bool> soundOn)
        {
            this.config = config;
            this.output = output;
            this.soundOn = soundOn;
        }

        public void LineRemoved(int removedBefore, int total, bool last)
        {
            if (!soundOn()) return;
            if (last)
            {
                output.Play(Sound.Chord, 1f, config.chordVolume);
                return;
            }
            float pitch = (float)(ToneScale.PitchHz(config.tone, removedBefore, total) / config.tone.baseHz);
            output.Play(Sound.Tone, pitch, config.toneVolume);
        }

        // One mid-scale note, so a newly chosen style is heard as well as seen.
        public void Preview()
        {
            if (!soundOn()) return;
            output.Play(Sound.Tone, 1f, config.toneVolume);
        }

        public void Blocked()
        {
            if (!soundOn()) return;
            output.Play(Sound.Blocked, 1f, config.blockedVolume);
        }
    }
}
