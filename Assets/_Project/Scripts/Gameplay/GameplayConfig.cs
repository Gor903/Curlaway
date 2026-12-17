using Curlaway.Core;
using UnityEngine;

namespace Curlaway.Gameplay
{
    // Every tunable of the playable game. Edit the asset, not the code.
    [CreateAssetMenu(menuName = "Curlaway/Gameplay Config")]
    public sealed class GameplayConfig : ScriptableObject
    {
        public RulesConfig rules = new RulesConfig();
        public ProgressConfig progress = new ProgressConfig();

        [Header("Taps and shape")]
        public float hitRadius;
        public int arcSegments;

        [Header("Line look")]
        public float lineWidth;
        public float lineWidthMin;
        public float lineWidthMax;
        public float arrowSize;
        public float arrowLength;
        public int capVertices;
        public float hintWidthScale;
        public float hintSeconds;

        [Header("Motion")]
        public float slideSpeed;
        public float slideAcceleration;
        public float slideMargin;
        public float fadeDistance;
        public float nudgeDistance;
        public float nudgeSeconds;
        public float shakeSeconds;
        public float shakeAmplitude;
        public int shakeCycles;
        public float flashSeconds;

        [Header("Camera and input")]
        public float zoomMax;
        public float scrollZoomStep;
        public float cameraMargin;
        public float topBarFraction;
        public float tapSlopFraction;
        public float maxTapSeconds;
        public float doubleTapSeconds;

        [Header("Theme (MinimalLight)")]
        public Color background;
        public Color[] accents = new Color[0];
        public Color arrow;
        public Color flash;
        public Color uiText;

        public float LineWidth => Mathf.Clamp(lineWidth, lineWidthMin, lineWidthMax);

        // Starting values for a new asset; the theme is MinimalLight from the shared theme catalog.
        void Reset()
        {
            rules = new RulesConfig { livesPerAttempt = 3 };
            progress = new ProgressConfig { startingHints = 3, hintCap = 10, stylesAtStart = 2 };
            hitRadius = 0.6f;
            arcSegments = 8;
            lineWidth = 0.3f;
            lineWidthMin = 0.2f;
            lineWidthMax = 0.4f;
            arrowSize = 0.55f;
            arrowLength = 0.45f;
            capVertices = 4;
            hintWidthScale = 1.6f;
            hintSeconds = 1.5f;
            slideSpeed = 4f;
            slideAcceleration = 30f;
            slideMargin = 0.5f;
            fadeDistance = 1.5f;
            nudgeDistance = 0.25f;
            nudgeSeconds = 0.08f;
            shakeSeconds = 0.3f;
            shakeAmplitude = 0.08f;
            shakeCycles = 3;
            flashSeconds = 0.4f;
            zoomMax = 3f;
            scrollZoomStep = 1.1f;
            cameraMargin = 0.5f;
            topBarFraction = 0.1f;
            tapSlopFraction = 0.02f;
            maxTapSeconds = 0.5f;
            doubleTapSeconds = 0.3f;
            background = Hex("#F7F7F5");
            accents = new[] { Hex("#141414") };
            arrow = Hex("#141414");
            flash = Hex("#F7F7F5");
            uiText = Hex("#141414");
        }

        static Color Hex(string html)
        {
            ColorUtility.TryParseHtmlString(html, out Color color);
            return color;
        }

        public void ApplyDefaults()
        {
            Reset();
        }
    }
}
