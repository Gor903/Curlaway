using System.Collections.Generic;
using Curlaway.Ads;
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

        // Tests swap the ad network and the store for fakes; null means AdMob and the phone's store on a phone, stand-ins in the editor.
        public static IAdService AdServiceOverride;
        public static IPurchaseService PurchaseServiceOverride;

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
        [SerializeField] ShopScreen shopScreen;
        [SerializeField] StyleCatalog styleCatalog;
        [SerializeField] StyleApplier styleApplier;

        LevelSet levelSet;
        Board styleSample;
        AudioService audio;
        HapticsService haptics;
        IHapticsDriver hapticsDriver;
        InterstitialPacing pacing;
        // Set once the store has shown the purchase this launch; a later answer without it is then not believed.
        bool removeAdsSeen;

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
        public ShopScreen ShopScreen => shopScreen;
        public int StyleIndex { get; private set; }
        public IAdService Ads { get; private set; }
        public IPurchaseService Store { get; private set; }

        void Start()
        {
            // Paced by the target, not the display: Samsung switches the panel between 30 and 120 Hz around ads.
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = config.targetFrameRate;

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
            Progress.StyleNames = styleCatalog.Names();
            audio = new AudioService(audioConfig, soundOutput, () => Progress.Data.sound);
            PickServices();
            haptics = new HapticsService(() => Progress.Data.haptics, hapticsDriver);
            Strings.SelectLanguage(Strings.Resolve(Progress.Data.language, SystemLanguageCode()));

            UiSkin.Apply(home.GetComponentInParent<Canvas>().rootCanvas.transform);
            home.PlayPressed += PlayNext;
            home.LevelsPressed += OpenLevels;
            home.StylesPressed += OpenStyles;
            home.ShopPressed += OpenShop;
            home.SettingsPressed += OpenSettings;
            levelsScreen.LevelPressed += OnLevelPressed;
            levelsScreen.BackPressed += GoHome;
            stylesScreen.StylePressed += OnStylePressed;
            stylesScreen.BackPressed += GoHome;
            settings.SoundPressed += ToggleSound;
            settings.HapticsPressed += ToggleHaptics;
            settings.LanguagePressed += CycleLanguage;
            settings.PrivacyPressed += ShowPrivacyPolicy;
            settings.AdChoicesPressed += ShowAdChoices;
            settings.BackPressed += GoHome;
            shopScreen.BuyPressed += BuyRemoveAds;
            shopScreen.RestorePressed += RestorePurchases;
            shopScreen.BackPressed += GoHome;
            game.ProgressChanged += SaveNow;
            game.HomeRequested += GoHome;
            game.LineRemoved += audio.LineRemoved;
            game.LineBlocked += OnLineBlocked;
            SetUpAds();

            LevelRef sampleAt = Progress.Locate(config.styleSampleLevel);
            styleSample = levelSet.chapters[sampleAt.Chapter].levels[sampleAt.Level].ToBoard();
            StyleIndex = StyleChoice.Resolve(styleCatalog.Names(), Progress.Data.chosenStyle, Progress.IsStyleUnlocked);
            ApplyStyle();

            GoHome();
        }

        void OnDestroy()
        {
            (hapticsDriver as System.IDisposable)?.Dispose();
            if (Ads != null) Ads.ReadinessChanged -= RefreshAdOffers;
            if (Store != null)
            {
                Store.RemoveAdsOwned -= OnRemoveAdsOwned;
                Store.Changed -= RefreshStoreOffer;
            }
        }

        // The one place that knows the platform; everything else talks to the interfaces.
        void PickServices()
        {
#if UNITY_IOS && !UNITY_EDITOR
            hapticsDriver = HapticsDriverOverride ?? new IosHapticsDriver();
#else
            hapticsDriver = HapticsDriverOverride ?? new AndroidHapticsDriver();
#endif
#if UNITY_IOS && !UNITY_EDITOR
            Ads = AdServiceOverride ?? new AdMobAdService(new IosTrackingPrompt());
            Store = PurchaseServiceOverride ?? new StorePurchaseService();
#elif UNITY_ANDROID && !UNITY_EDITOR
            Ads = AdServiceOverride ?? new AdMobAdService(new NoTrackingPrompt());
            Store = PurchaseServiceOverride ?? new StorePurchaseService();
#elif UNITY_EDITOR
            Ads = AdServiceOverride ?? new EditorAdService();
            Store = PurchaseServiceOverride ?? new EditorPurchaseService();
#else
            Ads = AdServiceOverride ?? new NullAdService();
            Store = PurchaseServiceOverride ?? new NullPurchaseService();
#endif
        }

        void SetUpAds()
        {
            pacing = new InterstitialPacing(config.ads);
            Ads.ReadinessChanged += RefreshAdOffers;
            Store.RemoveAdsOwned += OnRemoveAdsOwned;
            Store.Changed += RefreshStoreOffer;
            game.LevelCleared += _ => pacing.NoteLevelCleared();
            game.BeforeNext = BetweenLevels;
            game.HintAdRequested += WatchHintAd;
            game.ReviveAdRequested += WatchReviveAd;
            Ads.Init();
            Store.Init();
            if (Progress.Data.adsRemoved) Store.CheckRemoveAds(OnRemoveAdsChecked);
            RefreshAdOffers();
        }

        // The only place an interstitial can appear: between a cleared level and the next, when pacing allows.
        void BetweenLevels(System.Action proceed)
        {
            double now = Time.realtimeSinceStartupAsDouble;
            if (!pacing.ShouldShow(game.LevelIndex + 1, now, Progress.Data.adsRemoved))
            {
                proceed();
                return;
            }
            // With no ad ready the call below only drops an expired one, asks for a new one and moves on, so nothing counts as shown.
            if (Ads.IsInterstitialReady) pacing.NoteInterstitialShown(now);
            Ads.ShowInterstitial(proceed);
        }

        void WatchHintAd()
        {
            ShowRewarded(RewardedPlacement.Hint, () => game.GrantAdHints(config.ads.hintsPerAd));
        }

        void WatchReviveAd()
        {
            ShowRewarded(RewardedPlacement.ExtraLife, () => game.ReviveFromAd(config.ads.livesPerAd));
        }

        void WatchStyleAd(int index)
        {
            ShowRewarded(RewardedPlacement.UnlockStyle, () =>
            {
                if (Progress.GrantStyle(index)) ChooseStyle(index);
            });
        }

        void ShowRewarded(RewardedPlacement placement, System.Action reward)
        {
            // An expired ad still goes through, which is what gets it replaced.
            if (Ads.IsRewardedReady(placement)) pacing.NoteRewardedShown(Time.realtimeSinceStartupAsDouble);
            Ads.ShowRewarded(placement, earned =>
            {
                if (earned) reward();
                RefreshAdOffers();
            });
        }

        void RefreshAdOffers()
        {
            game.SetAdOffers(Ads.IsRewardedReady(RewardedPlacement.Hint), Ads.IsRewardedReady(RewardedPlacement.ExtraLife));
            if (router.Current == ScreenId.Styles) RefreshStyles();
            // The consent answer arrives with the ads and decides whether Settings offers the ad choices.
            if (router.Current == ScreenId.Settings) ShowSettingsValues();
        }

        void OnRemoveAdsOwned()
        {
            removeAdsSeen = true;
            if (Progress.Data.adsRemoved && Progress.Data.removeAdsMissing == 0) return;
            Progress.GrantRemoveAds();
            SaveNow();
            RefreshStoreOffer();
        }

        // A refund takes the purchase back out of the store, and the saved copy has to follow.
        void OnRemoveAdsChecked(bool listed)
        {
            if (listed)
            {
                OnRemoveAdsOwned();
                return;
            }
            if (removeAdsSeen) return;
            Progress.NoteRemoveAdsMissing();
            SaveNow();
            RefreshStoreOffer();
        }

        void RefreshStoreOffer()
        {
            if (router.Current == ScreenId.Shop) ShowShopValues();
        }

        void BuyRemoveAds()
        {
            if (!Progress.Data.adsRemoved) Store.BuyRemoveAds();
        }

        void RestorePurchases()
        {
            shopScreen.ShowMessage(null);
            Store.Restore(result =>
            {
                if (result == RestoreResult.NothingFound) shopScreen.ShowMessage(Strings.Key.RestoreNothing);
                else if (result == RestoreResult.Failed) shopScreen.ShowMessage(Strings.Key.RestoreFailed);
            });
        }

        // Tests swap this out, so a press never opens a real browser.
        public System.Action<string> OpenUrl { get; set; } = Application.OpenURL;

        void ShowPrivacyPolicy()
        {
            OpenUrl(AdSettings.PrivacyPolicyUrl);
        }

        void ShowAdChoices()
        {
            Ads.ShowPrivacyOptions();
        }

        void ShowShopValues()
        {
            shopScreen.Show(Progress.Data.adsRemoved, Store.CanBuy, Store.RemoveAdsPrice);
        }

        void ShowSettingsValues()
        {
            settings.Show(Progress.Data, Ads.PrivacyOptionsRequired);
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

        public void OpenShop()
        {
            router.Show(ScreenId.Shop);
            shopScreen.ShowMessage(null);
            ShowShopValues();
        }

        public void OpenSettings()
        {
            router.Show(ScreenId.Settings);
            ShowSettingsValues();
        }

        public void GoHome()
        {
            home.ShowNextLevel(Progress.NextLevel);
            router.Show(ScreenId.Home);
        }

        // Android Back arrives as Escape; Home is the root, so Back there leaves the app.
        public void Back()
        {
            if (router.Current == ScreenId.Home) Quit();
            else GoHome();
        }

        // Tests swap this out: Application.Quit does nothing in the editor, so they could not see it.
        public System.Action QuitApp { get; set; } = Application.Quit;

        public void Quit()
        {
            SaveNow();
            QuitApp();
        }

        void OnLineBlocked()
        {
            audio.Blocked();
            haptics.Buzz(audioConfig.blockedBuzzMilliseconds, audioConfig.blockedBuzzAmplitude);
        }

        // A locked style takes a press only when an unlock ad is ready.
        void OnStylePressed(int index)
        {
            if (Progress.IsStyleUnlocked(index)) ChooseStyle(index);
            else WatchStyleAd(index);
        }

        void ApplyStyle()
        {
            StyleAsset style = styleCatalog[StyleIndex];
            styleApplier.Apply(style);
            game.View.SetStyle(style);
            home.ShowStyle(style, config);
            soundOutput.SetTimbre(StyleTimbres.For(style.Name));
        }

        void RefreshStyles()
        {
            stylesScreen.Show(styleCatalog, Progress, StyleIndex, styleSample, Ads.IsRewardedReady(RewardedPlacement.UnlockStyle));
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
            ShowSettingsValues();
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
