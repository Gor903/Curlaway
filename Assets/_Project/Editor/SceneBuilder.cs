using System;
using System.IO;
using Curlaway.Gameplay;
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
        static readonly string[] OwnedRoots = { "Game", "UI", "EventSystem" };
        static readonly Vector2 ReferenceResolution = new Vector2(1080, 1920);
        const float CameraDepth = -10f;
        const int LabelFontSize = 56;
        const int ButtonFontSize = 52;
        const int PanelFontSize = 84;
        const float PanelAlpha = 0.94f;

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

            Hud hud = BuildUi(config);
            BuildEventSystem();

            var controller = game.AddComponent<GameController>();
            Set(controller, "config", config);
            Set(controller, "levels", levels);
            Set(controller, "view", view);
            Set(controller, "boardCamera", boardCamera);
            Set(controller, "input", input);
            Set(controller, "hud", hud);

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

        static Hud BuildUi(GameplayConfig config)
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
            RectTransform bar = Rect("TopBar", canvasObject.transform, new Vector2(0, 1 - config.topBarFraction), Vector2.one);
            Text level = Label("LevelLabel", bar, font, config.uiText, TextAnchor.MiddleLeft, LabelFontSize, new Vector2(0.05f, 0), new Vector2(0.4f, 1));
            Text lives = Label("LivesLabel", bar, font, config.uiText, TextAnchor.MiddleCenter, LabelFontSize, new Vector2(0.4f, 0), new Vector2(0.7f, 1));
            Button hint = ButtonWith("HintButton", bar, font, "Hint", config, ButtonFontSize, new Vector2(0.72f, 0.2f), new Vector2(0.96f, 0.8f));

            GameObject win = Panel("WinPanel", canvasObject.transform, font, "Level cleared", config);
            Button next = ButtonWith("NextButton", win.transform, font, "Next", config, ButtonFontSize, new Vector2(0.25f, 0.3f), new Vector2(0.75f, 0.4f));
            GameObject lose = Panel("LosePanel", canvasObject.transform, font, "Out of lives", config);
            Button retry = ButtonWith("RetryButton", lose.transform, font, "Retry", config, ButtonFontSize, new Vector2(0.25f, 0.3f), new Vector2(0.75f, 0.4f));
            win.SetActive(false);
            lose.SetActive(false);

            var hud = canvasObject.AddComponent<Hud>();
            Set(hud, "levelLabel", level);
            Set(hud, "livesLabel", lives);
            Set(hud, "hintButton", hint);
            Set(hud, "winPanel", win);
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

        static Button ButtonWith(string name, Transform parent, Font font, string caption, GameplayConfig config, int size, Vector2 min, Vector2 max)
        {
            RectTransform rect = Rect(name, parent, min, max);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = config.uiText;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            Label("Caption", rect, font, config.background, TextAnchor.MiddleCenter, size, Vector2.zero, Vector2.one);
            rect.GetComponentInChildren<Text>().text = caption;
            return button;
        }

        static GameObject Panel(string name, Transform parent, Font font, string title, GameplayConfig config)
        {
            RectTransform rect = Rect(name, parent, Vector2.zero, Vector2.one);
            var image = rect.gameObject.AddComponent<Image>();
            Color color = config.background;
            color.a = PanelAlpha;
            image.color = color;
            Text text = Label("Title", rect, font, config.uiText, TextAnchor.MiddleCenter, PanelFontSize, new Vector2(0, 0.5f), new Vector2(1, 0.7f));
            text.text = title;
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
    }
}
