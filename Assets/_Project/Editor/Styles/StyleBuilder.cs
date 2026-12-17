using System;
using System.IO;
using Curlaway.Core;
using Curlaway.Themes;
using UnityEditor;
using UnityEngine;

namespace Curlaway.Editor.Styles
{
    // Generates the style assets, their backdrop PNGs and the catalog from code, so the same run gives the same files.
    public static class StyleBuilder
    {
        public const string CatalogPath = "Assets/_Project/Config/Styles/StyleCatalog.asset";
        const string StyleFolder = "Assets/_Project/Config/Styles";
        const string ArtFolder = "Assets/_Project/Art/Styles";
        const int BackdropWidth = 128;
        const int BackdropHeight = 256;
        const double MinGraphic = 3.0;
        const double MinText = 4.5;
        const int GridStep = 16;
        const int ScanPeriod = 4;
        const int PaperCell = 3;

        sealed class Seed
        {
            public string Name;
            public string Background;
            public string[] Accents;
            public string Foreground;
            public string Outline;
            public string UiText;
            public LineCap Cap;
            public float Width;
            public int Arcs;
            public Easing Easing;
            public BackdropPattern Pattern;
            public float Strength;
        }

        enum Easing
        {
            Linear,
            EaseIn,
            EaseInOut,
        }

        // Unlock order; the palettes are the shared theme catalog's, the look is tuned per style.
        static readonly Seed[] Seeds =
        {
            new Seed { Name = "MinimalLight", Background = "#F7F7F5", Accents = new[] { "#141414" }, Foreground = "#141414", Outline = "#F7F7F5", UiText = "#141414", Cap = LineCap.Round, Width = 0.30f, Arcs = 8, Easing = Easing.EaseIn, Pattern = BackdropPattern.Grain, Strength = 0.03f },
            new Seed { Name = "MinimalDark", Background = "#0E0E10", Accents = new[] { "#F2F2F0" }, Foreground = "#F2F2F0", Outline = "#0E0E10", UiText = "#F2F2F0", Cap = LineCap.Round, Width = 0.30f, Arcs = 8, Easing = Easing.EaseIn, Pattern = BackdropPattern.Grain, Strength = 0.03f },
            new Seed { Name = "Sumie", Background = "#F1EAD9", Accents = new[] { "#1B1B1B", "#4A4A4A", "#6B6B6B" }, Foreground = "#D7381F", Outline = "#F1EAD9", UiText = "#1B1B1B", Cap = LineCap.Round, Width = 0.34f, Arcs = 12, Easing = Easing.EaseInOut, Pattern = BackdropPattern.Paper, Strength = 0.06f },
            new Seed { Name = "Ocean", Background = "#03161F", Accents = new[] { "#3DE8D0", "#5AB8FF", "#7A7CFF" }, Foreground = "#FFD6A5", Outline = "#03161F", UiText = "#D6F5F2", Cap = LineCap.Round, Width = 0.28f, Arcs = 12, Easing = Easing.EaseInOut, Pattern = BackdropPattern.Waves, Strength = 0.06f },
            new Seed { Name = "Deco", Background = "#0C1412", Accents = new[] { "#D9B25F", "#F0E2B6", "#2E8B72" }, Foreground = "#FFF6DC", Outline = "#0C1412", UiText = "#F0E2B6", Cap = LineCap.Flat, Width = 0.26f, Arcs = 4, Easing = Easing.EaseIn, Pattern = BackdropPattern.Lattice, Strength = 0.06f },
            new Seed { Name = "Bauhaus", Background = "#F2E9DC", Accents = new[] { "#D62828", "#1E40AF", "#111111" }, Foreground = "#111111", Outline = "#F2E9DC", UiText = "#111111", Cap = LineCap.Flat, Width = 0.36f, Arcs = 1, Easing = Easing.Linear, Pattern = BackdropPattern.Grid, Strength = 0.06f },
            new Seed { Name = "Neon", Background = "#05060F", Accents = new[] { "#19F0FF", "#FF2BD6", "#8B5CFF" }, Foreground = "#FFFFFF", Outline = "#05060F", UiText = "#E8F0FF", Cap = LineCap.Round, Width = 0.22f, Arcs = 8, Easing = Easing.EaseIn, Pattern = BackdropPattern.Grid, Strength = 0.06f },
            new Seed { Name = "Ember", Background = "#140604", Accents = new[] { "#FF7A1A", "#FFB02E", "#E8431F" }, Foreground = "#FFF4D9", Outline = "#140604", UiText = "#FFE4CC", Cap = LineCap.Round, Width = 0.30f, Arcs = 6, Easing = Easing.EaseIn, Pattern = BackdropPattern.Glow, Strength = 0.06f },
            new Seed { Name = "Crt", Background = "#020A04", Accents = new[] { "#4DFF7A", "#2BBF55", "#8CFFA8" }, Foreground = "#FFB000", Outline = "#020A04", UiText = "#B8FFC9", Cap = LineCap.Flat, Width = 0.24f, Arcs = 2, Easing = Easing.Linear, Pattern = BackdropPattern.Scanlines, Strength = 0.06f },
        };

        [MenuItem("Curlaway/Build Styles")]
        public static StyleCatalog Build()
        {
            Directory.CreateDirectory(StyleFolder);
            Directory.CreateDirectory(ArtFolder);
            AssetDatabase.Refresh();

            var styles = new StyleAsset[Seeds.Length];
            for (int i = 0; i < Seeds.Length; i++) styles[i] = BuildStyle(Seeds[i]);

            var catalog = AssetDatabase.LoadAssetAtPath<StyleCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<StyleCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }
            catalog.contrast = new ContrastRules { minGraphic = MinGraphic, minText = MinText };
            catalog.styles = styles;
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            return catalog;
        }

        // Entry point for -executeMethod; a nonzero exit code tells the caller the styles were not built.
        public static void CIBuild()
        {
            try
            {
                Build();
                Debug.Log("[StyleBuilder] Styles built.");
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        // A new asset gets every seed value; an existing one only has its palette reset, so the look stays tunable in the inspector.
        static StyleAsset BuildStyle(Seed seed)
        {
            string assetPath = StyleFolder + "/" + seed.Name + ".asset";
            string pngPath = ArtFolder + "/" + seed.Name + ".png";
            var style = AssetDatabase.LoadAssetAtPath<StyleAsset>(assetPath);
            if (style == null)
            {
                style = ScriptableObject.CreateInstance<StyleAsset>();
                style.cap = seed.Cap;
                style.lineWidth = seed.Width;
                style.arcSegments = seed.Arcs;
                style.slideEasing = Curve(seed.Easing);
                style.pattern = seed.Pattern;
                style.patternStrength = seed.Strength;
                AssetDatabase.CreateAsset(style, assetPath);
            }
            style.palette = new StylePalette
            {
                name = seed.Name,
                background = seed.Background,
                accents = (string[])seed.Accents.Clone(),
                foreground = seed.Foreground,
                foregroundOutline = seed.Outline,
                uiText = seed.UiText,
            };

            WriteBackdrop(style, pngPath);
            style.backdrop = AssetDatabase.LoadAssetAtPath<Sprite>(pngPath);
            EditorUtility.SetDirty(style);
            return style;
        }

        static AnimationCurve Curve(Easing easing)
        {
            switch (easing)
            {
                case Easing.EaseIn:
                    return new AnimationCurve(new Keyframe(0f, 0f, 0f, 0f), new Keyframe(1f, 1f, 2f, 2f));
                case Easing.EaseInOut:
                    return AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
                default:
                    return AnimationCurve.Linear(0f, 0f, 1f, 1f);
            }
        }

        static void WriteBackdrop(StyleAsset style, string pngPath)
        {
            Color32[] pixels = Paint(style, BackdropWidth, BackdropHeight);
            var texture = new Texture2D(BackdropWidth, BackdropHeight, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            File.WriteAllBytes(pngPath, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(pngPath, ImportAssetOptions.ForceUpdate);

            var importer = (TextureImporter)AssetImporter.GetAtPath(pngPath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.isReadable = false;
            importer.SaveAndReimport();
        }

        // Background blended toward the UI text colour by the pattern, so the texture stays inside the contrast the palette proved.
        public static Color32[] Paint(StyleAsset style, int w, int h)
        {
            Color background = style.Background;
            Color text = style.UiText;
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float t = style.patternStrength * Mask(style.pattern, x, y, w, h);
                    pixels[y * w + x] = Color.Lerp(background, text, t);
                }
            return pixels;
        }

        // 0..1 weight of the pattern at a texel; pure functions of the position, so a rerun repaints the same bytes.
        public static float Mask(BackdropPattern pattern, int x, int y, int w, int h)
        {
            switch (pattern)
            {
                case BackdropPattern.Grain:
                    return Hash(x, y);
                case BackdropPattern.Paper:
                    return Hash(x >> PaperCell, y);
                case BackdropPattern.Waves:
                    return 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * (6f * y / h + 0.5f * Mathf.Sin(2f * Mathf.PI * x / w)));
                case BackdropPattern.Lattice:
                    return (x + y) % GridStep == 0 || (x - y + 4096) % GridStep == 0 ? 1f : 0f;
                case BackdropPattern.Grid:
                    return x % GridStep == 0 || y % GridStep == 0 ? 1f : 0f;
                case BackdropPattern.Glow:
                    return 1f - Mathf.Clamp01(Vector2.Distance(new Vector2(x, y), new Vector2(w * 0.5f, 0f)) / h);
                default:
                    return y % ScanPeriod < ScanPeriod / 2 ? 1f : 0f;
            }
        }

        static float Hash(int x, int y)
        {
            unchecked
            {
                uint h = (uint)x * 374761393u + (uint)y * 668265263u;
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFF) / 65535f;
            }
        }
    }
}
