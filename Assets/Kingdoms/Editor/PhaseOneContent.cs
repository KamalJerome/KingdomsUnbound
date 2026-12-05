using System;
using System.IO;
using System.Linq;
using Kingdoms;
using UnityEditor;
using UnityEngine;

public static class PhaseOneContent
{
    static readonly Color Grass = new(.35f, .43f, .20f);
    static readonly Color Stone = new(.56f, .51f, .42f);
    static readonly Color Limestone = new(.76f, .69f, .54f);
    static readonly Color Timber = new(.30f, .17f, .095f);
    static readonly Color Red = new(.53f, .18f, .13f);
    static readonly Color Gold = new(.84f, .59f, .23f);
    static readonly Color Leaves = new(.29f, .46f, .19f);
    static readonly Color Water = new(.17f, .52f, .58f);
    static readonly float[] ResearchUpgrades = { 20, 25, 35, 40, 50, 60, 75, 90 };
    const float GrassHeight = .035f;
    const float ResearchGrassHeight = .001f;

    [MenuItem("Tools/Kingdoms Unbound/Bind Phase 1 Content")]
    public static void Bind()
    {
        var catalog = AssetDatabase.LoadAssetAtPath<KingdomCatalog>(StarterKingdomAuthoring.CatalogPath);
        if (!catalog) throw new InvalidOperationException("Create the building catalog first.");
        Bind(catalog, true);
        EditorUtility.SetDirty(catalog);
        AssetDatabase.SaveAssets();
    }

    internal static void Bind(KingdomCatalog catalog, bool refreshPreviews = false)
    {
        Add("academy", "Academy", "A hall for scholars and the kingdom's records. The research tree will open in a later phase.",
            new(10, 8), 3, new Work(64, 50, 40), () => new[]
            {
                StarterKingdomAuthoring.TierPrefab("Academy", 1, BuildAcademyT1Prefab.CreatePrefab),
                StarterKingdomAuthoring.TierPrefab("Academy", 2, BuildAcademyT2Prefab.CreatePrefab)
            });
        Add("military_camp", "Military Camp", "A drill yard and command post. Military research will open in a later phase.",
            new(10, 8), 4, new Work(66, 52, 40), () => new[]
            {
                StarterKingdomAuthoring.TierPrefab("MilitaryCamp", 1, BuildMilitaryCampT1Prefab.CreatePrefab),
                StarterKingdomAuthoring.TierPrefab("MilitaryCamp", 2, BuildMilitaryCampT2Prefab.CreatePrefab)
            });
        AddOrnament("garden", "Garden", "A planted courtyard that adds 3 public order.", new(2, 2), new Work(12, 6), Garden);
        AddOrnament("statue", "Statue", "A carved steward that adds 4 public order.", new(2, 2), new Work(4, 16), Statue);
        AddOrnament("fountain", "Fountain", "A stone fountain that adds 5 public order.", new(3, 3), new Work(12, 22), Fountain);
        AddOrnament("flag_decoration", "Flag", "A heraldic banner that adds 1 public order.", Vector2Int.one, new Work(8, 4), Flag);

        void AddOrnament(string id, string title, string description, Vector2Int size, Work construction, Action<Model> make) =>
            Add(id, title, description, size, 1, construction,
                () => new[] { AuthorOrnament(title, size, make, refreshPreviews) }, true);

        void Add(string id, string title, string description, Vector2Int size, int castle, Work construction,
            Func<GameObject[]> loadModels, bool ornament = false)
        {
            var existing = catalog.buildings.FirstOrDefault(item => item.id == id);
            if (existing != null && !refreshPreviews) return;
            var models = loadModels();
            var heroes = models.Select((model, index) => StarterHudArt.FindHero(model, index + 1)).ToArray();
            float grassHeight = ornament ? GrassHeight : ResearchGrassHeight;
            if (existing != null)
            {
                existing.models = models;
                existing.heroPreviews = heroes;
                existing.grassHeight = grassHeight;
                return;
            }
            catalog.buildings = catalog.buildings.Append(new BuildingDefinition
            {
                id = id, title = title, description = description, category = ornament ? BuildingCategory.Decorations : BuildingCategory.Research,
                footprint = size, requiredCastle = castle, copies = ornament ? CopyRule.Land : CopyRule.Unique,
                construction = construction, models = models, heroPreviews = heroes, grassHeight = grassHeight,
                appearanceStarts = ornament ? new[] { 1 } : new[] { 1, 5 },
                upgrades = ornament ? Array.Empty<Work>() : Enumerable.Range(1, 8).Select(level =>
                    new Work(8 + level * 3, 5 + level * 2, ResearchUpgrades[level - 1])).ToArray()
            }).ToArray();
        }
    }

    static GameObject AuthorOrnament(string name, Vector2Int size, Action<Model> make, bool refreshPreview)
    {
        string folder = $"Assets/Art/Buildings/{name}/Tier01";
        string assetName = $"KU_{name}_T1";
        string unity = folder + "/Unity", previews = folder + "/Previews";
        Directory.CreateDirectory(unity);
        Directory.CreateDirectory(previews);
        AssetDatabase.Refresh();
        string prefabPath = $"{unity}/{assetName}.prefab";
        string heroPath = $"{previews}/{assetName}_Hero.png";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (!prefab)
        {
            var root = new GameObject(assetName);
            try
            {
                var model = new Model(root.transform);
                model.Box("Grass", 0, -.025f, 0, size.x, .12f, size.y, Grass);
                make(model);
                model.Bake($"{unity}/{assetName}_Mesh.asset");
                var bounds = root.GetComponent<MeshFilter>().sharedMesh.bounds;
                var hit = root.AddComponent<BoxCollider>();
                hit.center = bounds.center;
                hit.size = bounds.size;
                prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }
        if (refreshPreview || !File.Exists(heroPath))
        {
            var preview = new PreviewRenderUtility();
            var model = UnityEngine.Object.Instantiate(prefab);
            var bounds = model.GetComponent<MeshRenderer>().bounds;
            preview.AddSingleGO(model);
            try
            {
                preview.camera.clearFlags = CameraClearFlags.SolidColor;
                preview.camera.backgroundColor = new Color(.21f, .15f, .115f);
                preview.camera.nearClipPlane = .1f;
                preview.camera.farClipPlane = 40;
                preview.camera.orthographic = true;
                preview.camera.orthographicSize = bounds.size.magnitude * .48f;
                preview.camera.transform.position = bounds.center + new Vector3(6, 5, 8).normalized * 18;
                preview.camera.transform.LookAt(bounds.center);
                preview.lights[0].transform.rotation = Quaternion.Euler(42, 135, 0);
                preview.lights[0].intensity = 1.25f;
                preview.lights[1].intensity = .38f;
                preview.ambientColor = new Color(.52f, .52f, .49f);
                preview.BeginStaticPreview(new Rect(0, 0, 384, 288));
                preview.Render(true);
                var texture = preview.EndStaticPreview();
                File.WriteAllBytes(heroPath, texture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(heroPath);
            }
            finally { preview.Cleanup(); }
        }
        return prefab;
    }

    sealed class Model
    {
        readonly Transform root;
        public Model(Transform root) => this.root = root;

        public void Box(string name, float x, float y, float z, float w, float h, float d, Color color, float roll = 0) =>
            Part(PrimitiveType.Cube, name, new(x, y, z), new(w, h, d), color, Quaternion.Euler(0, 0, roll));

        public void Round(string name, float x, float y, float z, float diameter, float height, Color color, bool sphere = false) =>
            Part(sphere ? PrimitiveType.Sphere : PrimitiveType.Cylinder, name, new(x, y, z),
                new(diameter, sphere ? height : height * .5f, diameter), color, Quaternion.identity);

        void Part(PrimitiveType type, string name, Vector3 position, Vector3 size, Color color, Quaternion rotation)
        {
            var item = GameObject.CreatePrimitive(type);
            item.name = name;
            item.transform.SetParent(root, false);
            item.transform.SetLocalPositionAndRotation(position, rotation);
            item.transform.localScale = size;
            var paletteName = $"Phase 1 Palette {ColorUtility.ToHtmlStringRGB(color)}";
            item.GetComponent<MeshRenderer>().sharedMaterial = StarterKingdomAuthoring.Material(paletteName, color);
        }

        public void Bake(string path)
        {
            var filters = root.GetComponentsInChildren<MeshFilter>();
            var groups = filters.GroupBy(part => part.GetComponent<MeshRenderer>().sharedMaterial).ToArray();
            var sections = groups.Select(group =>
            {
                var mesh = new Mesh();
                mesh.CombineMeshes(group.Select(part => new CombineInstance
                {
                    mesh = part.sharedMesh, transform = root.worldToLocalMatrix * part.transform.localToWorldMatrix
                }).ToArray());
                return mesh;
            }).ToArray();
            var baked = new Mesh { name = root.name };
            baked.CombineMeshes(sections.Select(mesh => new CombineInstance { mesh = mesh, transform = Matrix4x4.identity }).ToArray(), false);
            foreach (var mesh in sections) UnityEngine.Object.DestroyImmediate(mesh);
            foreach (var part in filters) UnityEngine.Object.DestroyImmediate(part.gameObject);
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (saved)
            {
                EditorUtility.CopySerialized(baked, saved);
                EditorUtility.SetDirty(saved);
                UnityEngine.Object.DestroyImmediate(baked);
            }
            else
            {
                AssetDatabase.CreateAsset(baked, path);
                saved = baked;
            }
            root.gameObject.AddComponent<MeshFilter>().sharedMesh = saved;
            root.gameObject.AddComponent<MeshRenderer>().sharedMaterials = groups.Select(group => group.Key).ToArray();
        }

    }

    static void Garden(Model m)
    {
        m.Box("Courtyard border", 0, .085f, 0, 1.72f, .10f, 1.67f, Limestone);
        m.Box("Soil", 0, .15f, 0, 1.54f, .09f, 1.48f, Timber);
        m.Box("Garden path", 0, .21f, 0, .32f, .04f, 1.48f, Limestone);
        for (int i = 0; i < 6; i++)
        {
            float x = i < 3 ? -.48f : .48f;
            float z = (i % 3 - 1) * .43f;
            m.Round("Planted shrubs", x, .30f, z, .37f, .27f, Leaves, true);
            m.Round("Flowers", x + .07f, .44f, z, .16f, .14f, i % 2 == 0 ? Gold : Red, true);
        }
    }

    static void Statue(Model m)
    {
        m.Box("Plinth", 0, .17f, 0, 1.45f, .26f, 1.28f, Stone);
        m.Box("Pedestal", 0, .45f, 0, .86f, .48f, .75f, Limestone);
        m.Box("Pedestal cap", 0, .72f, 0, 1.02f, .14f, .89f, Stone);
        m.Box("Steward's robe", 0, 1.24f, 0, .62f, .93f, .40f, Limestone);
        m.Box("Steward's shoulder", 0, 1.58f, 0, .73f, .26f, .42f, Limestone);
        m.Round("Carved head", 0, 1.91f, .06f, .37f, .46f, Limestone, true);
        m.Box("Stone ledger", .21f, 1.45f, .27f, .40f, .31f, .15f, Stone, 18);
    }

    static void Fountain(Model m)
    {
        m.Round("Paved foundation", 0, .12f, 0, 2.74f, .19f, Stone);
        m.Round("Basin rim", 0, .30f, 0, 2.36f, .30f, Limestone);
        m.Round("Basin water", 0, .455f, 0, 2.01f, .04f, Water);
        m.Round("Center column", 0, .77f, 0, .35f, .64f, Stone);
        m.Round("Top basin", 0, 1.075f, 0, 1.04f, .17f, Limestone);
        m.Round("Top basin water", 0, 1.171f, 0, .82f, .03f, Water);
        m.Round("Finial", 0, 1.31f, 0, .22f, .32f, Gold, true);
        for (int i = 0; i < 5; i++)
        {
            float angle = i * Mathf.PI * 2 / 5;
            m.Round("Water spill", .47f * Mathf.Cos(angle), .78f, .47f * Mathf.Sin(angle), .065f, .65f, Water);
        }
    }

    static void Flag(Model m) => Banner(m, -.28f, 2.0f, .1f);

    static void Banner(Model m, float x, float height, float z)
    {
        m.Round("Flag footing", x, .11f, z, .30f, .16f, Stone);
        m.Round("Banner pole", x, height * .5f, z, .084f, height, Timber);
        m.Round("Banner finial", x, height + .06f, z, .14f, .14f, Gold, true);
        m.Box("Banner beam", x + .34f, height - .17f, z, .73f, .075f, .075f, Timber);
        m.Box("Banner cloth", x + .37f, height - .54f, z, .64f, .67f, .052f, Red);
        m.Box("Banner stripe", x + .37f, height - .75f, z + .034f, .61f, .08f, .026f, Gold);
        m.Box("Banner mark", x + .37f, height - .45f, z + .036f, .17f, .17f, .025f, Gold, 45);
    }
}
