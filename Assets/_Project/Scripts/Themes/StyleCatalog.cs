using System;
using System.Collections.Generic;
using Curlaway.Core;
using UnityEngine;

namespace Curlaway.Themes
{
    // The styles in unlock order, with the contrast rules every one of them must keep.
    [CreateAssetMenu(menuName = "Curlaway/Style Catalog")]
    public sealed class StyleCatalog : ScriptableObject
    {
        public ContrastRules contrast = new ContrastRules();
        public StyleAsset[] styles = new StyleAsset[0];

        public int Count => styles.Length;
        public StyleAsset this[int index] => styles[index];

        public List<string> Names()
        {
            var names = new List<string>(styles.Length);
            foreach (StyleAsset style in styles) names.Add(style.Name);
            return names;
        }
    }
}
