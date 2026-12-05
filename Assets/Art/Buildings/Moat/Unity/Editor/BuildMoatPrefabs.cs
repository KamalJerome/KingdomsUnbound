// Generates the four Moat prefabs from the delivered FBXs and textures.
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class BuildMoatPrefabs
{
    private static readonly string[] Modules = { "Straight", "CornerOuter", "CornerInner", "BridgeCrossing" };

    [MenuItem("Tools/Kingdoms Unbound/Create Moat Prefabs")]
    public static void Create()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (!shader)
            throw new InvalidOperationException("The URP Lit shader is required.");
        var paths = Modules.Select(FindModel).ToArray();
        string folder = Path.GetDirectoryName(paths[0]).Replace('\\', '/');
        if (paths.Any(p => Path.GetDirectoryName(p).Replace('\\', '/') != folder))
            throw new InvalidOperationException("Keep the four Moat FBXs and textures in the same folder.");
        Material bank = Material(folder, "KU_Moat_Bank", "KU_Moat_Palette", shader, false);
        Material water = Material(folder, "KU_Moat_Water", "KU_Moat_Water", shader, true);
        foreach (string path in paths)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var instance = UnityEngine.Object.Instantiate(model);
            try
            {
                instance.name = Path.GetFileNameWithoutExtension(path);
                var transforms = instance.GetComponentsInChildren<Transform>(true);
                var lods = new LOD[3];
                float[] heights = { .45f, .20f, .025f };
                for (int i = 0; i < lods.Length; i++)
                {
                    Transform level = transforms.Single(t => t.name == instance.name + "_LOD" + i);
                    var renderers = level.GetComponentsInChildren<MeshRenderer>(true);
                    if (renderers.Length != 2)
                        throw new InvalidOperationException($"Expected bank and water meshes under {level.name}.");
                    foreach (var renderer in renderers)
                    {
                        renderer.gameObject.SetActive(true);
                        renderer.enabled = true;
                        renderer.sharedMaterial = renderer.name.Contains("_Water_") ? water : bank;
                    }
                    lods[i] = new LOD(heights[i], renderers);
                }
                var group = instance.GetComponent<LODGroup>() ?? instance.AddComponent<LODGroup>();
                group.SetLODs(lods);
                group.RecalculateBounds();
                foreach (var child in transforms.Where(t => t.name.StartsWith("COL_", StringComparison.Ordinal)))
                {
                    var filter = child.GetComponent<MeshFilter>();
                    if (!filter || !filter.sharedMesh)
                        throw new InvalidOperationException($"Missing collision mesh on {child.name}.");
                    var collider = child.gameObject.AddComponent<MeshCollider>();
                    collider.sharedMesh = filter.sharedMesh;
                    collider.enabled = child.name.EndsWith("_Deck", StringComparison.Ordinal);
                    var renderer = child.GetComponent<MeshRenderer>();
                    if (renderer)
                        UnityEngine.Object.DestroyImmediate(renderer);
                    UnityEngine.Object.DestroyImmediate(filter);
                }
                if (!PrefabUtility.SaveAsPrefabAsset(instance, $"{folder}/{instance.name}.prefab"))
                    throw new InvalidOperationException($"Unable to save {instance.name}.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }
        AssetDatabase.SaveAssets();
    }

    private static string FindModel(string variant)
    {
        string name = "KU_Moat_" + variant;
        var paths = AssetDatabase.FindAssets(name + " t:Model")
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => Path.GetFileNameWithoutExtension(p) == name).ToArray();
        if (paths.Length != 1)
            throw new InvalidOperationException($"Expected one {name}.fbx.");
        return paths[0];
    }

    private static Material Material(string folder, string name, string textureName, Shader shader, bool water)
    {
        string texturePath = $"{folder}/{textureName}.png";
        if (AssetImporter.GetAtPath(texturePath) is not TextureImporter importer)
            throw new FileNotFoundException(texturePath);
        importer.sRGBTexture = true;
        importer.wrapMode = water ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        importer.filterMode = water ? FilterMode.Bilinear : FilterMode.Point;
        importer.mipmapEnabled = water;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
        string path = $"{folder}/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }
        material.shader = shader;
        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
        material.SetColor("_BaseColor", Color.white);
        material.SetFloat("_Smoothness", water ? .68f : .16f);
        material.SetFloat("_Metallic", 0);
        material.SetFloat("_Cull", water ? 2 : 0);
        EditorUtility.SetDirty(material);
        return material;
    }
}
