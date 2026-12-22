using System;
using System.IO;
using Curlaway.App;
using Curlaway.Audio;
using Curlaway.Core;
using Curlaway.Editor.Styles;
using Curlaway.Gameplay;
using Curlaway.Themes;
using Curlaway.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Curlaway.Editor
{
    // Rebuilds the objects in Game.unity from code, so the scene never has to be hand-wired and the same run gives the same scene.
    public static class SceneBuilder
    {
        const string ScenePath = "Assets/_Project/Scenes/Game.unity";
        const string ConfigPath = "Assets/_Project/Config/Gameplay.asset";
        const string AudioConfigPath = "Assets/_Project/Config/Audio.asset";
        const string MaterialPath = "Assets/_Project/Art/Materials/Line.mat";
        const string LevelsPath = "Assets/_Project/Levels/levels.json";
        const string LineShader = "Universal Render Pipeline/2D/Sprite-Unlit-Default";
        const string FontName = "LegacyRuntime.ttf";
        static readonly string[] OwnedRoots = { "Game", "App", "UI", "EventSystem" };
        static readonly Vector2 ReferenceResolution = new Vector2(1080, 1920);
        const float CameraDepth = -10f;
        const int LabelFontSize = 56;
        const int ButtonFontSize = 52;
        const int PanelFontSize = 84;
        const float PanelAlpha = 0.94f;
        const string KnobPath = "UI/Skin/Knob.psd";
        const int GridColumns = 5;
        const float GridCell = 150f;
        const float GridSpacing = 20f;
        const float OpenCellAlpha = 0.6f;
        const float PointerSize = 120f;
        const int StyleColumns = 3;
        const float CardWidth = 300f;
        const float CardHeight = 420f;
        const float CardSpacing = 30f;
        const int CardFontSize = 40;
        const int CardFontMinSize = 20;
        const float LockedCardAlpha = 0.35f;
        const float PillRadius = 127f;
        // The middle of the title row, as a fraction of the screen's height.
        const float HeaderCentre = 0.93f;
        // Canvas units: at least 44 pt on the narrowest phones, where a point is about 3 units.
        const float BackTapSize = 144f;
        const float BackInset = 12f;
        const int ShopTitleFontSize = 76;
        const int ShopBodyFontSize = 48;
        const int ShopSmallFontSize = 40;
        const float ShopCardRadius = 84f;
        const float ShopCardAlpha = 0.25f;
        const float ShopQuietAlpha = 0.65f;
        const float BackdropDepth = 20f;
        const int BackdropSortingOrder = -100;

        [MenuItem("Curlaway/Build Game Scene")]
        public static void Build()
        {
            // Opening a scene unloads unused assets, so the assets are loaded after it or they arrive destroyed.
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            StyleCatalog catalog = StyleBuilder.Build();
            StyleAsset style = catalog.styles[0];
            GameplayConfig config = LoadOrCreateConfig();
            AudioConfig audioConfig = LoadOrCreateAudioConfig();
            Material material = LoadOrCreateMaterial();
            var levels = AssetDatabase.LoadAssetAtPath<TextAsset>(LevelsPath);
            if (levels == null) throw new InvalidOperationException("Missing " + LevelsPath + "; generate the levels first.");

            foreach (GameObject root in scene.GetRootGameObjects())
                if (Array.IndexOf(OwnedRoots, root.name) >= 0) Object.DestroyImmediate(root);

            Camera camera = SetUpCamera(style);
            SpriteRenderer backdrop = BuildBackdrop(camera, material, style);
            var boardCamera = EnsureComponent<BoardCamera>(camera.gameObject);
            Set(boardCamera, "config", config);

            var game = new GameObject("Game");
            var view = game.AddComponent<BoardView>();
            Set(view, "config", config);
            Set(view, "lineMaterial", material);
            var input = game.AddComponent<GestureInput>();
            Set(input, "config", config);
            Set(input, "boardCamera", boardCamera);

            UiParts ui = BuildUi(config, style);
            BuildEventSystem();

            var controller = game.AddComponent<GameController>();
            Set(controller, "config", config);
            Set(controller, "view", view);
            Set(controller, "boardCamera", boardCamera);
            Set(controller, "input", input);
            Set(controller, "hud", ui.Hud);
            Set(controller, "pointer", ui.Pointer);
            Set(ui.Pointer, "boardCamera", boardCamera);

            var app = new GameObject("App");
            var router = app.AddComponent<ScreenRouter>();
            Set(router, "home", ui.Home.gameObject);
            Set(router, "levels", ui.Levels.gameObject);
            Set(router, "game", ui.Hud.gameObject);
            Set(router, "settings", ui.Settings.gameObject);
            Set(router, "styles", ui.Styles.gameObject);
            Set(router, "shop", ui.Shop.gameObject);
            Set(router, "gameWorld", game);
            var appController = app.AddComponent<AppController>();
            Set(appController, "config", config);
            Set(appController, "audioConfig", audioConfig);
            var soundOutput = app.AddComponent<AudioSourcePool>();
            Set(soundOutput, "config", audioConfig);
            Set(appController, "soundOutput", soundOutput);
            Set(appController, "levels", levels);
            Set(appController, "game", controller);
            Set(appController, "router", router);
            Set(appController, "home", ui.Home);
            Set(appController, "levelsScreen", ui.Levels);
            Set(appController, "settings", ui.Settings);
            Set(appController, "stylesScreen", ui.Styles);
            Set(appController, "shopScreen", ui.Shop);
            Set(appController, "styleCatalog", catalog);
            var applier = app.AddComponent<StyleApplier>();
            Set(applier, "boardCamera", camera);
            Set(applier, "backdrop", backdrop);
            Set(applier, "uiRoot", ui.Root);
            Set(appController, "styleApplier", applier);

            // Home opens first; the screens and the board world are switched on by the router.
            ui.Levels.gameObject.SetActive(false);
            ui.Settings.gameObject.SetActive(false);
            ui.Styles.gameObject.SetActive(false);
            ui.Shop.gameObject.SetActive(false);
            ui.Hud.gameObject.SetActive(false);
            game.SetActive(false);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save " + ScenePath);
        }

        // Entry point for -executeMethod; a nonzero exit code tells the caller the scene was not built.
        public static void CIBuild()
        {
            try
            {
                Build();
                Debug.Log("[SceneBuilder] Game scene built.");
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        static GameplayConfig LoadOrCreateConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameplayConfig>(ConfigPath);
            if (config != null) return config;
            config = ScriptableObject.CreateInstance<GameplayConfig>();
            config.ApplyDefaults();
            EnsureFolder(ConfigPath);
            AssetDatabase.CreateAsset(config, ConfigPath);
            return config;
        }

        static AudioConfig LoadOrCreateAudioConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<AudioConfig>(AudioConfigPath);
            if (config != null) return config;
            config = ScriptableObject.CreateInstance<AudioConfig>();
            config.ApplyDefaults();
            EnsureFolder(AudioConfigPath);
            AssetDatabase.CreateAsset(config, AudioConfigPath);
            return config;
        }

        static Material LoadOrCreateMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material != null) return material;
            Shader shader = Shader.Find(LineShader);
            if (shader == null) throw new InvalidOperationException("Shader not found: " + LineShader);
            material = new Material(shader) { name = "Line" };
            EnsureFolder(MaterialPath);
            AssetDatabase.CreateAsset(material, MaterialPath);
            return material;
        }

        static void EnsureFolder(string assetPath)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(assetPath));
            AssetDatabase.Refresh();
        }

        static Camera SetUpCamera(StyleAsset style)
        {
            Camera camera = Camera.main;
            if (camera == null) throw new InvalidOperationException("Game scene has no Main Camera.");
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = style.Background;
            // 4x MSAA from the URP asset smooths the thin lines' and chevrons' edges.
            camera.allowMSAA = true;
            // A 2D unlit board needs no HDR, and LDR targets are cheaper on phones.
            camera.allowHDR = false;
            camera.transform.position = new Vector3(0f, 0f, CameraDepth);
            camera.transform.rotation = Quaternion.identity;
            return camera;
        }

        // The pattern behind the board; rebuilt on every run so reruns never stack a second one.
        static SpriteRenderer BuildBackdrop(Camera camera, Material material, StyleAsset style)
        {
            Transform old = camera.transform.Find("Backdrop");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var go = new GameObject("Backdrop");
            go.transform.SetParent(camera.transform, false);
            go.transform.localPosition = new Vector3(0f, 0f, BackdropDepth);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sharedMaterial = material;
            renderer.sprite = style.backdrop;
            renderer.sortingOrder = BackdropSortingOrder;
            var backdrop = go.AddComponent<Backdrop>();
            Set(backdrop, "view", camera);
            return renderer;
        }

        sealed class UiParts
        {
            public Transform Root;
            public StylesScreen Styles;
            public HomeScreen Home;
            public LevelsScreen Levels;
            public ShopScreen Shop;
            public SettingsScreen Settings;
            public Hud Hud;
            public OnboardingPointer Pointer;
        }

        static UiParts BuildUi(GameplayConfig config, StyleAsset style)
        {
            var canvasObject = new GameObject("UI", typeof(RectTransform));
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasObject.AddComponent<GraphicRaycaster>();

            Font font = Resources.Load<Font>(UiSkin.FontResource) ?? Resources.GetBuiltinResource<Font>(FontName);
            RectTransform safe = Rect("SafeArea", canvasObject.transform, Vector2.zero, Vector2.one);
            safe.gameObject.AddComponent<SafeAreaFitter>();

            var ui = new UiParts { Root = canvasObject.transform };
            ui.Home = BuildHome(safe, font, style);
            ui.Levels = BuildLevels(safe, font, style);
            ui.Styles = BuildStyles(safe, font, config, style);
            ui.Shop = BuildShop(safe, font, style);
            ui.Settings = BuildSettings(safe, font, style);
            ui.Hud = BuildGameScreen(safe, font, config, style, out ui.Pointer);
            return ui;
        }

        static HomeScreen BuildHome(Transform parent, Font font, StyleAsset style)
        {
            RectTransform screen = ScreenPanel("HomeScreen", parent, style);
            var home = screen.gameObject.AddComponent<HomeScreen>();
            Set(home, "playButton", ButtonWith("PlayButton", screen, font, Strings.Key.Play, style, ButtonFontSize, new Vector2(0.2f, 0.5f), new Vector2(0.8f, 0.58f)));
            Set(home, "levelsButton", ButtonWith("LevelsButton", screen, font, Strings.Key.Levels, style, ButtonFontSize, new Vector2(0.2f, 0.4f), new Vector2(0.8f, 0.48f)));
            Set(home, "stylesButton", ButtonWith("StylesButton", screen, font, Strings.Key.Styles, style, ButtonFontSize, new Vector2(0.2f, 0.3f), new Vector2(0.8f, 0.38f)));
            Set(home, "shopButton", ButtonWith("ShopButton", screen, font, Strings.Key.Shop, style, ButtonFontSize, new Vector2(0.2f, 0.2f), new Vector2(0.8f, 0.28f)));
            Set(home, "settingsButton", ButtonWith("SettingsButton", screen, font, Strings.Key.Settings, style, ButtonFontSize, new Vector2(0.2f, 0.1f), new Vector2(0.8f, 0.18f)));
            return home;
        }

        static LevelsScreen BuildLevels(Transform parent, Font font, StyleAsset style)
        {
            RectTransform screen = ScreenPanel("LevelsScreen", parent, style);
            var levels = screen.gameObject.AddComponent<LevelsScreen>();
            RectTransform grid = Rect("Grid", screen, new Vector2(0.05f, 0.2f), new Vector2(0.95f, 0.85f));
            var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = GridColumns;
            layout.cellSize = new Vector2(GridCell, GridCell);
            layout.spacing = new Vector2(GridSpacing, GridSpacing);
            layout.childAlignment = TextAnchor.UpperCenter;
            Button cell = ButtonWith("CellTemplate", grid, font, null, style, ButtonFontSize, Vector2.zero, Vector2.one);
            cell.gameObject.SetActive(false);
            Set(levels, "grid", grid);
            Set(levels, "cellTemplate", cell);
            SetFloat(levels, "openAlpha", OpenCellAlpha);

            // Built after the grid so the buttons sit above any cell that spills over in a short window.
            Set(levels, "chapterLabel", Label("ChapterLabel", screen, font, style, StyleRole.UiText, TextAnchor.MiddleCenter, LabelFontSize, new Vector2(0.34f, 0.89f), new Vector2(0.66f, 0.97f)));
            Set(levels, "prevButton", ButtonWith("PrevButton", screen, font, Strings.Key.PrevChapter, style, ButtonFontSize, new Vector2(0.21f, 0.9f), new Vector2(0.34f, 0.96f)));
            Set(levels, "nextButton", ButtonWith("NextButton", screen, font, Strings.Key.NextChapter, style, ButtonFontSize, new Vector2(0.66f, 0.9f), new Vector2(0.79f, 0.96f)));
            Set(levels, "backButton", BackButton(screen, HeaderCentre, style));
            return levels;
        }

        static StylesScreen BuildStyles(Transform parent, Font font, GameplayConfig config, StyleAsset style)
        {
            RectTransform screen = ScreenPanel("StylesScreen", parent, style);
            var styles = screen.gameObject.AddComponent<StylesScreen>();
            RectTransform grid = Rect("Grid", screen, new Vector2(0.05f, 0.14f), new Vector2(0.95f, 0.87f));
            var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = StyleColumns;
            layout.cellSize = new Vector2(CardWidth, CardHeight);
            layout.spacing = new Vector2(CardSpacing, CardSpacing);
            layout.childAlignment = TextAnchor.UpperCenter;
            StyleCard card = BuildCard(grid, font);
            card.gameObject.SetActive(false);
            Set(styles, "grid", grid);
            Set(styles, "cardTemplate", card);
            Set(styles, "config", config);
            SetFloat(styles, "lockedAlpha", LockedCardAlpha);

            Text title = Label("TitleLabel", screen, font, style, StyleRole.UiText, TextAnchor.MiddleCenter, LabelFontSize, new Vector2(0.2f, 0.89f), new Vector2(0.8f, 0.97f));
            Localise(title, Strings.Key.Styles);
            Set(styles, "backButton", BackButton(screen, HeaderCentre, style));
            return styles;
        }

        // The card draws itself in its own style, so none of its graphics carry a StyleTint.
        static StyleCard BuildCard(Transform parent, Font font)
        {
            RectTransform rect = Rect("StyleCard", parent, Vector2.zero, Vector2.one);
            var image = rect.gameObject.AddComponent<Image>();
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            // A locked card must keep its own colours, not the grey of a disabled button.
            ColorBlock colors = button.colors;
            colors.disabledColor = Color.white;
            button.colors = colors;

            RectTransform previewRect = Rect("Preview", rect, new Vector2(0.06f, 0.34f), new Vector2(0.94f, 0.94f));
            var preview = previewRect.gameObject.AddComponent<StylePreview>();
            preview.raycastTarget = false;
            Text nameLabel = CardLabel("NameLabel", rect, font, new Vector2(0f, 0.2f), new Vector2(1f, 0.32f));
            Text lockLabel = CardLabel("LockLabel", rect, font, new Vector2(0.04f, 0.02f), new Vector2(0.96f, 0.18f));
            RectTransform markRect = Rect("ChosenMark", rect, new Vector2(0.8f, 0.86f), new Vector2(0.94f, 0.94f));
            var mark = markRect.gameObject.AddComponent<Image>();
            mark.raycastTarget = false;

            var card = rect.gameObject.AddComponent<StyleCard>();
            Set(card, "button", button);
            Set(card, "preview", preview);
            Set(card, "nameLabel", nameLabel);
            Set(card, "lockLabel", lockLabel);
            Set(card, "chosenMark", mark);
            return card;
        }

        static Text CardLabel(string name, Transform parent, Font font, Vector2 min, Vector2 max)
        {
            Text text = PlainLabel(name, parent, font, TextAnchor.MiddleCenter, CardFontSize, min, max);
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = CardFontMinSize;
            text.resizeTextMaxSize = CardFontSize;
            return text;
        }

        static ShopScreen BuildShop(Transform parent, Font font, StyleAsset style)
        {
            RectTransform screen = ScreenPanel("ShopScreen", parent, style);
            var shop = screen.gameObject.AddComponent<ShopScreen>();
            Text title = Label("TitleLabel", screen, font, style, StyleRole.UiText, TextAnchor.MiddleCenter, LabelFontSize, new Vector2(0.2f, 0.89f), new Vector2(0.8f, 0.97f));
            Localise(title, Strings.Key.Shop);

            RectTransform card = Rect("RemoveAdsCard", screen, new Vector2(0.07f, 0.3f), new Vector2(0.93f, 0.87f));
            Outline(card, ShopCardRadius, ShopCardAlpha, style).raycastTarget = false;
            RectTransform picture = Rect("Icon", card, new Vector2(0.2f, 0.63f), new Vector2(0.8f, 0.95f));
            var icon = picture.gameObject.AddComponent<NoAdsIcon>();
            icon.raycastTarget = false;
            Tint(icon, StyleRole.UiText, 1f, style);
            Localise(FittedLabel("NameLabel", card, font, style, ShopTitleFontSize, 1f, new Vector2(0.04f, 0.5f), new Vector2(0.96f, 0.61f)), Strings.Key.RemoveAds);
            Localise(FittedLabel("BodyLabel", card, font, style, ShopBodyFontSize, 1f, new Vector2(0.04f, 0.355f), new Vector2(0.96f, 0.5f)), Strings.Key.RemoveAdsBody);
            var buyMin = new Vector2(0.14f, 0.19f);
            var buyMax = new Vector2(0.86f, 0.33f);
            Button buy = ButtonWith("BuyButton", card, font, null, style, LabelFontSize, buyMin, buyMax);
            // Takes the buy button's place once ads are removed, or while the store has no price.
            RectTransform status = Rect("StatusBox", card, buyMin, buyMax);
            Outline(status, PillRadius, ShopQuietAlpha, style).raycastTarget = false;
            Text statusLabel = FittedLabel("StatusLabel", status, font, style, ButtonFontSize, ShopQuietAlpha, new Vector2(0.06f, 0f), new Vector2(0.94f, 1f));
            Localise(FittedLabel("NoteLabel", card, font, style, ShopSmallFontSize, ShopQuietAlpha, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.17f)), Strings.Key.RemoveAdsNote);

            Button restore = OutlineButton("RestoreButton", screen, font, Strings.Key.Restore, style, ButtonFontSize, new Vector2(0.15f, 0.19f), new Vector2(0.85f, 0.27f));
            Set(shop, "buyButton", buy);
            Set(shop, "buyLabel", buy.GetComponentInChildren<Text>());
            Set(shop, "statusBox", status.gameObject);
            Set(shop, "statusLabel", statusLabel);
            Set(shop, "restoreButton", restore);
            Set(shop, "messageLabel", FittedLabel("MessageLabel", screen, font, style, ShopSmallFontSize, 1f, new Vector2(0.05f, 0.13f), new Vector2(0.95f, 0.18f)));
            Set(shop, "backButton", BackButton(screen, HeaderCentre, style));
            return shop;
        }

        static SettingsScreen BuildSettings(Transform parent, Font font, StyleAsset style)
        {
            RectTransform screen = ScreenPanel("SettingsScreen", parent, style);
            var settings = screen.gameObject.AddComponent<SettingsScreen>();
            Text title = Label("TitleLabel", screen, font, style, StyleRole.UiText, TextAnchor.MiddleCenter, LabelFontSize, new Vector2(0.2f, 0.89f), new Vector2(0.8f, 0.97f));
            Localise(title, Strings.Key.Settings);
            Button sound = ButtonWith("SoundButton", screen, font, null, style, ButtonFontSize, new Vector2(0.15f, 0.74f), new Vector2(0.85f, 0.82f));
            Button haptics = ButtonWith("HapticsButton", screen, font, null, style, ButtonFontSize, new Vector2(0.15f, 0.64f), new Vector2(0.85f, 0.72f));
            Button language = ButtonWith("LanguageButton", screen, font, null, style, ButtonFontSize, new Vector2(0.15f, 0.54f), new Vector2(0.85f, 0.62f));
            Button privacy = ButtonWith("PrivacyButton", screen, font, Strings.Key.Privacy, style, ButtonFontSize, new Vector2(0.15f, 0.44f), new Vector2(0.85f, 0.52f));
            // Last in the column: it shows only in ad consent regions, so hiding it leaves no gap.
            Button adChoices = ButtonWith("AdChoicesButton", screen, font, Strings.Key.AdChoices, style, ButtonFontSize, new Vector2(0.15f, 0.34f), new Vector2(0.85f, 0.42f));
            Set(settings, "soundButton", sound);
            Set(settings, "soundLabel", sound.GetComponentInChildren<Text>());
            Set(settings, "hapticsButton", haptics);
            Set(settings, "hapticsLabel", haptics.GetComponentInChildren<Text>());
            Set(settings, "languageButton", language);
            Set(settings, "languageLabel", language.GetComponentInChildren<Text>());
            Set(settings, "privacyButton", privacy);
            Set(settings, "adChoicesButton", adChoices);
            Set(settings, "backButton", BackButton(screen, HeaderCentre, style));
            return settings;
        }

        // The game screen has no background of its own: the board is drawn by the camera behind the canvas.
        static Hud BuildGameScreen(Transform parent, Font font, GameplayConfig config, StyleAsset style, out OnboardingPointer pointer)
        {
            RectTransform screen = Rect("GameScreen", parent, Vector2.zero, Vector2.one);
            RectTransform bar = Rect("TopBar", screen, new Vector2(0, 1 - config.topBarFraction), Vector2.one);
            Button back = BackButton(bar, 0.5f, style);
            Text level = Label("LevelLabel", bar, font, style, StyleRole.UiText, TextAnchor.MiddleLeft, LabelFontSize, new Vector2(0.18f, 0), new Vector2(0.45f, 1));
            Text lives = Label("LivesLabel", bar, font, style, StyleRole.UiText, TextAnchor.MiddleCenter, LabelFontSize, new Vector2(0.45f, 0), new Vector2(0.68f, 1));
            Button hint = ButtonWith("HintButton", bar, font, null, style, ButtonFontSize, new Vector2(0.72f, 0.2f), new Vector2(0.96f, 0.8f));

            GameObject win = Panel("WinPanel", screen, font, Strings.Key.LevelCleared, style);
            Text winHint = Label("HintEarnedLabel", win.transform, font, style, StyleRole.UiText, TextAnchor.MiddleCenter, LabelFontSize, new Vector2(0, 0.4f), new Vector2(1, 0.5f));
            Localise(winHint, Strings.Key.HintEarned);
            Button next = ButtonWith("NextButton", win.transform, font, Strings.Key.Next, style, ButtonFontSize, new Vector2(0.25f, 0.3f), new Vector2(0.75f, 0.4f));
            GameObject lose = Panel("LosePanel", screen, font, Strings.Key.OutOfLives, style);
            Button retry = ButtonWith("RetryButton", lose.transform, font, Strings.Key.Retry, style, ButtonFontSize, new Vector2(0.25f, 0.3f), new Vector2(0.75f, 0.4f));
            Button revive = ButtonWith("ReviveButton", lose.transform, font, null, style, ButtonFontSize, new Vector2(0.15f, 0.18f), new Vector2(0.85f, 0.27f));
            revive.gameObject.SetActive(false);
            win.SetActive(false);
            lose.SetActive(false);

            RectTransform hand = Rect("PointerHand", screen, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            hand.sizeDelta = new Vector2(PointerSize, PointerSize);
            var image = hand.gameObject.AddComponent<Image>();
            image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>(KnobPath);
            Tint(image, StyleRole.UiText, 1f, style);
            image.raycastTarget = false;
            pointer = hand.gameObject.AddComponent<OnboardingPointer>();
            Set(pointer, "hand", hand);
            Set(pointer, "hintButton", hint.transform);
            hand.gameObject.SetActive(false);

            var hud = screen.gameObject.AddComponent<Hud>();
            Set(hud, "backButton", back);
            Set(hud, "levelLabel", level);
            Set(hud, "livesLabel", lives);
            Set(hud, "hintButton", hint);
            Set(hud, "hintLabel", hint.GetComponentInChildren<Text>());
            Set(hud, "winPanel", win);
            Set(hud, "winHintLabel", winHint);
            Set(hud, "nextButton", next);
            Set(hud, "losePanel", lose);
            Set(hud, "retryButton", retry);
            Set(hud, "reviveButton", revive);
            Set(hud, "reviveLabel", revive.GetComponentInChildren<Text>());
            return hud;
        }

        static void BuildEventSystem()
        {
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            // With no actions assigned the module picks the default UI actions itself when it enables.
            go.AddComponent<InputSystemUIInputModule>();
        }

        static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }

        static Text Label(string name, Transform parent, Font font, StyleAsset style, StyleRole role, TextAnchor anchor, int size, Vector2 min, Vector2 max)
        {
            Text text = PlainLabel(name, parent, font, anchor, size, min, max);
            Tint(text, role, 1f, style);
            return text;
        }

        // A label with no tint, for text a screen colours itself.
        static Text PlainLabel(string name, Transform parent, Font font, TextAnchor anchor, int size, Vector2 min, Vector2 max)
        {
            RectTransform rect = Rect(name, parent, min, max);
            var text = rect.gameObject.AddComponent<Text>();
            text.font = font;
            text.alignment = anchor;
            text.fontSize = size;
            text.raycastTarget = false;
            return text;
        }

        // Colours the graphic for the first style now, and leaves a StyleTint so a later style recolours it.
        static void Tint(Graphic graphic, StyleRole role, float alpha, StyleAsset style)
        {
            var tint = graphic.gameObject.AddComponent<StyleTint>();
            var serialized = new SerializedObject(tint);
            serialized.FindProperty("role").enumValueIndex = (int)role;
            serialized.FindProperty("alpha").floatValue = alpha;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            tint.Apply(style);
        }

        // A null captionKey leaves the caption for code to fill, as for labels that carry a number or a state.
        static Button ButtonWith(string name, Transform parent, Font font, string captionKey, StyleAsset style, int size, Vector2 min, Vector2 max)
        {
            RectTransform rect = Rect(name, parent, min, max);
            var image = rect.gameObject.AddComponent<Image>();
            Tint(image, StyleRole.UiText, 1f, style);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            Text caption = Label("Caption", rect, font, style, StyleRole.Background, TextAnchor.MiddleCenter, size, Vector2.zero, Vector2.one);
            if (captionKey != null) Localise(caption, captionKey);
            return button;
        }

        // The same place on every screen: the top left, in the title row or the game's top bar.
        static Button BackButton(Transform parent, float centreY, StyleAsset style)
        {
            RectTransform rect = Rect("BackButton", parent, new Vector2(0f, centreY), new Vector2(0f, centreY));
            rect.sizeDelta = new Vector2(BackTapSize, BackTapSize);
            rect.anchoredPosition = new Vector2(BackInset + BackTapSize * 0.5f, 0f);
            var arrow = rect.gameObject.AddComponent<BackArrow>();
            Tint(arrow, StyleRole.UiText, 1f, style);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = arrow;
            return button;
        }

        // The same button with an outline instead of a fill, for the second choice on a screen.
        static Button OutlineButton(string name, Transform parent, Font font, string captionKey, StyleAsset style, int size, Vector2 min, Vector2 max)
        {
            RectTransform rect = Rect(name, parent, min, max);
            OutlineBox outline = Outline(rect, PillRadius, 1f, style);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = outline;
            Localise(Label("Caption", rect, font, style, StyleRole.UiText, TextAnchor.MiddleCenter, size, Vector2.zero, Vector2.one), captionKey);
            return button;
        }

        static OutlineBox Outline(RectTransform rect, float radius, float alpha, StyleAsset style)
        {
            var outline = rect.gameObject.AddComponent<OutlineBox>();
            SetFloat(outline, "radius", radius);
            Tint(outline, StyleRole.UiText, alpha, style);
            return outline;
        }

        // Shrinks to its box, so a longer translation never loses a line.
        static Text FittedLabel(string name, Transform parent, Font font, StyleAsset style, int size, float alpha, Vector2 min, Vector2 max)
        {
            Text text = PlainLabel(name, parent, font, TextAnchor.MiddleCenter, size, min, max);
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = CardFontMinSize;
            text.resizeTextMaxSize = size;
            Tint(text, StyleRole.UiText, alpha, style);
            return text;
        }

        static void Localise(Text text, string key)
        {
            var localised = text.gameObject.AddComponent<LocalizedText>();
            SetString(localised, "key", key);
        }

        static RectTransform ScreenPanel(string name, Transform parent, StyleAsset style)
        {
            RectTransform rect = Rect(name, parent, Vector2.zero, Vector2.one);
            var image = rect.gameObject.AddComponent<Image>();
            Tint(image, StyleRole.Backdrop, 1f, style);
            return rect;
        }

        static GameObject Panel(string name, Transform parent, Font font, string titleKey, StyleAsset style)
        {
            RectTransform rect = Rect(name, parent, Vector2.zero, Vector2.one);
            var image = rect.gameObject.AddComponent<Image>();
            Tint(image, StyleRole.Background, PanelAlpha, style);
            Text text = Label("Title", rect, font, style, StyleRole.UiText, TextAnchor.MiddleCenter, PanelFontSize, new Vector2(0, 0.5f), new Vector2(1, 0.7f));
            Localise(text, titleKey);
            return rect.gameObject;
        }

        static T EnsureComponent<T>(GameObject go) where T : Component
        {
            var existing = go.GetComponent<T>();
            return existing != null ? existing : go.AddComponent<T>();
        }

        static void Set(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field);
            if (property == null) throw new InvalidOperationException(target.GetType().Name + " has no serialized field " + field);
            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetString(Object target, string field, string value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).stringValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetFloat(Object target, string field, float value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).floatValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
