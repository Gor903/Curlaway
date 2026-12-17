namespace Curlaway.Editor
{
    /// <summary>How the game handles rotation. Decided before the UI is built.</summary>
    public enum ReleaseOrientation
    {
        Portrait,
        Landscape,
        Auto        // both ways; the UI has to work at every aspect ratio
    }

    /// <summary>
    /// The single source of truth for everything the release build depends on.
    /// These are the values Apply writes and Verify checks, so the two can never
    /// drift apart.
    /// </summary>
    public static class ReleaseSettings
    {
        // Irreversible once published — confirm with a human before first upload.
        public const string ApplicationId = "com.gor903.curlaway";
        public const string ProductName = "Curlaway";
        public const string CompanyName = "Gor903";

        /// <summary>Shown to users. The version code is the one the store orders by.</summary>
        public const string VersionName = "1.0.0";

        /// <summary>
        /// Android 8.0. Not a preference: Unity 6000.6's AndroidSdkVersions enum
        /// starts at 26, so a lower value is silently clamped rather than
        /// rejected. Adaptive icons are native from here.
        /// </summary>
        public const int MinSdk = 26;
        public const int TargetSdk = 36;     // Play rejects new submissions below this since 31 August 2026

        /// <summary>
        /// Reversible on paper, expensive in practice: it decides the whole UI
        /// layout and the aspect ratio every store screenshot is taken at.
        /// </summary>
        public const ReleaseOrientation Orientation = ReleaseOrientation.Portrait;

        /// <summary>
        /// Exactly the scenes that ship, in build order — the first one loads at
        /// launch. A single-scene game lists one; a level-based game lists all of
        /// them. Verify fails on any difference in either direction, so a sample
        /// scene that sneaks into the list blocks the build instead of shipping.
        /// </summary>
        public static readonly string[] ScenePaths =
        {
            "Assets/_Project/Scenes/Game.unity",
        };

        /// <summary>
        /// Lives in Assets/Plugins/Android. Its absence is a build-blocking
        /// problem, not a warning: deleting it silently changes the permission
        /// set the store shows users.
        /// </summary>
        public const string ManifestPath = "Assets/Plugins/Android/AndroidManifest.xml";

        /// <summary>The only permissions the manifest may declare.</summary>
        public static readonly string[] Permissions =
        {
            "android.permission.VIBRATE",
        };

        /// <summary>Permissions Unity adds on its own that the manifest must strip.</summary>
        public static readonly string[] RemovedPermissions =
        {
            "android.permission.INTERNET",
            "android.permission.ACCESS_NETWORK_STATE",
        };

        /// <summary>
        /// The activity the manifest must declare. Paired with the GameActivity
        /// application entry; switching that player setting changes this too.
        /// </summary>
        public const string ActivityClass = "com.unity3d.player.UnityPlayerGameActivity";

        public const string IconPath = "Assets/_Project/Art/Generated/icon_1024.png";
        public const string AdaptiveForegroundPath = "Assets/_Project/Art/Generated/icon_fg.png";
        public const string AdaptiveBackgroundPath = "Assets/_Project/Art/Generated/icon_bg.png";

        public const string OutputDirectory = "Build";
        public const string BundleName = "curlaway.aab";

        // Signing comes from the environment; these are only the variable names.
        public const string EnvKeystore = "CURLAWAY_KEYSTORE";
        public const string EnvKeystorePass = "CURLAWAY_KEYSTORE_PASS";
        public const string EnvKeyAlias = "CURLAWAY_KEY_ALIAS";
        public const string EnvKeyPass = "CURLAWAY_KEY_PASS";

        /// <summary>
        /// False while the shipping build contains no ad SDK. A game that opens
        /// no socket must not declare INTERNET: it would contradict the privacy
        /// policy and the data-safety form, and users would see a permission the
        /// game never uses.
        ///
        /// Adding an ad SDK flips four things together, and they must move
        /// together or the build is dishonest: this constant, <see cref="RemovedPermissions"/>,
        /// the <c>tools:node="remove"</c> entry in the custom manifest, and the
        /// data-safety answers in the submission pack.
        /// </summary>
        public const bool RequiresInternet = false;
    }
}
