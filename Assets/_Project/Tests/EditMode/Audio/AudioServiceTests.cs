using System.Collections.Generic;
using Curlaway.Audio;
using Curlaway.Core;
using NUnit.Framework;
using UnityEngine;

namespace Curlaway.Tests.Audio
{
    public class AudioServiceTests
    {
        sealed class FakeSoundOutput : ISoundOutput
        {
            public readonly List<(Sound Sound, float Pitch, float Volume)> Played = new List<(Sound, float, float)>();

            public void Play(Sound sound, float pitch, float volume)
            {
                Played.Add((sound, pitch, volume));
            }
        }

        static AudioConfig Config()
        {
            var config = ScriptableObject.CreateInstance<AudioConfig>();
            config.ApplyDefaults();
            return config;
        }

        [Test]
        public void SoundOff_PlaysNothing()
        {
            var output = new FakeSoundOutput();
            var service = new AudioService(Config(), output, () => false);
            service.LineRemoved(0, 10, false);
            service.LineRemoved(9, 10, true);
            service.Blocked();
            Assert.AreEqual(0, output.Played.Count);
        }

        [Test]
        public void Removal_PlaysToneAtScalePitch()
        {
            AudioConfig config = Config();
            var output = new FakeSoundOutput();
            new AudioService(config, output, () => true).LineRemoved(3, 10, false);

            Assert.AreEqual(1, output.Played.Count);
            Assert.AreEqual(Sound.Tone, output.Played[0].Sound);
            Assert.AreEqual((float)(ToneScale.PitchHz(config.tone, 3, 10) / config.tone.baseHz), output.Played[0].Pitch, 1e-5f);
            Assert.AreEqual(config.toneVolume, output.Played[0].Volume, 1e-6f);
        }

        [Test]
        public void LastRemoval_PlaysChord()
        {
            AudioConfig config = Config();
            var output = new FakeSoundOutput();
            new AudioService(config, output, () => true).LineRemoved(9, 10, true);

            Assert.AreEqual(1, output.Played.Count);
            Assert.AreEqual(Sound.Chord, output.Played[0].Sound);
            Assert.AreEqual(1f, output.Played[0].Pitch, 1e-6f);
            Assert.AreEqual(config.chordVolume, output.Played[0].Volume, 1e-6f);
        }

        [Test]
        public void Blocked_PlaysBlocked()
        {
            AudioConfig config = Config();
            var output = new FakeSoundOutput();
            new AudioService(config, output, () => true).Blocked();

            Assert.AreEqual(1, output.Played.Count);
            Assert.AreEqual(Sound.Blocked, output.Played[0].Sound);
            Assert.AreEqual(1f, output.Played[0].Pitch, 1e-6f);
            Assert.AreEqual(config.blockedVolume, output.Played[0].Volume, 1e-6f);
        }
    }
}
