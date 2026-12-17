using Curlaway.Audio;

namespace Curlaway.Tests.PlayMode
{
    public sealed class FakeHapticsDriver : IHapticsDriver
    {
        public int Calls;
        public long LastMs;

        public void Vibrate(long milliseconds, int amplitude)
        {
            Calls++;
            LastMs = milliseconds;
        }
    }
}
