namespace Curlaway.Audio
{
    public interface IHapticsDriver
    {
        void Vibrate(long milliseconds, int amplitude);
    }
}
