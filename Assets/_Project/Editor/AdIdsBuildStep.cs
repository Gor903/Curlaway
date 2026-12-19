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
        const string PluginAppIdField = "adMobAndroidAppId";

        // Before the plugin's manifest step (order 0), which reads the app ID written here.
        public int callbackOrder => -10;

        public static bool HasLiveIds => AdSettings.HasLiveIds(Environment.GetEnvironmentVariable);

        public void OnPreprocessBuild(BuildReport report) => Write();

        public static void Write()
        {
            AdSettings ids = AdSettings.FromEnvironment(Environment.GetEnvironmentVariable);
            Directory.CreateDirectory(Path.GetDirectoryName(IdsPath));
            File.WriteAllText(IdsPath, JsonUtility.ToJson(ids));
            AssetDatabase.ImportAsset(IdsPath);

            SetPluginAppId(AdSettings.AppIdFrom(Environment.GetEnvironmentVariable));
        }

        // The plugin's settings class is internal, so its one field is set through serialization.
        static void SetPluginAppId(string appId)
        {
            var settings = AssetDatabase.LoadAssetAtPath<ScriptableObject>(PluginSettingsPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance(Type.GetType(PluginSettingsType, true));
                Directory.CreateDirectory(Path.GetDirectoryName(PluginSettingsPath));
                AssetDatabase.CreateAsset(settings, PluginSettingsPath);
            }

            var serialized = new SerializedObject(settings);
            SerializedProperty field = serialized.FindProperty(PluginAppIdField)
                ?? throw new BuildFailedException($"Google Mobile Ads settings have no '{PluginAppIdField}' field; the plugin changed.");
            field.stringValue = appId;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }
    }
}
