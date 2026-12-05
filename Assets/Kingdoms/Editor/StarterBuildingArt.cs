using System;
using System.Globalization;
using System.IO;
using System.Linq;
using Kingdoms;
using UnityEditor;
using UnityEngine;

public static class StarterBuildingArt
{
    [MenuItem("Tools/Kingdoms Unbound/Bind Construction Art")]
    public static void BindConstructionArt()
    {
        var catalog = AssetDatabase.LoadAssetAtPath<KingdomCatalog>(StarterKingdomAuthoring.CatalogPath);
        if (!catalog) throw new InvalidOperationException("Create the building catalog first.");
        BindConstructionArt(catalog);
        StarterHudArt.Bind(catalog);
        EditorUtility.SetDirty(catalog);
        AssetDatabase.SaveAssets();
    }

    public static void BindConstructionArt(KingdomCatalog catalog)
    {
        const string folder = "Assets/Art/Buildings/UnderConstruction";
        catalog.constructionModels = Directory.EnumerateDirectories(folder).OrderBy(path => path, StringComparer.Ordinal)
            .Select(path =>
            {
                var size = Path.GetFileName(path);
                var sides = size.Split('x');
                var footprint = new Vector2Int(int.Parse(sides[0], CultureInfo.InvariantCulture),
                    int.Parse(sides[1], CultureInfo.InvariantCulture));
                var name = $"KU_UnderConstruction_{size}";
                var source = $"{folder}/{size}/Unity/{name}";
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(source + ".fbx");
                var palette = AssetDatabase.LoadAssetAtPath<Texture2D>(source + "_Palette.png");
                if (!model || !palette) throw new InvalidOperationException($"Missing construction art for {size}.");
                var material = StarterKingdomAuthoring.Material(name, Color.white);
                material.SetTexture("_BaseMap", palette);
                material.SetFloat("_Cull", 0);
                material.SetFloat("_Smoothness", .18f);
                EditorUtility.SetDirty(material);
                return new ConstructionModel { footprint = footprint, model = model, material = material };
            }).ToArray();
    }

    public static GameObject Get(string folder, string model, int tier, bool halfWidth = false)
    {
        string name = $"KU_{model}_T{tier}";
        string directory = $"Assets/Art/Buildings/{folder}/Tier0{tier}/Unity";
        string source = $"{directory}/{name}";
        string targetName = halfWidth ? $"{name}_Half" : name;
        string target = $"{StarterKingdomAuthoring.Generated}/{targetName}";
        Vector3 scale = halfWidth ? new Vector3(.5f, 1, 1) : Vector3.one;
        var generated = AssetDatabase.LoadAssetAtPath<GameObject>(target + ".prefab");
        if (generated && generated.transform.localScale == scale &&
            generated.GetComponentsInChildren<LODGroup>(true).Length == 1) return generated;

        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(source + ".fbx");
        string paletteName = model == "WheatFarm"
            ? tier == 1 ? "KU_Farm_Palette" : $"KU_Farm_T{tier}_Palette"
            : name + "_Palette";
        var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>($"{directory}/{paletteName}.png");
        if (!fbx || !atlas) throw new InvalidOperationException($"Missing build art for {name}.");
        var material = StarterKingdomAuthoring.Material(name, Color.white);
        material.SetTexture("_BaseMap", atlas);
        material.SetFloat("_Cull", 0);
        material.SetFloat("_Smoothness", .18f);

        var root = new GameObject(targetName);
        try
        {
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
            PrefabUtility.UnpackPrefabInstance(visual, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            visual.transform.SetParent(root.transform, false);
            // The first two Gate models open on the opposite side of their wall slot.
            if (model == "Gate" && tier < 3)
                visual.transform.localRotation = new Quaternion(0, 1, 0, 0) * visual.transform.localRotation;
            foreach (var group in visual.GetComponentsInChildren<LODGroup>(true))
                UnityEngine.Object.DestroyImmediate(group);
            root.transform.localScale = scale;

            var parts = visual.GetComponentsInChildren<Transform>(true);
            var lods = new LOD[3];
            float[] thresholds = { .27f, .12f, .009f };
            for (int i = 0; i < lods.Length; i++)
            {
                var container = parts.Single(part => part.name == $"{model}_T{tier}_LOD{i}");
                container.gameObject.SetActive(true);
                var renderers = container.GetComponentsInChildren<Renderer>(true);
                foreach (var renderer in renderers)
                {
                    renderer.gameObject.SetActive(true);
                    renderer.enabled = true;
                    var materials = renderer.sharedMaterials;
                    Array.Fill(materials, material);
                    renderer.sharedMaterials = materials;
                }
                lods[i] = new LOD(thresholds[i], renderers);
            }

            foreach (var part in parts.Where(part => part.name.StartsWith("COL_", StringComparison.Ordinal)))
            {
                var filter = part.GetComponent<MeshFilter>();
                if (!filter || !filter.sharedMesh) continue;
                var bounds = filter.sharedMesh.bounds;
                var collider = part.gameObject.AddComponent<BoxCollider>();
                collider.center = bounds.center;
                collider.size = bounds.size;
                var renderer = part.GetComponent<Renderer>();
                if (renderer) UnityEngine.Object.DestroyImmediate(renderer);
                UnityEngine.Object.DestroyImmediate(filter);
            }

            var lod = root.AddComponent<LODGroup>();
            lod.SetLODs(lods);
            lod.RecalculateBounds();
            return PrefabUtility.SaveAsPrefabAsset(root, target + ".prefab");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }
}
