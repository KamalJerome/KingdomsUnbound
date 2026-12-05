using System;
using System.IO;
using System.Linq;
using Kingdoms;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class FrontSceneAuthoring
{
    const string StartPath = "Assets/Kingdoms/StartMenu.unity";
    const string WorldPath = "Assets/Kingdoms/WorldMap.unity";

    [InitializeOnLoadMethod]
    static void QueueStartScene() => EditorApplication.delayCall += SetStartScene;

    static void SetStartScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var asset = AssetDatabase.LoadAssetAtPath<SceneAsset>(StartPath);
        if (asset) EditorSceneManager.playModeStartScene = asset;
    }

    [MenuItem("Tools/Kingdoms Unbound/Set Up Front Scenes")]
    public static void Create()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Set up the front scenes in Edit Mode.");
        var catalog = AssetDatabase.LoadAssetAtPath<KingdomCatalog>(StarterKingdomAuthoring.CatalogPath);
        var heading = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Kingdoms/Fonts/DejaVuSerif SDF.asset");
        var body = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        if (!catalog || !heading || !body) throw new InvalidOperationException("The starter UI assets are missing.");

        CreateScene<StartMenu>(StartPath, "Start Menu", menu => menu.Configure(catalog, heading, body));
        CreateScene<WorldMap>(WorldPath, "World Map", map => map.Configure(catalog));
        string[] order = { StartPath, StarterKingdomAuthoring.ScenePath, WorldPath };
        EditorBuildSettings.scenes = order.Select(path => new EditorBuildSettingsScene(path, true))
            .Concat(EditorBuildSettings.scenes.Where(scene => !order.Contains(scene.path))).ToArray();
        SetStartScene();
    }

    static void CreateScene<T>(string path, string name, Action<T> configure) where T : MonoBehaviour
    {
        if (File.Exists(path)) return;
        var previous = SceneManager.GetActiveScene();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        try
        {
            var camera = new GameObject("Menu Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.08f, .06f, .04f);
            var root = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            scaler.referenceResolution = new Vector2(1440, 900);
            configure(root.AddComponent<T>());
            var input = new GameObject("UI Input", typeof(EventSystem), typeof(InputSystemUIInputModule));
            input.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            if (!EditorSceneManager.SaveScene(scene, path)) throw new IOException($"Could not save {path}.");
        }
        finally
        {
            if (previous.IsValid()) SceneManager.SetActiveScene(previous);
            EditorSceneManager.CloseScene(scene, true);
        }
    }
}
