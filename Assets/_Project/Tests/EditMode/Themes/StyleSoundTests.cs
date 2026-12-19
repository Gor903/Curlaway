using Curlaway.Core;
using Curlaway.Editor.Styles;
using Curlaway.Themes;
using NUnit.Framework;
using UnityEditor;

namespace Curlaway.Tests.Themes
{
    public class StyleSoundTests
    {
        // A shipped style missing from StyleTimbres would quietly fall back to the plain sine.
        [Test]
        public void EveryShippedStyleHasAVoice()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<StyleCatalog>(StyleBuilder.CatalogPath);
            Assert.Greater(catalog.Count, 0);
            foreach (StyleAsset style in catalog.styles)
                CollectionAssert.Contains(StyleTimbres.Names, style.Name, style.Name + " has no timbre.");
        }
    }
}
