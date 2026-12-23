using System;

namespace Curlaway.Ads
{
    // When to ask again after an ad failed to load: soon at first, then less often, with never more than one retry waiting.
    public sealed class AdRetry
    {
        public const float FirstDelaySeconds = 15f;
        public const float LongestDelaySeconds = 300f;

        float nextDelay = FirstDelaySeconds;
        bool waiting;

        // False while a retry is already waiting, so loads asked for in between never pile up extra timers.
        public bool TrySchedule(out float delaySeconds)
        {
            delaySeconds = nextDelay;
            if (waiting) return false;
            waiting = true;
            nextDelay = Math.Min(nextDelay * 2f, LongestDelaySeconds);
            return true;
        }

        public void NoteWaitOver()
        {
            waiting = false;
        }

        public void NoteLoaded()
        {
            nextDelay = FirstDelaySeconds;
        }
    }
}
