using System;
using System.Collections.Generic;

namespace Curlaway.Core
{
    // Each style's voice: the same notes and rhythm, a different instrument. Keyed by style name so a new style falls back to a plain sine.
    public static class StyleTimbres
    {
        static readonly Dictionary<string, Timbre> ByName = new Dictionary<string, Timbre>(StringComparer.Ordinal)
        {
            // A clean sine.
            ["MinimalLight"] = Timbre.Sine,
            // Felt: a slower, rounder onset with a touch of the octave.
            ["MinimalDark"] = new Timbre { harmonics = new[] { 1f, 0.2f }, damping = 3f, attackScale = 3f, decayScale = 1.2f },
            // Koto: a bright pluck that mellows, with a little string noise.
            ["Sumie"] = new Timbre { harmonics = new[] { 1f, 0.5f, 0.3f, 0.15f }, damping = 6f, noise = 0.2f, noiseSeconds = 0.006f, decayScale = 1.5f },
            // Glass: odd partials, slightly detuned, soft and long.
            ["Ocean"] = new Timbre { harmonics = new[] { 1f, 0f, 0.35f, 0f, 0.15f }, inharmonic = 0.004f, damping = 1f, decayScale = 1.8f, attackScale = 2f },
            // Bell: stretched partials that ring.
            ["Deco"] = new Timbre { harmonics = new[] { 1f, 0.6f, 0.4f, 0.25f, 0.15f }, inharmonic = 0.015f, damping = 1.5f, decayScale = 2.2f, attackScale = 0.5f },
            // Wood block: a knock, a high overtone that dies at once, short.
            ["Bauhaus"] = new Timbre { harmonics = new[] { 1f, 0f, 0f, 0.5f }, damping = 8f, noise = 0.3f, noiseSeconds = 0.004f, decayScale = 0.6f },
            // Synth: a soft saw that swells in.
            ["Neon"] = new Timbre { harmonics = new[] { 1f, 0.5f, 0.33f, 0.25f, 0.2f, 0.17f, 0.14f }, damping = 0.8f, attackScale = 2f, decayScale = 1.1f },
            // Warm pluck: rich at first, then only the fundamental.
            ["Ember"] = new Timbre { harmonics = new[] { 1f, 0.7f, 0.45f, 0.3f, 0.2f, 0.1f }, damping = 5f, noise = 0.1f, noiseSeconds = 0.003f, decayScale = 1.3f },
            // Old console triangle: odd partials only, hollow and soft, a hint of 8-bit grit.
            ["Crt"] = new Timbre { harmonics = new[] { 1f, 0f, 0.11f, 0f, 0.04f, 0f, 0.02f }, damping = 0.5f, square = 0.08f, bits = 8, decayScale = 0.9f },
        };

        public static IEnumerable<string> Names => ByName.Keys;

        public static Timbre For(string styleName)
        {
            return styleName != null && ByName.TryGetValue(styleName, out Timbre timbre) ? timbre : Timbre.Sine;
        }
    }
}
