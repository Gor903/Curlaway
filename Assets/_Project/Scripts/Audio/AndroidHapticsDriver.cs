using System;
using UnityEngine;

namespace Curlaway.Audio
{
    // Short ticks through VibrationEffect (the minimum SDK is 26); a no-op off Android and on devices with no vibrator.
    public sealed class AndroidHapticsDriver : IHapticsDriver, IDisposable
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        AndroidJavaObject vibrator;
        AndroidJavaClass effectClass;

        public AndroidHapticsDriver()
        {
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                }
                effectClass = new AndroidJavaClass("android.os.VibrationEffect");
            }
            catch
            {
                // A device without a vibrator is not an error; haptics just do nothing.
                Dispose();
            }
        }
#endif

        public void Vibrate(long milliseconds, int amplitude)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (vibrator == null || effectClass == null) return;
            try
            {
                // The call boxes its two arguments; only the JNI effect object is disposed per buzz.
                using (var effect = effectClass.CallStatic<AndroidJavaObject>("createOneShot", milliseconds, amplitude))
                {
                    vibrator.Call("vibrate", effect);
                }
            }
            catch
            {
                // Haptics are decoration, never a failure path.
            }
#endif
        }

        public void Dispose()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            vibrator?.Dispose();
            effectClass?.Dispose();
            vibrator = null;
            effectClass = null;
#endif
        }
    }
}
