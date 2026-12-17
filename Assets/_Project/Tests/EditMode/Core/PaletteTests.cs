using System;
using Curlaway.Core;
using NUnit.Framework;

namespace Curlaway.Tests.Core
{
    public class PaletteTests
    {
        static readonly ContrastRules Rules = new ContrastRules { minGraphic = 3.0, minText = 4.5 };

        [Test]
        public void BlackOnWhiteIsTwentyOne()
        {
            Assert.AreEqual(21.0, Contrast.Ratio("#000000", "#FFFFFF"), 1e-6);
            Assert.AreEqual(1.0, Contrast.Ratio("#777777", "#777777"), 1e-9);
        }

        [Test]
        public void KnownMidGreyRatio()
        {
            // #767676 on white is the classic 4.54:1 AA threshold colour.
            Assert.AreEqual(4.54, Contrast.Ratio("#767676", "#FFFFFF"), 0.01);
        }

        [Test]
        public void GoodPalettePasses()
        {
            var p = new StylePalette { name = "MinimalLight", background = "#F7F7F5", accents = new[] { "#141414" }, foreground = "#141414", foregroundOutline = "#F7F7F5", uiText = "#141414" };
            CollectionAssert.IsEmpty(Contrast.Problems(p, Rules));
        }

        [Test]
        public void FaintAccentAndTextAreFlagged()
        {
            var p = new StylePalette { name = "Bad", background = "#FFFFFF", accents = new[] { "#EEEEEE" }, foreground = "#000000", foregroundOutline = "#FFFFFF", uiText = "#999999" };
            string problems = string.Join("|", Contrast.Problems(p, Rules));
            StringAssert.Contains("accent 1", problems);
            StringAssert.Contains("UI text", problems);
        }

        [Test]
        public void MalformedColourIsAProblemNotACrash()
        {
            var p = new StylePalette { name = "Typo", background = "F7F7F5", accents = new[] { "#141414" } };
            StringAssert.Contains("not #RRGGBB", Contrast.Problems(p, Rules)[0]);
            Assert.Throws<FormatException>(() => Contrast.Parse("#12345G"));
        }
    }
}
