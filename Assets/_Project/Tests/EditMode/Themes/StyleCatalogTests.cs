using System;
using System.Collections.Generic;
using System.IO;
using Curlaway.Core;
using Curlaway.Editor.Styles;
using Curlaway.Gameplay;
using Curlaway.Themes;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Curlaway.Tests.Themes
{
    // The shipped style assets against the shared theme catalog, and what the generated backdrops do to contrast.
    public class StyleCatalogTests
    {
        const string ConfigPath = "Assets/_Project/Config/Gameplay.asset";

        // name, background, accents, foreground, outline, UI text; copied literally from the shared THEMES.md.
        static readonly string[][] Expected =
        {
            new[] { "MinimalLight", "#F7F7F5", "#141414", "#141414", "#F7F7F5", "#141414" },
            new[] { "MinimalDark", "#0E0E10", "#F2F2F0", "#F2F2F0", "#0E0E10", "#F2F2F0" },
            new[] { "Sumie", "#F1EAD9", "#1B1B1B #4A4A4A #6B6B6B", "#D7381F", "#F1EAD9", "#1B1B1B" },
            new[] { "Ocean", "#03161F", "#3DE8D0 #5AB8FF #7A7CFF", "#FFD6A5", "#03161F", "#D6F5F2" },
            new[] { "Deco", "#0C1412", "#D9B25F #F0E2B6 #2E8B72", "#FFF6DC", "#0C1412", "#F0E2B6" },
            new[] { "Bauhaus", "#F2E9DC", "#D62828 #1E40AF #111111", "#111111", "#F2E9DC", "#111111" },
            new[] { "Neon", "#05060F", "#19F0FF #FF2BD6 #8B5CFF", "#FFFFFF", "#05060F", "#E8F0FF" },
            new[] { "Ember", "#140604", "#FF7A1A #FFB02E #E8431F", "#FFF4D9", "#140604", "#FFE4CC" },
            new[] { "Crt", "#020A04", "#4DFF7A #2BBF55 #8CFFA8", "#FFB000", "#020A04", "#B8FFC9" },
        };

        StyleCatalog catalog;
        GameplayConfig config;

        [OneTimeSetUp]
        public void Load()
        {
            catalog = AssetDatabase.LoadAssetAtPath<StyleCatalog>(StyleBuilder.CatalogPath);
            config = AssetDatabase.LoadAssetAtPath<GameplayConfig>(ConfigPath);
            Assert.IsNotNull(catalog, "missing " + StyleBuilder.CatalogPath + "; run Curlaway > Build Styles");
            Assert.IsNotNull(config, "missing " + ConfigPath);
        }

        [Test]
        public void Catalog_OrderAndNamesMatchThemes()
        {
            var names = new List<string>();
            foreach (string[] row in Expected) names.Add(row[0]);
            CollectionAssert.AreEqual(names, catalog.Names());
        }

        [Test]
        public void Catalog_PalettesMatchThemesExactly()
        {
            Assert.AreEqual(Expected.Length, catalog.Count);
            for (int i = 0; i < Expected.Length; i++)
            {
                string[] row = Expected[i];
                StylePalette p = catalog[i].palette;
                Assert.AreEqual(row[0], p.name);
                Assert.AreEqual(row[1], p.background, row[0] + " background");
                Assert.AreEqual(row[2], string.Join(" ", p.accents), row[0] + " accents");
                Assert.AreEqual(row[3], p.foreground, row[0] + " foreground");
                Assert.AreEqual(row[4], p.foregroundOutline, row[0] + " outline");
                Assert.AreEqual(row[5], p.uiText, row[0] + " UI text");
            }
        }

        [Test]
        public void EveryStyle_PassesContrast()
        {
            Assert.GreaterOrEqual(catalog.contrast.minGraphic, 3.0);
            Assert.GreaterOrEqual(catalog.contrast.minText, 4.5);
            foreach (StyleAsset style in catalog.styles)
                CollectionAssert.IsEmpty(Contrast.Problems(style.palette, catalog.contrast), style.Name);
        }

        [Test]
        public void EveryStyle_LineWidthInFixedRange()
        {
            foreach (StyleAsset style in catalog.styles)
            {
                Assert.GreaterOrEqual(style.lineWidth, config.lineWidthMin, style.Name);
                Assert.LessOrEqual(style.lineWidth, config.lineWidthMax, style.Name);
            }
        }

        [Test]
        public void EveryStyle_HasDrawableLook()
        {
            foreach (StyleAsset style in catalog.styles)
            {
                Assert.GreaterOrEqual(style.arcSegments, 1, style.Name);
                Assert.AreEqual(0f, style.slideEasing.Evaluate(0f), 0.01f, style.Name + " easing at 0");
                Assert.AreEqual(1f, style.slideEasing.Evaluate(1f), 0.01f, style.Name + " easing at 1");
                Assert.IsNotNull(style.backdrop, style.Name + " has no backdrop");
                Assert.AreEqual(style.palette.name, style.name, "asset name must equal the palette name");
            }
        }

        [Test]
        public void EveryBackdropTexel_KeepsContrast()
        {
            foreach (StyleAsset style in catalog.styles)
            {
                string path = AssetDatabase.GetAssetPath(style.backdrop);
                var texture = new Texture2D(2, 2);
                Assert.IsTrue(texture.LoadImage(File.ReadAllBytes(path)), style.Name + " backdrop is not a PNG");
                var texels = new HashSet<int>();
                foreach (Color32 c in texture.GetPixels32()) texels.Add(c.r << 16 | c.g << 8 | c.b);
                UnityEngine.Object.DestroyImmediate(texture);

                foreach (int rgb in texels)
                {
                    string texel = "#" + rgb.ToString("X6");
                    foreach (string accent in style.palette.accents)
                        Assert.GreaterOrEqual(Contrast.Ratio(accent, texel), catalog.contrast.minGraphic, style.Name + " accent " + accent + " on " + texel);
                    Assert.GreaterOrEqual(Contrast.Ratio(style.palette.foreground, texel), catalog.contrast.minGraphic, style.Name + " foreground on " + texel);
                    Assert.GreaterOrEqual(Contrast.Ratio(style.palette.uiText, texel), catalog.contrast.minText, style.Name + " UI text on " + texel);
                }
            }
        }

        [Test]
        public void Accent_CyclesByLineId()
        {
            StyleAsset neon = catalog[6];
            Assert.AreEqual("Neon", neon.Name);
            Assert.AreEqual(StyleAsset.ToColor("#19F0FF"), neon.Accent(0));
            Assert.AreEqual(StyleAsset.ToColor("#FF2BD6"), neon.Accent(1));
            Assert.AreEqual(StyleAsset.ToColor("#19F0FF"), neon.Accent(3));
            Assert.AreEqual(StyleAsset.ToColor("#8B5CFF"), neon.Accent(-1));
            Assert.AreEqual(StyleAsset.ToColor("#141414"), catalog[0].Accent(7));
        }

        [Test]
        public void Paint_IsDeterministic_MasksInUnitRange()
        {
            foreach (StyleAsset style in catalog.styles)
            {
                Color32[] first = StyleBuilder.Paint(style, 32, 64);
                Color32[] second = StyleBuilder.Paint(style, 32, 64);
                Assert.AreEqual(32 * 64, first.Length, style.Name);
                CollectionAssert.AreEqual(first, second, style.Name);
            }
            foreach (BackdropPattern pattern in Enum.GetValues(typeof(BackdropPattern)))
                for (int y = 0; y < 64; y += 3)
                    for (int x = 0; x < 32; x += 3)
                    {
                        float m = StyleBuilder.Mask(pattern, x, y, 32, 64);
                        Assert.GreaterOrEqual(m, 0f, pattern + " mask at " + x + "," + y);
                        Assert.LessOrEqual(m, 1f, pattern + " mask at " + x + "," + y);
                    }
        }
    }
}
