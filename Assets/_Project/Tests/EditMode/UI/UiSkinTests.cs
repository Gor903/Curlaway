using Curlaway.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Curlaway.Tests.UI
{
    public class UiSkinTests
    {
        [Test]
        public void NunitoLoadsWithLatinAndCyrillic()
        {
            Font font = UiSkin.LoadFont();
            Assert.IsNotNull(font, "Nunito Bold is missing from Resources/Fonts.");
            const string sample = "CurlawayЖжЁё";
            font.RequestCharactersInTexture(sample);
            foreach (char c in sample) Assert.IsTrue(font.HasCharacter(c), "Nunito has no glyph for " + c);
        }

        [Test]
        public void ApplyGivesLabelsNunitoAndButtonsThePill()
        {
            var root = new GameObject("Root");
            try
            {
                var buttonObject = new GameObject("Button", typeof(RectTransform));
                buttonObject.transform.SetParent(root.transform);
                var image = buttonObject.AddComponent<Image>();
                var button = buttonObject.AddComponent<Button>();
                button.targetGraphic = image;
                var labelObject = new GameObject("Label", typeof(RectTransform));
                labelObject.transform.SetParent(buttonObject.transform);
                var label = labelObject.AddComponent<Text>();
                buttonObject.SetActive(false);

                UiSkin.Apply(root.transform);

                Assert.AreEqual(UiSkin.LoadFont(), label.font);
                Assert.AreEqual(UiSkin.Pill, image.sprite);
                Assert.AreEqual(Image.Type.Sliced, image.type);
                Assert.Greater(UiSkin.Pill.border.x, 0f);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
