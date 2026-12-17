using UnityEngine;
using UnityEngine.UI;

namespace Curlaway.UI
{
    // The rounded look of the interface: Nunito Bold on every label and pill-shaped buttons.
    // Applied over the built scene at start, so templates cloned later (level cells, style cards) inherit it.
    public static class UiSkin
    {
        public const string FontResource = "Fonts/Nunito-Bold";
        // Corner radius of the pill texture in pixels; larger than any button's half height, so Sliced draws full half circles.
        const int PillRadius = 128;

        // Shrinks the corners on style cards to PillRadius / CardCornerDivider canvas units.
        const float CardCornerDivider = 4f;

        static Sprite pill;

        public static Font LoadFont()
        {
            return Resources.Load<Font>(FontResource);
        }

        public static Sprite Pill
        {
            get
            {
                if (pill == null) pill = MakePill(PillRadius);
                return pill;
            }
        }

        public static void Apply(Transform root)
        {
            Font font = LoadFont();
            if (font != null)
                foreach (Text text in root.GetComponentsInChildren<Text>(true)) text.font = font;
            foreach (Button button in root.GetComponentsInChildren<Button>(true))
            {
                if (!(button.targetGraphic is Image image)) continue;
                image.sprite = Pill;
                image.type = Image.Type.Sliced;
                // Style cards are tall panels: soft corners rather than half circles, so the preview isn't cut.
                image.pixelsPerUnitMultiplier = button.GetComponent<StyleCard>() != null ? CardCornerDivider : 1f;
            }
        }

        // A white disc split into nine slices; tinting colours it, slicing stretches the middle into a pill.
        static Sprite MakePill(int radius)
        {
            int size = radius * 2;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Pill",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave,
            };
            var pixels = new Color32[size * size];
            float centre = radius;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - centre, dy = y + 0.5f - centre;
                    float coverage = Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(coverage * 255f));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var border = new Vector4(radius - 1, radius - 1, radius - 1, radius - 1);
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
            sprite.name = "Pill";
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }
    }
}
