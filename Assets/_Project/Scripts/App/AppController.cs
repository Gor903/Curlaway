using System.Collections.Generic;
using Curlaway.Audio;
using Curlaway.Core;
using Curlaway.Gameplay;
using Curlaway.Save;
using Curlaway.Themes;
using Curlaway.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Curlaway.App
{
    // Owns the level set, the player's progress and the save, and moves between screens.
    public sealed class AppController : MonoBehaviour
    {
        const string SaveFileName = "save.json";

        // Tests point the save at a temp file; null means the real per-user path.
        public static string SavePathOverride;

        // Tests swap the vibration driver for a fake; null means the platform one.
        public static IHapticsDriver HapticsDriverOverride;

        [SerializeField] GameplayConfig config;
        [SerializeField] AudioConfig audioConfig;
        [SerializeField] AudioSourcePool soundOutput;
        [SerializeField] TextAsset levels;
        [SerializeField] GameController game;
        [SerializeField] ScreenRouter router;
        [SerializeField] HomeScreen home;
        [SerializeField] LevelsScreen levelsScreen;
        [SerializeField] SettingsScreen settings;
        [SerializeField] StylesScreen stylesScreen;
        [SerializeField] StyleCatalog styleCatalog;
        [SerializeField] StyleApplier styleApplier;

        LevelSet levelSet;
        Board styleSample;
        AudioService audio;
        HapticsService haptics;
        IHapticsDriver hapticsDriver;

        public Progress Progress { get; private set; }
        public SaveService<SaveData> Save { get; private set; }
        public GameController Game => game;
        public AudioSourcePool SoundOutput => soundOutput;
        public AudioConfig AudioConfig => audioConfig;
        public ScreenRouter Router => router;
        public HomeScreen Home => home;
        public LevelsScreen LevelsScreen => levelsScreen;
        public SettingsScreen Settings => settings;
        public StylesScreen StylesScreen => stylesScreen;
        public int StyleIndex { get; private set; }

        void Start()
        {
            levelSet = JsonUtility.FromJson<LevelSet>(levels.text);
            var sizes = new List<int>();
            int total = 0;
            foreach (ChapterLevels chapter in levelSet.chapters)
            {
                sizes.Add(chapter.levels.Length);
                total += chapter.levels.Length;
            }

            string path = SavePathOverride ?? SaveService<SaveData>.DefaultPath(SaveFileName);
            Save = new SaveService<SaveData>(path, d => SaveRules.Normalise(d, config.progress, total));
            Progress = new Progress(Save.Data, config.progress, sizes);
#if UNITY_EDITOR
            // Curlaway > Dev > Unlock All Styles; compiled out of builds.
            Progress.UnlockAllStyles = UnityEditor.EditorPrefs.GetBool(DevPrefs.UnlockAllStyles, false);
            GameController.DevLevelOverride = null;
            if (UnityEditor.EditorPrefs.GetBool(DevPrefs.HeavyLevel, false))
            {
                var heavy = UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>(DevPrefs.HeavyLevelPath);
                if (heavy != null) GameController.DevLevelOverride = JsonUtility.FromJson<LevelData>(heavy.text);
            }
#endif
            Save.Data = Progress.Data;
            audio = new AudioService(audioConfig, soundOutput, () => Progress.Data.sound);
            hapticsDriver = HapticsDriverOverride ?? new AndroidHapticsDriver();
            haptics = new HapticsService(() => Progress.Data.haptics, hapticsDriver);
            Strings.SelectLanguage(Strings.Resolve(Progress.Data.language, SystemLanguageCode()));

            UiSkin.Apply(home.GetComponentInParent<Canvas>().rootCanvas.transform);
            home.PlayPressed += PlayNext;
            home.LevelsPressed += OpenLevels;
            home.StylesPressed += OpenStyles;
            home.SettingsPressed += OpenSettings;
            levelsScreen.LevelPressed += OnLevelPressed;
            levelsScreen.BackPressed += GoHome;
            stylesScreen.StylePressed += OnStylePressed;
            stylesScreen.BackPressed += GoHome;
            settings.SoundPressed += ToggleSound;
            settings.HapticsPressed += ToggleHaptics;
            settings.LanguagePressed += CycleLanguage;
            settings.BackPressed += GoHome;
            game.ProgressChanged += SaveNow;
            game.HomeRequested += GoHome;
            game.LineRemoved += audio.LineRemoved;
            game.LineBlocked += OnLineBlocked;

            LevelRef sampleAt = Progress.Locate(config.styleSampleLevel);
            styleSample = levelSet.chapters[sampleAt.Chapter].levels[sampleAt.Level].ToBoard();
            StyleIndex = StyleChoice.Resolve(styleCatalog.Names(), Progress.Data.chosenStyle, Progress.IsStyleUnlocked);
            ApplyStyle();

            router.Show(ScreenId.Home);
        }

        void OnDestroy()
        {
            (hapticsDriver as System.IDisposable)?.Dispose();
        }

        void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) Back();
        }

        public bool OpenLevel(int index)
        {
            if (index < 0 || index >= Progress.LevelCount || !Progress.IsUnlocked(index)) return false;
            router.Show(ScreenId.Game);
            game.Begin(levelSet, Progress, index);
            return true;
        }

        public void PlayNext()
        {
            OpenLevel(Progress.NextLevel);
        }

        public void OpenLevels()
        {
            router.Show(ScreenId.Levels);
            levelsScreen.Show(Progress, Progress.Locate(Progress.NextLevel).Chapter);
        }

        public void OpenStyles()
        {
            router.Show(ScreenId.Styles);
            RefreshStyles();
        }

        // False when the style is locked or unknown, so a stray press can never change the look.
        public bool ChooseStyle(int index)
        {
            if (index < 0 || index >= styleCatalog.Count || !Progress.IsStyleUnlocked(index)) return false;
            StyleIndex = index;
            Progress.Data.chosenStyle = styleCatalog[index].Name;
            ApplyStyle();
            audio.Preview();
            SaveNow();
            RefreshStyles();
            return true;
        }

        public void OpenSettings()
        {
            router.Show(ScreenId.Settings);
            settings.Show(Progress.Data);
        }

        public void GoHome()
        {
            router.Show(ScreenId.Home);
        }

        // Android Back arrives as Escape; Home is the root, so Back there leaves the app.
        public void Back()
        {
            if (router.Current == ScreenId.Home) Application.Quit();
            else GoHome();
        }

        void OnLineBlocked()
        {
            audio.Blocked();
            haptics.Buzz(audioConfig.blockedBuzzMilliseconds, audioConfig.blockedBuzzAmplitude);
        }

        void OnStylePressed(int index)
        {
            ChooseStyle(index);
        }

        void ApplyStyle()
        {
            StyleAsset style = styleCatalog[StyleIndex];
            styleApplier.Apply(style);
            game.View.SetStyle(style);
            soundOutput.SetTimbre(StyleTimbres.For(style.Name));
        }

        void RefreshStyles()
        {
            stylesScreen.Show(styleCatalog, Progress, StyleIndex, styleSample);
        }

        void OnLevelPressed(int index)
        {
            OpenLevel(index);
        }

        void ToggleSound()
        {
            Progress.Data.sound = !Progress.Data.sound;
            SettingChanged();
        }

        void ToggleHaptics()
        {
            Progress.Data.haptics = !Progress.Data.haptics;
            SettingChanged();
        }

        void CycleLanguage()
        {
            Progress.Data.language = Strings.NextChoice(Progress.Data.language);
            Strings.SelectLanguage(Strings.Resolve(Progress.Data.language, SystemLanguageCode()));
            SettingChanged();
        }

        void SettingChanged()
        {
            SaveNow();
            settings.Show(Progress.Data);
        }

        void SaveNow()
        {
            Save.Save();
        }

        static string SystemLanguageCode()
        {
            return Application.systemLanguage == SystemLanguage.Russian ? Strings.Lang_Russian : Strings.Lang_English;
        }
    }
}
