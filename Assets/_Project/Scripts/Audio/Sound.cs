namespace Curlaway.Audio
{
    public enum Sound
    {
        Tone,
        Blocked,
        Chord,
    }

    public interface ISoundOutput
    {
        void Play(Sound sound, float pitch, float volume);
    }
}
