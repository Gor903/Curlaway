using System;
using System.IO;
using Curlaway.App;
using Curlaway.Core;
using Curlaway.Gameplay;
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

        [MenuItem("Curlaway/Build Game Scene")]
        public static void Build()
        {
            // Opening a scene unloads unused assets, so the assets are loaded after it or they arrive destroyed.
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            GameplayConfig config = LoadOrCreateConfig();
            Material material = LoadOrCreateMaterial();
            var levels = AssetDatabase.LoadAssetAtPath<TextAsset>(LevelsPath);
            if (levels == null) throw new InvalidOperationException("Missing " + LevelsPath + "; generate the levels first.");

            foreach (GameObject root in scene.GetRootGameObjects())
                if (Array.IndexOf(OwnedRoots, root.name) >= 0) Object.DestroyImmediate(root);

            Camera camera = SetUpCamera(config);
            var boardCamera = EnsureComponent<BoardCamera>(camera.gameObject);
            Set(boardCamera, "config", config);

            var game = new GameObject("Game");
            var view = game.AddComponent<BoardView>();
            Set(view, "config", config);
            Set(view, "lineMaterial", material);
            var input = game.AddComponent<GestureInput>();
            Set(input, "config", config);
            Set(input, "boardCamera", boardCamera);

            UiParts ui = BuildUi(config);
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
            Set(router, "gameWorld", game);
            var appController = app.AddComponent<AppController>();
            Set(appController, "config", config);
            Set(appController, "levels", levels);
            Set(appController, "game", controller);
            Set(appController, "router", router);
            Set(appController, "home", ui.Home);
            Set(appController, "levelsScreen", ui.Levels);
            Set(appController, "settings", ui.Settings);

            // Home opens first; the screens and the board world are switched on by the router.
            ui.Levels.gameObject.SetActive(false);
            ui.Settings.gameObject.SetActive(false);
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

        static Camera SetUpCamera(GameplayConfig config)
        {
            Camera camera = Camera.main;
            if (camera == null) throw new InvalidOperationException("Game scene has no Main Camera.");
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = config.background;
            camera.transform.position = new Vector3(0f, 0f, CameraDepth);
            camera.transform.rotation = Quaternion.identity;
            return camera;
        }

        sealed class UiParts
        {
            public HomeScreen Home;
            public LevelsScreen Levels;
            public SettingsScreen Settings;
            public Hud Hud;
            public OnboardingPointer Pointer;
        }

        static UiParts BuildUi(GameplayConfig config)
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

            Font font = Resources.GetBuiltinResource<Font>(FontName);
            RectTransform safe = Rect("SafeArea", canvasObject.transform, Vector2.zero, Vector2.one);
            safe.gameObject.AddComponent<SafeAreaFitter>();

            var ui = new UiParts();
            ui.Home = BuildHome(safe, font, config);
            ui.Levels = BuildLevels(safe, font, config);
            ui.Settings = BuildSettings(safe, font, config);
            ui.Hud = BuildGameScreen(safe, font, config, out ui.Pointer);
            return ui;
        }

        static HomeScreen BuildHome(Transform parent, Font font, GameplayConfig config)
        {
            RectTransform screen = ScreenPanel("HomeScreen", parent, config);
            var home = screen.gameObject.AddComponent<HomeScreen>();
            Set(home, "playButton", ButtonWith("PlayButton", screen, font, Strings.Key.Play, config, ButtonFontSize, new Vector2(0.2f, 0.5f), new Vector2(0.8f, 0.58f)));
            Set(home, "levelsButton", ButtonWith("LevelsButton", screen, font, Strings.Key.Levels, config, ButtonFontSize, new Vector2(0.2f, 0.4f), new Vector2(0.8f, 0.48f)));
            Set(home, "settingsButton", ButtonWith("SettingsButton", screen, font, Strings.Key.Settings, config, ButtonFontSize, new Vector2(0.2f, 0.3f), new Vector2(0.8f, 0.38f)));
            return home;
        }

        static LevelsScreen BuildLevels(Transform parent, Font font, GameplayConfig config)
        {
            RectTransform screen = ScreenPanel("LevelsScreen", parent, config);
            var levels = screen.gameObject.AddComponent<LevelsScreen>();
            RectTransform grid = Rect("Grid", screen, new Vector2(0.05f, 0.2f), new Vector2(0.95f, 0.85f));
            var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = GridColumns;
            layout.cellSize = new Vector2(GridCell, GridCell);
            layout.spacing = new Vector2(GridSpacing, GridSpacing);
            layout.childAlignment = TextAnchor.UpperCenter;
            Button cell = ButtonWith("CellTemplate", grid, font, null, config, ButtonFontSize, Vector2.zero, Vector2.one);
            cell.gameObject.SetActive(false);
            Set(levels, "grid", grid);
            Set(levels, "cellTemplate", cell);
            SetColor(levels, "clearedColor", config.uiText);
            Color open = config.uiText;
            open.a = OpenCellAlpha;
            SetColor(levels, "openColor", open);

            // Built after the grid so the buttons sit above any cell that spills over in a short window.
            Set(levels, "chapterLabel", Label("ChapterLabel", screen, font, config.uiText, TextAnchor.MiddleCenter, LabelFontSize, new Vector2(0.2f, 0.88f), new Vector2(0.8f, 0.96f)));
            Set(levels, "prevButton", ButtonWith("PrevButton", screen, font, Strings.Key.PrevChapter, config, ButtonFontSize, new Vector2(0.05f, 0.89f), new Vector2(0.18f, 0.95f)));
            Set(levels, "nextButton", ButtonWith("NextButton", screen, font, Strings.Key.NextChapter, config, ButtonFontSize, new Vector2(0.82f, 0.89f), new Vector2(0.95f, 0.95f)));
            Set(levels, "backButton", ButtonWith("BackButton", screen, font, Strings.Key.Back, config, ButtonFontSize, new Vector2(0.25f, 0.05f), new Vector2(0.75f, 0.13f)));
            return levels;
        }

        static SettingsScreen BuildSettings(Transform parent, Font font, GameplayConfig config)
        {
            RectTransform screen = ScreenPanel("SettingsScreen", parent, config);
            var settings = screen.gameObject.AddComponent<SettingsScreen>();
            Button sound = ButtonWith("SoundButton", screen, font, null, config, ButtonFontSize, new Vector2(0.15f, 0.74f), new Vector2(0.85f, 0.82f));
            Button music = ButtonWith("MusicButton", screen, font, null, config, ButtonFontSize, new Vector2(0.15f, 0.64f), new Vector2(0.85f, 0.72f));
            Button haptics = ButtonWith("HapticsButton", screen, font, null, config, ButtonFontSize, new Vector2(0.15f, 0.54f), new Vector2(0.85f, 0.62f));
            Button language = ButtonWith("LanguageButton", screen, font, null, config, ButtonFontSize, new Vector2(0.15f, 0.44f), new Vector2(0.85f, 0.52f));
            Button privacy = ButtonWith("PrivacyButton", screen, font, Strings.Key.Privacy, config, ButtonFontSize, new Vector2(0.15f, 0.34f), new Vector2(0.85f, 0.42f));
            Button credits = ButtonWith("CreditsButton", screen, font, Strings.Key.Credits, config, ButtonFontSize, new Vector2(0.15f, 0.24f), new Vector2(0.85f, 0.32f));
            privacy.interactable = false;
            credits.interactable = false;
            Set(settings, "soundButton", sound);
            Set(settings, "soundLabel", sound.GetComponentInChildren<Text>());
            Set(settings, "musicButton", music);
            Set(settings, "musicLabel", music.GetComponentInChildren<Text>());
            Set(settings, "hapticsButton", haptics);
            Set(settings, "hapticsLabel", haptics.GetComponentInChildren<Text>());
            Set(settings, "languageButton", language);
            Set(settings, "languageLabel", language.GetComponentInChildren<Text>());
            Set(settings, "privacyButton", privacy);
            Set(settings, "creditsButton", credits);
            Set(settings, "backButton", ButtonWith("BackButton", screen, font, Strings.Key.Back, config, ButtonFontSize, new Vector2(0.25f, 0.08f), new Vector2(0.75f, 0.16f)));
            return settings;
        }

        // The game screen has no background of its own: the board is drawn by the camera behind the canvas.
        static Hud BuildGameScreen(Transform parent, Font font, GameplayConfig config, out OnboardingPointer pointer)
        {
            RectTransform screen = Rect("GameScreen", parent, Vector2.zero, Vector2.one);
            RectTransform bar = Rect("TopBar", screen, new Vector2(0, 1 - config.topBarFraction), Vector2.one);
            Button back = ButtonWith("BackButton", bar, font, Strings.Key.Back, config, ButtonFontSize, new Vector2(0.02f, 0.2f), new Vector2(0.16f, 0.8f));
            Text level = Label("LevelLabel", bar, font, config.uiText, TextAnchor.MiddleLeft, LabelFontSize, new Vector2(0.18f, 0), new Vector2(0.45f, 1));
            Text lives = Label("LivesLabel", bar, font, config.uiText, TextAnchor.MiddleCenter, LabelFontSize, new Vector2(0.45f, 0), new Vector2(0.68f, 1));
            Button hint = ButtonWith("HintButton", bar, font, null, config, ButtonFontSize, new Vector2(0.72f, 0.2f), new Vector2(0.96f, 0.8f));

            GameObject win = Panel("WinPanel", screen, font, Strings.Key.LevelCleared, config);
            Text winHint = Label("HintEarnedLabel", win.transform, font, config.uiText, TextAnchor.MiddleCenter, LabelFontSize, new Vector2(0, 0.4f), new Vector2(1, 0.5f));
            Localise(winHint, Strings.Key.HintEarned);
            Button next = ButtonWith("NextButton", win.transform, font, Strings.Key.Next, config, ButtonFontSize, new Vector2(0.25f, 0.3f), new Vector2(0.75f, 0.4f));
            GameObject lose = Panel("LosePanel", screen, font, Strings.Key.OutOfLives, config);
            Button retry = ButtonWith("RetryButton", lose.transform, font, Strings.Key.Retry, config, ButtonFontSize, new Vector2(0.25f, 0.3f), new Vector2(0.75f, 0.4f));
            win.SetActive(false);
            lose.SetActive(false);

            RectTransform hand = Rect("PointerHand", screen, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            hand.sizeDelta = new Vector2(PointerSize, PointerSize);
            var image = hand.gameObject.AddComponent<Image>();
            image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>(KnobPath);
            image.color = config.uiText;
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

        static Text Label(string name, Transform parent, Font font, Color color, TextAnchor anchor, int size, Vector2 min, Vector2 max)
        {
            RectTransform rect = Rect(name, parent, min, max);
            var text = rect.gameObject.AddComponent<Text>();
            text.font = font;
            text.color = color;
            text.alignment = anchor;
            text.fontSize = size;
            text.raycastTarget = false;
            return text;
        }

        // A null captionKey leaves the caption for code to fill, as for labels that carry a number or a state.
        static Button ButtonWith(string name, Transform parent, Font font, string captionKey, GameplayConfig config, int size, Vector2 min, Vector2 max)
        {
            RectTransform rect = Rect(name, parent, min, max);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = config.uiText;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            Text caption = Label("Caption", rect, font, config.background, TextAnchor.MiddleCenter, size, Vector2.zero, Vector2.one);
            if (captionKey != null) Localise(caption, captionKey);
            return button;
        }

        static void Localise(Text text, string key)
        {
            var localised = text.gameObject.AddComponent<LocalizedText>();
            SetString(localised, "key", key);
        }

        static RectTransform ScreenPanel(string name, Transform parent, GameplayConfig config)
        {
            RectTransform rect = Rect(name, parent, Vector2.zero, Vector2.one);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = config.background;
            return rect;
        }

        static GameObject Panel(string name, Transform parent, Font font, string titleKey, GameplayConfig config)
        {
            RectTransform rect = Rect(name, parent, Vector2.zero, Vector2.one);
            var image = rect.gameObject.AddComponent<Image>();
            Color color = config.background;
            color.a = PanelAlpha;
            image.color = color;
            Text text = Label("Title", rect, font, config.uiText, TextAnchor.MiddleCenter, PanelFontSize, new Vector2(0, 0.5f), new Vector2(1, 0.7f));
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

        static void SetColor(Object target, string field, Color value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).colorValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
