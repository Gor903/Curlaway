using System;
using System.Collections.Generic;
using Curlaway.Core;
using NUnit.Framework;

namespace Curlaway.Tests.Core
{
    public class StyleTimbresTests
    {
        static readonly string[] Shipped = { "MinimalLight", "MinimalDark", "Sumie", "Ocean", "Deco", "Bauhaus", "Neon", "Ember", "Crt" };

        [Test]
        public void EveryShippedStyleHasItsOwnVoice()
        {
            var seen = new List<float[]>();
            foreach (string name in Shipped)
            {
                CollectionAssert.Contains(StyleTimbres.Names, name);
                var s = new float[4410];
                ToneSynth.Fill(s, 44100, new[] { 392.0 }, 0.005, 0.12, 0.02, 0.35f, StyleTimbres.For(name));
                foreach (float[] other in seen) Assert.IsFalse(Same(s, other), name + " sounds like an earlier style.");
                seen.Add(s);
            }
        }

        [Test]
        public void UnknownStyleFallsBackToASine()
        {
            Assert.AreSame(Timbre.Sine, StyleTimbres.For("NoSuchStyle"));
            Assert.AreSame(Timbre.Sine, StyleTimbres.For(null));
        }

        static bool Same(float[] a, float[] b)
        {
            double diff = 0;
            for (int i = 0; i < a.Length; i++) diff += Math.Abs(a[i] - b[i]);
            return diff / a.Length < 1e-3;
        }
    }
}
