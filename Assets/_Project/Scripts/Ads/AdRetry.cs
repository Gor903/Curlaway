using System;

namespace Curlaway.Ads
{
    // When to ask again after an ad failed to load: soon at first, then less often, and at once when the internet returns.
    public sealed class AdRetry
    {
        public const float FirstDelaySeconds = 15f;
        public const float LongestDelaySeconds = 300f;

        float nextDelay = FirstDelaySeconds;
        float remaining;
        bool waiting;
        bool wasOnline = true;

        // False while a retry is already waiting, so loads asked for in between never pile up extra timers.
        public bool TrySchedule(bool online)
        {
            if (waiting) return false;
            NoteConnection(online);
            waiting = true;
            remaining = nextDelay;
            nextDelay = Math.Min(nextDelay * 2f, LongestDelaySeconds);
            return true;
        }

        // Called while waiting; true once, when it is time to ask again.
        public bool Tick(float seconds, bool online)
        {
            if (!waiting) return false;
            remaining -= seconds;
            if (!NoteConnection(online) && remaining > 0f) return false;
            waiting = false;
            return true;
        }

        public void NoteLoaded()
        {
            nextDelay = FirstDelaySeconds;
        }

        // The long waits were earned offline, so they do not carry over: the first request after a reconnect can still fail.
        bool NoteConnection(bool online)
        {
            bool cameBack = online && !wasOnline;
            wasOnline = online;
            if (cameBack) nextDelay = FirstDelaySeconds;
            return cameBack;
        }
    }
}
