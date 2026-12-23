#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Curlaway.Audio
{
    // Short taps through UIImpactFeedbackGenerator; a no-op off iOS. Apple picks the length, so only the strength carries over.
    public sealed class IosHapticsDriver : IHapticsDriver
    {
#if UNITY_IOS && !UNITY_EDITOR
        const float MaxAmplitude = 255f;

        [DllImport("__Internal")]
        static extern void CurlawayImpact(float intensity);
#endif

        public void Vibrate(long milliseconds, int amplitude)
        {
#if UNITY_IOS && !UNITY_EDITOR
            CurlawayImpact(amplitude / MaxAmplitude);
#endif
        }
    }
}
