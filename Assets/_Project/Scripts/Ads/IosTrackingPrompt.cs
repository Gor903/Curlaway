using System;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
using AOT;
#endif

namespace Curlaway.Ads
{
    // Apple's App Tracking Transparency prompt. The OS shows it once per install and answers at once afterwards.
    public sealed class IosTrackingPrompt : ITrackingPrompt
    {
#if UNITY_IOS && !UNITY_EDITOR
        delegate void Answered();

        static Action pending;

        [DllImport("__Internal")]
        static extern void CurlawayAskTracking(Answered answered);

        // IL2CPP can only hand native code a static method.
        [MonoPInvokeCallback(typeof(Answered))]
        static void OnAnswered()
        {
            Action done = pending;
            pending = null;
            done?.Invoke();
        }
#endif

        public void Ask(Action onDone)
        {
#if UNITY_IOS && !UNITY_EDITOR
            pending = onDone;
            CurlawayAskTracking(OnAnswered);
#else
            onDone?.Invoke();
#endif
        }
    }
}
