using System;
using System.IO;
using Curlaway.Ads;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Curlaway.Editor
{
    // Ad network IDs never enter the repo: each build writes them from env vars into gitignored assets.
    public sealed class AdIdsBuildStep : IPreprocessBuildWithReport
    {
        const string IdsPath = "Assets/Resources/" + AdSettings.ResourceName + ".json";
        const string PluginSettingsPath = "Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset";
        const string PluginSettingsType = "GoogleMobileAds.Editor.GoogleMobileAdsSettings, GoogleMobileAds.Editor";
        const string PluginAndroidAppIdField = "adMobAndroidAppId";
        const string PluginIosAppIdField = "adMobIOSAppId";
        public const string PluginTrackingField = "userTrackingUsageDescription";

        // Before the plugin's manifest step (order 0), which reads the app ID written here.
        public int callbackOrder => -10;

        public static bool HasLiveIds(AdIds ids) => AdSettings.HasLiveIds(Environment.GetEnvironmentVariable, ids);

        public void OnPreprocessBuild(BuildReport report) => Write(report.summary.platform);

        static void Write(BuildTarget target)
        {
            AdIds platform = target == BuildTarget.iOS ? AdIds.Ios : AdIds.Android;
            AdSettings ids = AdSettings.FromEnvironment(Environment.GetEnvironmentVariable, platform);
            Directory.CreateDirectory(Path.GetDirectoryName(IdsPath));
            File.WriteAllText(IdsPath, JsonUtility.ToJson(ids));
            AssetDatabase.ImportAsset(IdsPath);

            SetPluginField(target == BuildTarget.iOS ? PluginIosAppIdField : PluginAndroidAppIdField,
                AdSettings.AppIdFrom(Environment.GetEnvironmentVariable, platform));
            // The plugin copies this into Info.plist as NSUserTrackingUsageDescription.
            if (target == BuildTarget.iOS) SetPluginField(PluginTrackingField, AdSettings.TrackingUsageDescription);
        }

        public static bool PluginHasField(string fieldName)
        {
            ScriptableObject settings = ScriptableObject.CreateInstance(Type.GetType(PluginSettingsType, true));
            try
            {
                return new SerializedObject(settings).FindProperty(fieldName) != null;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(settings);
            }
        }

        // The plugin's settings class is internal, so its fields are set through serialization.
        static void SetPluginField(string fieldName, string value)
        {
            var settings = AssetDatabase.LoadAssetAtPath<ScriptableObject>(PluginSettingsPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance(Type.GetType(PluginSettingsType, true));
                Directory.CreateDirectory(Path.GetDirectoryName(PluginSettingsPath));
                AssetDatabase.CreateAsset(settings, PluginSettingsPath);
            }

            var serialized = new SerializedObject(settings);
            SerializedProperty field = serialized.FindProperty(fieldName)
                ?? throw new BuildFailedException($"Google Mobile Ads settings have no '{fieldName}' field; the plugin changed.");
            field.stringValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }
    }
}
