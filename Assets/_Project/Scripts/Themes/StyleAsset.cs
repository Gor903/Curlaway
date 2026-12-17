using System;
using Curlaway.Core;
using UnityEngine;

namespace Curlaway.Themes
{
    public enum LineCap
    {
        Round,
        Flat,
    }

    public enum BackdropPattern
    {
        Grain,
        Paper,
        Waves,
        Lattice,
        Grid,
        Glow,
        Scanlines,
    }

    // One selectable look: the shared palette plus how lines are drawn and moved; hit-testing never reads it.
    [CreateAssetMenu(menuName = "Curlaway/Style")]
    public sealed class StyleAsset : ScriptableObject
    {
        public StylePalette palette = new StylePalette();
        public LineCap cap;
        public float lineWidth;
        public int arcSegments = 8;
        public AnimationCurve slideEasing = AnimationCurve.Linear(0f, 0f, 1f, 1f);
        public BackdropPattern pattern;
        public float patternStrength;
        public Sprite backdrop;

        public string Name => palette.name;
        public Color Background => ToColor(palette.background);
        public Color Foreground => ToColor(palette.foreground);
        public Color Outline => ToColor(palette.foregroundOutline);
        public Color UiText => ToColor(palette.uiText);

        // Lines cycle through the accents by id, so a line keeps its colour for the whole level.
        public Color Accent(int lineId)
        {
            if (palette.accents == null || palette.accents.Length == 0) return Foreground;
            int n = palette.accents.Length;
            return ToColor(palette.accents[((lineId % n) + n) % n]);
        }

        public static Color ToColor(string hex)
        {
            int rgb = Contrast.Parse(hex);
            return new Color32((byte)((rgb >> 16) & 0xFF), (byte)((rgb >> 8) & 0xFF), (byte)(rgb & 0xFF), 255);
        }
    }
}
