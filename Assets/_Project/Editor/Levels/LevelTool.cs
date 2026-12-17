using System;
using System.IO;
using Curlaway.Core;
using UnityEditor;
using UnityEngine;

namespace Curlaway.Editor.Levels
{
    public static class LevelTool
    {
        public const string ConfigPath = "Assets/_Project/Config/LevelGeneration.asset";
        public const string LevelsPath = "Assets/_Project/Levels/levels.json";
        public const string OnboardingPath = "Assets/_Project/Levels/onboarding.json";

        [Serializable]
        sealed class OnboardingFile
        {
            public Lesson[] lessons = new Lesson[0];
            public LevelData[] levels = new LevelData[0];
        }

        [MenuItem("Curlaway/Levels/Generate")]
        public static void Generate()
        {
            LevelSet set = BuildFromConfig(LoadOrCreateConfig());
            Directory.CreateDirectory(Path.GetDirectoryName(LevelsPath));
            File.WriteAllText(LevelsPath, ToJson(set));
            AssetDatabase.ImportAsset(LevelsPath);
            int total = 0;
            foreach (ChapterLevels chapter in set.chapters) total += chapter.levels.Length;
            Debug.Log("Generated " + total + " levels in " + set.chapters.Length + " chapters into " + LevelsPath);
        }

        // Command line: -executeMethod Curlaway.Editor.Levels.LevelTool.CIGenerate
        public static void CIGenerate()
        {
            try
            {
                Generate();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError(e);
                EditorApplication.Exit(1);
            }
        }

        // The hand-made onboarding levels open chapter 1; the rest comes from the config.
        public static LevelSet BuildFromConfig(LevelGenerationConfig config)
        {
            var onboarding = JsonUtility.FromJson<OnboardingFile>(File.ReadAllText(OnboardingPath));
            if (config.chapters.Length > 0)
            {
                config.chapters[0].fixedLevels = onboarding.levels;
                config.chapters[0].fixedLessons = onboarding.lessons;
            }
            return Catalog.Build(config.chapters, config.weights);
        }

        public static LevelGenerationConfig LoadOrCreateConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<LevelGenerationConfig>(ConfigPath);
            if (config != null) return config;
            config = ScriptableObject.CreateInstance<LevelGenerationConfig>();
            config.ApplyDefaults();
            Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath));
            // A folder made on disk is not an asset folder until Unity has seen it.
            AssetDatabase.Refresh();
            AssetDatabase.CreateAsset(config, ConfigPath);
            AssetDatabase.SaveAssets();
            return config;
        }

        public static string ToJson(LevelSet set)
        {
            return JsonUtility.ToJson(set, true);
        }

        public static LevelSet LoadShipped()
        {
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(LevelsPath);
            return asset == null ? null : JsonUtility.FromJson<LevelSet>(asset.text);
        }
    }
}
