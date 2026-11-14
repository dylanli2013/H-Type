using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ASLSpaceDefense.Editor
{
    public static class SceneAssembler
    {
        private const string Root = "Assets/H-Type";
        public const string ScenePath = Root + "/ASL Space Defense.unity";

        [MenuItem("Tools/H-Type/Open Game Scene")]
        public static void Open()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath);
        }

        public static string Assemble()
        {
            if (File.Exists(ScenePath)) return "Game scene already exists.";
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            if (font == null) throw new InvalidOperationException("Import TextMeshPro Essentials before assembly.");

            Directory.CreateDirectory(Root + "/Art");
            Directory.CreateDirectory(Root + "/Data");
            Directory.CreateDirectory(Root + "/Prefabs");
            AssetDatabase.Refresh();
            var words = Data<WordBank>("Vocabulary");
            var difficulty = Data<DifficultySettings>("Difficulty");
            var player = ShipArt.MakeShip(Root + "/Art/Interceptor.png", false);
            var hostile = ShipArt.MakeShip(Root + "/Art/Raider.png", true);
            var glow = ShipArt.MakeGlow(Root + "/Art/Glow.png");
            var enemy = CreateEnemyPrefab(font, hostile, glow);

            Scene previous = SceneManager.GetActiveScene();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            try
            {
                var camera = new GameObject("Space Camera", typeof(Camera), typeof(AudioListener));
                camera.tag = "MainCamera";
                var cameraComponent = camera.GetComponent<Camera>();
                cameraComponent.clearFlags = CameraClearFlags.SolidColor;
                cameraComponent.backgroundColor = Color.black;
                cameraComponent.orthographic = true;
                cameraComponent.cullingMask = 0;
                camera.transform.position = new Vector3(0, 0, -10);

                var eventSystem = new GameObject("Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
                eventSystem.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

                var canvasRoot = new GameObject("Defense Canvas", typeof(RectTransform), typeof(Canvas),
                    typeof(CanvasScaler), typeof(GraphicRaycaster));
                var canvas = canvasRoot.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                var scaler = canvasRoot.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
                var background = Rect(canvas.transform, "Space background", Vector2.zero, Vector2.one);
                Image(background, new Color32(5, 11, 23, 255));
                var stars = Rect(canvas.transform, "Starfield", Vector2.zero, Vector2.one).gameObject.AddComponent<Starfield>();
                stars.raycastTarget = false;
                var safe = Rect(canvas.transform, "Device safe area", Vector2.zero, Vector2.one);

                var controller = new GameObject("ASL Space Defense", typeof(DefenseGame), typeof(MockSignInputProvider),
                    typeof(AudioSource), typeof(AudioSource));
                var game = new SerializedObject(controller.GetComponent<DefenseGame>());
                var sources = controller.GetComponents<AudioSource>();
                foreach (var source in sources) source.playOnAwake = false;
                Ref(game, "canvas", canvas);
                Ref(game, "safeArea", safe);
                Ref(game, "stars", stars);
                Ref(game, "words", words);
                Ref(game, "difficulty", difficulty);
                Ref(game, "font", font);
                Ref(game, "playerShip", player);
                Ref(game, "glow", glow);
                Ref(game, "enemyPrefab", enemy);
                Ref(game, "signInputProvider", controller.GetComponent<MockSignInputProvider>());
                Ref(game, "music", sources[0]);
                Ref(game, "effects", sources[1]);
                game.ApplyModifiedPropertiesWithoutUndo();

                if (!EditorSceneManager.SaveScene(scene, ScenePath))
                    throw new InvalidOperationException("Unity did not save the game scene.");
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) }
                    .Concat(EditorBuildSettings.scenes.Where(entry => entry.path != ScenePath)).ToArray();
                PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
                AssetDatabase.SaveAssets();
            }
            finally
            {
                if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(scene, true);
            }
            return ScenePath;
        }

        private static EnemyView CreateEnemyPrefab(TMP_FontAsset font, Sprite ship, Sprite glow)
        {
            var root = new GameObject("Enemy Ship", typeof(RectTransform), typeof(EnemyView));
            try
            {
                var rect = (RectTransform)root.transform;
                rect.sizeDelta = new Vector2(170, 65);
                var marker = Image(Box(rect, "Target ring", 0, 0, 67, 67), new Color32(110, 238, 241, 255),
                    ShipArt.MakeRing(Root + "/Art/Target.png"));
                marker.enabled = false;
                Image(Box(rect, "Engine glow", 0, 7, 53, 53), new Color32(255, 157, 98, 82), glow);
                Image(Box(rect, "Hull", 0, 0, 61, 51), Color.white, ship);
                var chip = Box(rect, "Word chip", 0, -39, 166, 32);
                Image(chip, new Color32(14, 27, 45, 242));
                var text = Rect(chip, "Word", Vector2.zero, Vector2.one).gameObject.AddComponent<TextMeshProUGUI>();
                text.font = font;
                text.text = "WORD";
                text.fontSize = 25;
                text.fontSizeMin = 16;
                text.fontSizeMax = 25;
                text.enableAutoSizing = true;
                text.textWrappingMode = TextWrappingModes.NoWrap;
                text.fontStyle = FontStyles.Bold;
                text.alignment = TextAlignmentOptions.Center;
                text.raycastTarget = false;
                var serialized = new SerializedObject(root.GetComponent<EnemyView>());
                Ref(serialized, "marker", marker);
                Ref(serialized, "word", text);
                serialized.ApplyModifiedPropertiesWithoutUndo();
                return PrefabUtility.SaveAsPrefabAsset(root, Root + "/Prefabs/Enemy Ship.prefab").GetComponent<EnemyView>();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static T Data<T>(string name) where T : ScriptableObject
        {
            string path = $"{Root}/Data/{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            var asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void Ref(SerializedObject obj, string name, UnityEngine.Object value) =>
            obj.FindProperty(name).objectReferenceValue = value;

        private static RectTransform Rect(Transform parent, string name, Vector2 min, Vector2 max)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static RectTransform Box(Transform parent, string name, float x, float y, float width, float height)
        {
            var rect = Rect(parent, name, Vector2.one * 0.5f, Vector2.one * 0.5f);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(x, y);
            return rect;
        }

        private static Image Image(RectTransform rect, Color color, Sprite sprite = null)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }
    }
}
