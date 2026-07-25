#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MyFirst3D.CardPresentation.Editor
{
    // Keeps the reusable prefab and isolated demo scene reproducible from source.
    public static class CardPresentationMiniGameAssetBuilder
    {
        private const string RootFolder = "Assets/CardPresentationMiniGame";
        private const string PrefabFolder = RootFolder + "/Prefabs";
        private const string PrefabPath = PrefabFolder + "/CardPresentationMiniGame.prefab";
        private const string DemoScenePath = "Assets/Scenes/CardPresentationMiniGameDemo.unity";
        private const string UntitledBackupPath = "Assets/Scenes/CodexUntitledBackup.unity";
        private static readonly string AutoPlayRequestPath = Path.GetFullPath(
            Path.Combine(Application.dataPath, "../Temp/CardPresentationMiniGame.autoplay"));

        [InitializeOnLoadMethod]
        private static void BuildMissingAssetsAfterImport()
        {
            if (File.Exists(AutoPlayRequestPath))
            {
                File.Delete(AutoPlayRequestPath);
                EditorApplication.delayCall += OpenDemoAndPlay;
                return;
            }

            if (File.Exists(PrefabPath) && File.Exists(DemoScenePath))
            {
                return;
            }

            EditorApplication.delayCall += () =>
            {
                if (!EditorApplication.isCompiling && !EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    RebuildAssets();
                    EditorSceneManager.OpenScene(DemoScenePath, OpenSceneMode.Single);
                    EditorApplication.delayCall += () => EditorApplication.isPlaying = true;
                }
            };
        }

        [MenuItem("Tools/MyFirst3D/Card Presentation Mini Game/Open Demo and Play")]
        public static void OpenDemoAndPlay()
        {
            if (EditorApplication.isPlaying)
            {
                EditorApplication.isPlaying = false;
            }

            EditorApplication.delayCall += () =>
            {
                EditorSceneManager.OpenScene(DemoScenePath, OpenSceneMode.Single);
                EditorApplication.delayCall += () => EditorApplication.isPlaying = true;
            };
        }

        [MenuItem("Tools/MyFirst3D/Card Presentation Mini Game/Rebuild Assets")]
        public static void RebuildAssets()
        {
            EnsureFolder(PrefabFolder);
            var prefab = BuildPrefab();
            BuildDemoScene(prefab);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"Card Presentation Mini Game assets rebuilt: {PrefabPath}, {DemoScenePath}");
        }

        private static GameObject BuildPrefab()
        {
            var root = new GameObject("Card Presentation Mini Game", typeof(RectTransform));
            var rect = root.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            root.AddComponent<CardPresentationMiniGame>();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void BuildDemoScene(GameObject prefab)
        {
            var previousActiveScene = SceneManager.GetActiveScene();
            PreserveUntitledScene(previousActiveScene);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);

            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            var camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = CardPresentationMiniGameUi.Background;

            var lightObject = new GameObject("Directional Light", typeof(Light));
            lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            lightObject.GetComponent<Light>().type = LightType.Directional;

            var canvasObject = new GameObject(
                "Card Presentation Canvas",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystem.transform.SetParent(null);

            var instance = PrefabUtility.InstantiatePrefab(prefab, canvasObject.transform) as GameObject;
            if (instance == null)
            {
                throw new InvalidDataException("Failed to instantiate the card presentation mini game prefab.");
            }

            var rect = instance.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            instance.GetComponent<CardPresentationMiniGame>().SetBeginOnStart(true);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, DemoScenePath);
            if (previousActiveScene.IsValid() && previousActiveScene.isLoaded)
            {
                SceneManager.SetActiveScene(previousActiveScene);
            }

            EditorSceneManager.CloseScene(scene, true);
        }

        private static void PreserveUntitledScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded || !string.IsNullOrEmpty(scene.path))
            {
                return;
            }

            var backupPath = File.Exists(UntitledBackupPath)
                ? AssetDatabase.GenerateUniqueAssetPath(UntitledBackupPath)
                : UntitledBackupPath;
            if (!EditorSceneManager.SaveScene(scene, backupPath))
            {
                throw new IOException("The untitled scene could not be preserved before building the demo scene.");
            }

            Debug.Log($"Untitled scene preserved at {backupPath}");
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
            {
                return;
            }

            var parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
            var name = Path.GetFileName(folder);
            if (!string.IsNullOrEmpty(parent))
            {
                EnsureFolder(parent);
                AssetDatabase.CreateFolder(parent, name);
            }
        }
    }
}
#endif
