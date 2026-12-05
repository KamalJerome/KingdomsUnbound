// Copy the Unity folder into your project's Assets folder.
// Then use Tools > Kingdoms Unbound > Create Foundry T3 Prefab.
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class BuildFoundryT3Prefab
{
    [MenuItem("Tools/Kingdoms Unbound/Create Foundry T3 Prefab")]
    public static void CreatePrefab()
    {
        var paths = AssetDatabase.FindAssets("KU_Foundry_T3 t:Model")
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => Path.GetFileName(p) == "KU_Foundry_T3.fbx").ToArray();
        if (paths.Length != 1)
            throw new System.InvalidOperationException("Expected one KU_Foundry_T3.fbx in Assets.");
        string folder = Path.GetDirectoryName(paths[0]).Replace('\\', '/');
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (!shader) throw new System.InvalidOperationException("The URP Lit shader is required.");
        string texturePath = folder + "/KU_Foundry_T3_Palette.png";
        var importer = AssetImporter.GetAtPath(texturePath) as TextureImporter;
        if (!importer) throw new System.IO.FileNotFoundException(texturePath);
        importer.sRGBTexture = true;
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false; // Constant UV swatches: no texture detail to minify.
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
        string matPath = folder + "/KU_Foundry_T3_URP.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (!material) { material = new Material(shader); AssetDatabase.CreateAsset(material, matPath); }
        material.shader = shader;
        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
        material.SetColor("_BaseColor", Color.white);
        material.SetFloat("_Smoothness", .18f);
        material.SetFloat("_Metallic", 0);
        material.SetFloat("_Cull", 0); // Consistent stylized atlas shading.
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(paths[0]);
        var instance = Object.Instantiate(model);
        try
        {
            instance.name = "KU_Foundry_T3";
            var transforms = instance.GetComponentsInChildren<Transform>(true);
            var group = instance.AddComponent<LODGroup>();
            var lods = new LOD[3];
            float[] transitions = { .45f, .20f, .025f };
            for (int i = 0; i < 3; i++)
            {
                var parent = transforms.Single(t => t.name == "Foundry_T3_LOD" + i);
                parent.gameObject.SetActive(true);
                var renderers = parent.GetComponentsInChildren<Renderer>(true);
                foreach (var renderer in renderers)
                {
                    renderer.gameObject.SetActive(true);
                    renderer.enabled = true;
                    renderer.sharedMaterial = material;
                }
                lods[i] = new LOD(transitions[i], renderers);
            }
            foreach (var transform in transforms.Where(t => t.name.StartsWith("COL_")))
            {
                var filter = transform.GetComponent<MeshFilter>();
                if (!filter || !filter.sharedMesh) continue;
                Bounds bounds = filter.sharedMesh.bounds;
                var box = transform.gameObject.AddComponent<BoxCollider>();
                box.center = bounds.center;
                box.size = bounds.size;
                var renderer = transform.GetComponent<MeshRenderer>();
                if (renderer) Object.DestroyImmediate(renderer);
                Object.DestroyImmediate(filter);
            }
            // Recreate the warm chamber light at the exported Blender socket.
            var ovenSocket = transforms.Single(t => t.name == "Foundry_T3_FurnaceGlowSocket");
            var glowObject = new GameObject("Furnace Glow");
            glowObject.transform.SetParent(ovenSocket, false);
            var glow = glowObject.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(1f, .42f, .10f);
            glow.intensity = 4.5f;
            glow.range = 2.0f;
            glow.shadows = LightShadows.None;
            group.SetLODs(lods);
            group.RecalculateBounds();
            group.fadeMode = LODFadeMode.None;
            PrefabUtility.SaveAsPrefabAsset(instance, folder + "/KU_Foundry_T3.prefab");
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssets();
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(folder + "/KU_Foundry_T3.prefab");
            Debug.Log("Created Foundry T3 prefab: URP atlas, three LOD levels, sixteen static colliders.");
        }
        finally { Object.DestroyImmediate(instance); }
    }
}






