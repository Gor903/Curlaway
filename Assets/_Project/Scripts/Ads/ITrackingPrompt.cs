using System;

namespace Curlaway.Ads
{
    // Asked once consent allows ads and before the first request; onDone always runs, whatever the player answers.
    public interface ITrackingPrompt
    {
        void Ask(Action onDone);
    }

    // Android has no such prompt.
    public sealed class NoTrackingPrompt : ITrackingPrompt
    {
        public void Ask(Action onDone) => onDone?.Invoke();
    }
}
