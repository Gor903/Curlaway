using UnityEngine;

namespace Curlaway.Gameplay
{
    // Pure curves behind the line animations, so they can be tested without a scene.
    public static class LineMotion
    {
        public static float SlideDistance(float t, float v, float a)
        {
            return v * t + 0.5f * a * t * t;
        }

        public static float FadeAlpha(float s, float travel, float fadeDist)
        {
            if (s >= travel) return 0f;
            if (fadeDist <= 0f) return 1f;
            return Mathf.Clamp01((travel - s) / fadeDist);
        }

        public static float NudgeDuration(GameplayConfig cfg)
        {
            return cfg.nudgeSeconds + cfg.shakeSeconds;
        }

        // Offset toward the blocker: eases out to the nudge distance, then settles back to zero with a decaying shake.
        public static float NudgeOffset(float t, GameplayConfig cfg)
        {
            if (t <= 0f) return 0f;
            if (t < cfg.nudgeSeconds) return cfg.nudgeDistance * (t / cfg.nudgeSeconds);
            float u = (t - cfg.nudgeSeconds) / cfg.shakeSeconds;
            if (u >= 1f) return 0f;
            float decay = 1f - u;
            return cfg.nudgeDistance * decay + cfg.shakeAmplitude * Mathf.Sin(2f * Mathf.PI * cfg.shakeCycles * u) * decay;
        }

        // 0 to 1 and back to 0 over the duration.
        public static float FlashBlend(float t, float dur)
        {
            if (t <= 0f || t >= dur) return 0f;
            return 1f - Mathf.Abs(2f * t / dur - 1f);
        }
    }
}
