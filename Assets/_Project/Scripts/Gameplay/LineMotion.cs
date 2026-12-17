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

        // Seconds the uniform-acceleration slide takes to cover travel; the eased slide uses it as its length.
        public static float SlideDuration(float travel, float v, float a)
        {
            if (travel <= 0f) return 0f;
            if (a <= 0f) return travel / v;
            return (-v + Mathf.Sqrt(v * v + 2f * a * travel)) / a;
        }

        // The slide's length, stretched for the last line of a level.
        public static float SlideDurationFor(float travel, GameplayConfig cfg, bool last)
        {
            return SlideDuration(travel, cfg.slideSpeed, cfg.slideAcceleration) * (last ? cfg.lastSlideSlowdown : 1f);
        }

        // Distance along the track at time t when the style's curve shapes progress over the duration.
        public static float EasedSlide(float t, float duration, float travel, AnimationCurve easing)
        {
            if (t <= 0f) return 0f;
            if (t >= duration || duration <= 0f) return travel;
            return Mathf.Clamp01(easing.Evaluate(t / duration)) * travel;
        }

        // 0 to 1 and back to 0 once per cycle, so a blink starts and ends at rest.
        public static float Blink(float t, float duration, int cycles)
        {
            if (t <= 0f || t >= duration || cycles < 1) return 0f;
            return 0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * cycles * t / duration);
        }

        // 0 to 1 and back to 0 over the duration.
        public static float FlashBlend(float t, float dur)
        {
            if (t <= 0f || t >= dur) return 0f;
            return 1f - Mathf.Abs(2f * t / dur - 1f);
        }
    }
}
