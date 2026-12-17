namespace Curlaway.App
{
    // Editor preference keys for development switches; read only inside UNITY_EDITOR blocks.
    public static class DevPrefs
    {
        public const string UnlockAllStyles = "Curlaway.Dev.UnlockAllStyles";
        public const string HeavyLevel = "Curlaway.Dev.HeavyLevel";
        // A 24x36 full knot board, far past the shipped 17x25, for stress-testing play and performance.
        public const string HeavyLevelPath = "Assets/_Project/Levels/Dev/heavy.json";
    }
}
