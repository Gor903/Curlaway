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
        public AdConfig ads = new AdConfig();
        public HomeDecorConfig home = new HomeDecorConfig();

        [Header("Taps and shape")]
        public float hitRadius;
        public int arcSegments;

        [Header("Line look")]
        public float lineWidthMin;
        public float lineWidthMax;
        public float arrowSize;
        public float arrowLength;
        public float arrowOutlineWidth;
        public int capVertices;
        public float hintWidthScale;
        public float hintSeconds;

        [Header("Motion")]
        public float slideSpeed;
        public float slideAcceleration;
        public float slideMargin;
        public float fadeDistance;
        // The last line of a level slides this many times slower, so the clear lands.
        public float lastSlideSlowdown;
        public float nudgeDistance;
        public float nudgeSeconds;
        public float shakeSeconds;
        public float shakeAmplitude;
        public int shakeCycles;
        public float flashSeconds;
        public int flashCycles;
        public float flashMinAlpha;
        public float flashWidthScale;

        [Header("Camera and input")]
        public float zoomMax;
        public float scrollZoomStep;
        public float cameraMargin;
        public float topBarFraction;
        public float tapSlopFraction;
        public float maxTapSeconds;
        public float doubleTapSeconds;

        [Header("Styles")]
        // Global level index of the board the Styles screen draws on every card.
        public int styleSampleLevel;

        [Header("Frame rate")]
        // Applied at boot with vSync off; Unity's Android default without it is 30.
        public int targetFrameRate;

        // The stretch before each tip kept straight, so the arrowhead drawn over it points the way the line leaves.
        public float HeadStraight => Mathf.Clamp(arrowLength, 0f, LineShape.MaxHeadStraight);

        public float ClampLineWidth(float width)
        {
            return Mathf.Clamp(width, lineWidthMin, lineWidthMax);
        }

        // Starting values for a new asset; colours live in the style assets.
        void Reset()
        {
            rules = new RulesConfig { livesPerAttempt = 3 };
            progress = new ProgressConfig { startingHints = 3, hintCap = 10, stylesAtStart = 2 };
            ads = new AdConfig
            {
                interstitialAfterLevel = 10,
                levelsBetweenInterstitials = 4,
                secondsBetweenAds = 180f,
                hintsPerAd = 2,
                livesPerAd = 1,
                revivesPerAttempt = 1,
            };
            home = new HomeDecorConfig
            {
                knotWidth = 5,
                knotHeight = 4,
                knotDensity = 0.8,
                knotMinLength = 2,
                knotMaxLength = 5,
                knotTurnChance = 0.5,
                pauseSeconds = 1.6f,
                refillSeconds = 1.2f,
                fadeInSeconds = 0.6f,
                slideSpeed = 3f,
                fadeDistance = 0.8f,
                edgeStrength = 0.22f,
                driftCells = 0.12f,
                driftSeconds = 7f,
            };
            hitRadius = 0.6f;
            arcSegments = 8;
            lineWidthMin = 0.05f;
            lineWidthMax = 0.1f;
            arrowSize = 0.36f;
            arrowLength = 0.24f;
            arrowOutlineWidth = 0.03f;
            capVertices = 4;
            hintWidthScale = 1.6f;
            hintSeconds = 1.5f;
            slideSpeed = 4f;
            slideAcceleration = 30f;
            slideMargin = 0.5f;
            fadeDistance = 1.5f;
            lastSlideSlowdown = 2f;
            nudgeDistance = 0.25f;
            nudgeSeconds = 0.08f;
            shakeSeconds = 0.3f;
            shakeAmplitude = 0.08f;
            shakeCycles = 3;
            flashSeconds = 0.4f;
            flashCycles = 2;
            flashMinAlpha = 0.3f;
            flashWidthScale = 1.3f;
            zoomMax = 3f;
            scrollZoomStep = 1.1f;
            cameraMargin = 0.5f;
            topBarFraction = 0.1f;
            tapSlopFraction = 0.02f;
            maxTapSeconds = 0.5f;
            doubleTapSeconds = 0.3f;
            styleSampleLevel = 3;
            targetFrameRate = 60;
        }

        public void ApplyDefaults()
        {
            Reset();
        }
    }
}
