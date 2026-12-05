using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CreateBuildingPlacementScene
{
    const string Folder = "Assets/PlacementTest";
    public const string ScenePath = Folder + "/BuildingPlacementTest.unity";

    [MenuItem("Tools/Kingdoms Unbound/Open or Create Placement Test")]
    public static void Create()
    {
        if (File.Exists(ScenePath))
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
            return;
        }

        GameObject[] houses = {
            Prefab("House", 1, BuildHouseT1Prefab.CreatePrefab),
            Prefab("House", 2, BuildHouseT2Prefab.CreatePrefab),
            Prefab("House", 3, BuildHouseT3Prefab.CreatePrefab)
        };
        GameObject[] stables = {
            Prefab("Stables", 1, BuildStablesT1Prefab.CreatePrefab),
            Prefab("Stables", 2, BuildStablesT2Prefab.CreatePrefab),
            Prefab("Stables", 3, BuildStablesT3Prefab.CreatePrefab)
        };

        var previous = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);
        var camera = new GameObject("Overview Camera").AddComponent<Camera>();
        camera.transform.position = new Vector3(14, 24, -14);
        camera.transform.LookAt(new Vector3(12, 0, 12));
        camera.orthographic = true;
        camera.orthographicSize = 18;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.12f, .18f, .22f);
        camera.gameObject.AddComponent<AudioListener>();

        var light = new GameObject("Sun").AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.35f;
        light.shadows = LightShadows.Soft;
        light.transform.rotation = Quaternion.Euler(45, -30, 0);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.54f, .58f, .64f);

        var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ground.name = "28 × 24 metre board";
        ground.transform.position = new Vector3(14, -.17f, 12);
        ground.transform.localScale = new Vector3(28, .34f, 24);
        ground.GetComponent<Renderer>().sharedMaterial = Material("Board", ".BaseColor", new Color(.27f, .35f, .19f));
        var grid = new GameObject("One metre grid");
        var mesh = new Mesh {name = "Grid lines"};
        var vertices = new System.Collections.Generic.List<Vector3>();
        for (var x = 0; x <= 28; x++) vertices.AddRange(new[] {new Vector3(x, .004f, 0), new Vector3(x, .004f, 24)});
        for (var z = 0; z <= 24; z++) vertices.AddRange(new[] {new Vector3(0, .004f, z), new Vector3(28, .004f, z)});
        mesh.SetVertices(vertices);
        mesh.SetIndices(Enumerable.Range(0, vertices.Count).ToArray(), MeshTopology.Lines, 0);
        AssetDatabase.CreateAsset(mesh, Folder + "/PlacementGrid.asset");
        grid.AddComponent<MeshFilter>().sharedMesh = mesh;
        grid.AddComponent<MeshRenderer>().sharedMaterial = Material("Grid", ".BaseColor", new Color(.48f, .57f, .37f), true);

        var placement = new GameObject("Building Placement").AddComponent<BuildingPlacementTest>();
        placement.view = camera;
        placement.catalog = new[] {
            new BuildingPlacementTest.Building {name="House", size=new Vector2Int(3,3), tiers=houses},
            new BuildingPlacementTest.Building {name="Stables", size=new Vector2Int(10,8), tiers=stables}
        };
        EditorSceneManager.SaveScene(scene, ScenePath);
        // Leave any pre-existing open scene and its unsaved changes intact.
        UnityEngine.SceneManagement.SceneManager.SetActiveScene(previous);
        EditorSceneManager.CloseScene(scene, true);
        Selection.activeObject = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
    }

    static Material Material(string filename, string property, Color color, bool unlit = false)
    {
        string path = $"{Folder}/{filename}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material) return material;
        material = new Material(Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit"));
        material.SetColor("_" + property.TrimStart('.'), color);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    static GameObject Prefab(string name, int tier, Action generate)
    {
        string path = $"Assets/Art/Buildings/{name}/Tier0{tier}/Unity/KU_{name}_T{tier}.prefab";
        if (!AssetDatabase.LoadAssetAtPath<GameObject>(path)) generate();
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (!prefab || !prefab.TryGetComponent<LODGroup>(out var lod) || lod.lodCount != 3)
            throw new InvalidOperationException($"Missing three-level prefab at {path}");
        return prefab;
    }
}
