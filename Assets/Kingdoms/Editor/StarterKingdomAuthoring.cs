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
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class StarterKingdomAuthoring
{
    public const string ScenePath = "Assets/Kingdoms/StarterKingdom.unity";
    public const string CatalogPath = "Assets/Kingdoms/BuildingCatalog.asset";
    public const string AudioSettingsPath = "Assets/Kingdoms/Audio Settings.asset";
    public const string Generated = "Assets/Kingdoms/World";
    const string GateDescription = "A fortified entrance through the kingdom's walls.";

    [MenuItem("Tools/Kingdoms Unbound/Open Starter Kingdom")]
    public static void Open()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (!File.Exists(ScenePath)) Create();
        EditorSceneManager.OpenScene(ScenePath);
    }

    public static void Create()
    {
        if (File.Exists(ScenePath)) throw new InvalidOperationException("The Starter Kingdom scene already exists.");
        Directory.CreateDirectory(Generated);
        AssetDatabase.Refresh();
        var catalog = AssetDatabase.LoadAssetAtPath<KingdomCatalog>(CatalogPath);
        if (!catalog) catalog = CreateCatalog();
        var body = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        if (!body) throw new InvalidOperationException("Import TextMesh Pro Essential Resources before creating the Starter Kingdom.");
        var heading = CreateHeading();

        var previous = SceneManager.GetActiveScene();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        try
        {
            var camera = new GameObject("Kingdom Camera", typeof(Camera), typeof(AudioListener), typeof(KingdomCamera)).GetComponent<Camera>();
            camera.tag = "MainCamera";
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.65f, .76f, .73f);
            camera.fieldOfView = 43;
            camera.farClipPlane = 96;
            StyleCamera(camera);

            var sun = new GameObject("Afternoon Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.35f;
            sun.color = new Color(1f, .89f, .73f);
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(48, -36, 0);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.66f, .73f, .81f);
            RenderSettings.ambientEquatorColor = new Color(.44f, .51f, .49f);
            RenderSettings.ambientGroundColor = new Color(.33f, .27f, .20f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = camera.backgroundColor;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 32;
            RenderSettings.fogEndDistance = 81;

            var grid = StarterLandscape.Create();
            var preview = Material("Preview", new Color(.3f, .9f, .4f, .5f), true, true);
            var selected = SelectionStyle();
            var ui = new GameObject("Kingdom HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
                typeof(GraphicRaycaster), typeof(KingdomHud));
            var canvas = ui.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = ui.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1440, 900);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            ui.GetComponent<KingdomHud>().Configure(canvas, ui.GetComponent<GraphicRaycaster>(), heading, body);
            var input = new GameObject("UI Input", typeof(EventSystem), typeof(InputSystemUIInputModule));
            input.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

            var game = new GameObject("Starter Kingdom").AddComponent<KingdomGame>();
            game.Configure(catalog, camera, camera.GetComponent<KingdomCamera>(), grid, preview, selected, ui.GetComponent<KingdomHud>());
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new InvalidOperationException("Could not save Starter Kingdom.");
            var existing = EditorBuildSettings.scenes.Where(item => item.path != ScenePath).ToArray();
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) }.Concat(existing).ToArray();
            AssetDatabase.SaveAssets();
        }
        finally
        {
            SceneManager.SetActiveScene(previous);
            EditorSceneManager.CloseScene(scene, true);
        }
    }

    public static void StyleCamera(Camera camera)
    {
        var rotation = Quaternion.Euler(47, 24, 0);
        camera.transform.SetPositionAndRotation(new Vector3(10, 0, 10) - rotation * Vector3.forward * 38, rotation);
        var data = camera.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = true;
        data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        data.antialiasingQuality = AntialiasingQuality.High;
    }

    static TMP_FontAsset CreateHeading()
    {
        const string path = "Assets/Kingdoms/Fonts/DejaVuSerif SDF.asset";
        var asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if (asset) return asset;
        var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Kingdoms/Fonts/DejaVuSerif.ttf");
        if (!font) throw new InvalidOperationException("DejaVu Serif font is missing.");
        asset = TMP_FontAsset.CreateFontAsset(font, 72, 8, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024);
        asset.name = "DejaVu Serif";
        AssetDatabase.CreateAsset(asset, path);
        asset.atlasTexture.name = "DejaVu Serif Atlas";
        asset.material.name = "DejaVu Serif SDF";
        AssetDatabase.AddObjectToAsset(asset.atlasTexture, asset);
        AssetDatabase.AddObjectToAsset(asset.material, asset);
        EditorUtility.SetDirty(asset);
        return asset;
    }

    static KingdomCatalog CreateCatalog()
    {
        GameObject[] Art(string folder, string model, int tiers) =>
            Enumerable.Range(1, tiers).Select(tier => StarterBuildingArt.Get(folder, model, tier)).ToArray();

        var catalog = ScriptableObject.CreateInstance<KingdomCatalog>();
        catalog.audioSettings = AssetDatabase.LoadAssetAtPath<KingdomAudioSettings>(AudioSettingsPath);
        var capital = BuildingCategory.Government;
        var production = BuildingCategory.Production;
        var processing = BuildingCategory.Processing;
        var military = BuildingCategory.Military;
        var defense = BuildingCategory.Defense;
        var producer = CopyRule.Production;
        var perimeter = CopyRule.Perimeter;

        catalog.buildings = new[]
        {
            Item("castle", "Castle", "Seat of the kingdom. Castle levels expand construction permissions.", capital, 10, 10,
                CopyRule.Unique, 1, 1, 0, 0, Art("Castle", "Castle", 3)),
            Item("house", "House", "A home for the settlement's villagers.", BuildingCategory.Civic, 3, 3, CopyRule.Housing, 1, 1, 18, 8,
                Art("House", "House", 3)),
            Item("lumberyard", "Lumberyard", "Timber yard for gathering [Wood].", production, 6, 6, producer, 1, 1, 32, 16,
                Art("Lumberyard", "Lumberyard", 3)),
            Item("quarry", "Stone Quarry", "Worksite for extracting [Stone].", production, 6, 6, producer, 1, 1, 28, 20,
                Art("StoneQuarry", "StoneQuarry", 3)),
            Item("farm", "Wheat Farm", "Fields and farmstead for growing [Wheat].", production, 6, 6, producer, 1, 1, 34, 14,
                Art("WheatFarm", "WheatFarm", 3)),
            Item("mine", "Iron Mine", "Mine for extracting [Iron Ore].", production, 6, 6, producer, 1, 1, 36, 28,
                Art("IronMine", "IronMine", 3)),
            Item("bakery", "Bakery", "Hearth and ovens for processing [Wheat] into [Food].", processing, 6, 6, CopyRule.Processing, 1, 1, 32, 22,
                Art("Bakery", "Bakery", 3)),
            Item("foundry", "Foundry", "Furnaces for processing [Iron Ore] into [Iron].", processing, 6, 6, CopyRule.Processing, 1, 1, 38, 34,
                Art("Foundry", "Foundry", 3)),
            Item("storehouse", "Storehouse", "Adds capacity for every kingdom resource.", BuildingCategory.Economy, 5, 7,
                CopyRule.Storehouse, 1, 2, 30, 25, StorehouseModels()),
            Item("barracks", "Barracks", "Training grounds for the kingdom's infantry.", military, 10, 8, CopyRule.Fixed, 1, 2, 50, 35,
                Art("Barracks", "Barracks", 3)),
            Item("stables", "Stables", "Stalls and paddock for the kingdom's horses.", military, 10, 8, CopyRule.Fixed, 1, 3, 54, 38,
                Art("Stables", "Stables", 3)),
            Item("wall_segment", "Wall", "A wooden section of the outer defenses.", defense, 2, 2, perimeter, 1, 1, 0, 0,
                Art("WallSegments", "Wall", 1), false),
            Item("gate", "Gate", GateDescription, defense, 6, 2, perimeter, 1, 1, 0, 0,
                Art("Gates", "Gate", 1), false),
            Item("corner_tower", "Tower", "A tower joining two adjacent walls.", defense, 3, 3, perimeter, 1, 1, 0, 0,
                Art("Towers", "Tower", 1), false)
        };
        foreach (var item in catalog.buildings)
        {
            (item.storagePerResource, item.additionalStoragePerLevel) = item.id switch
            {
                "castle" => (1000, 250),
                "storehouse" => (2500, 625),
                _ => (0, 0)
            };
            item.production = item.id switch
            {
                "lumberyard" => Producer(Resource.Wood, 2, 5),
                "quarry" => Producer(Resource.Stone, 2, 6),
                "farm" => Producer(Resource.Wheat, 3, 8),
                "mine" => Producer(Resource.IronOre, 3, 9),
                "bakery" => Processor(Resource.Wheat, Resource.Food, 12),
                "foundry" => Processor(Resource.IronOre, Resource.Iron, 15),
                _ => default
            };
        }
        ConfigureStarterLayout(catalog);
        BindFortifications(catalog);
        StarterBuildingArt.BindConstructionArt(catalog);
        BindMoat(catalog);
        BindAdditionalBuildings(catalog);
        PhaseOneContent.Bind(catalog);
        ApplyBuildingTimings(catalog);
        StarterHudArt.Bind(catalog);
        AssetDatabase.CreateAsset(catalog, CatalogPath);
        return catalog;
    }

    internal static void ApplyBuildingTimings(KingdomCatalog catalog)
    {
        float[] standard = { 10, 12, 18, 20, 24, 30, 36, 45 };
        float[] castle = { 20, 30, 45, 55, 65, 80, 100, 120 };
        float[] military = { 20, 25, 35, 40, 50, 60, 75, 90 };
        float[] walls = { 1, 1.25f, 1.5f, 1.75f, 2, 2.25f, 2.5f, 2.75f };
        float[] halfWalls = { .5f, .625f, .75f, .875f, 1, 1.125f, 1.25f, 1.375f };
        float[] towers = { 3, 4, 5, 6, 7, 8, 9, 10 };
        float[] gate = { 10, 12, 16, 20, 24, 28, 34, 40 };

        foreach (var item in catalog.buildings)
        {
            (float build, float[] upgrades) = item.id switch
            {
                "castle" => (0, castle),
                "house" => (4, standard),
                "lumberyard" or "quarry" => (5, standard),
                "farm" => (7, standard),
                "mine" => (8, standard),
                "bakery" => (10, standard),
                "foundry" => (12, standard),
                "storehouse" => (15, standard),
                "barracks" or "armory" => (35, military),
                "stables" => (40, military),
                "workshop" or "marketplace" => (25, standard),
                "watchtower" => (18, standard),
                "treasury" => (35, standard),
                "tavern" => (15, standard),
                "hospital" => (22, standard),
                "trading_post" => (30, Array.Empty<float>()),
                "wall_segment" => (1, walls),
                "wall_end" => (.5f, halfWalls),
                "corner_tower" => (3, towers),
                "gate" => (4, gate),
                "moat" => (.25f, Array.Empty<float>()),
                _ => (item.construction.seconds, null)
            };
            if (upgrades == null) continue;
            if (item.upgrades.Length != upgrades.Length)
                throw new InvalidOperationException($"The timing schedule for {item.title} has the wrong number of levels.");
            item.construction.seconds = build;
            for (int i = 0; i < upgrades.Length; i++) item.upgrades[i].seconds = upgrades[i];
        }
    }

    internal static void BindAdditionalBuildings(KingdomCatalog catalog)
    {
        int[] threeTiers = { 1, 4, 7 };
        Add("workshop", "Workshop", "A workshop for crafting defensive tools.", BuildingCategory.Engineering, 8,
            (3, 1), new Work(48, 32, 25), MilitaryGrassHeight, threeTiers,
            BuildWorkshopT1Prefab.CreatePrefab, BuildWorkshopT2Prefab.CreatePrefab, BuildWorkshopT3Prefab.CreatePrefab);
        Add("armory", "Armory", "An armory for outfitting the kingdom's forces.", BuildingCategory.Engineering, 8,
            (4, 1), new Work(60, 44, 35), MilitaryGrassHeight, threeTiers,
            BuildArmoryT1Prefab.CreatePrefab, BuildArmoryT2Prefab.CreatePrefab, BuildArmoryT3Prefab.CreatePrefab);
        Add("watchtower", "Watchtower", "A tall lookout overlooking the kingdom's approaches.", BuildingCategory.Defense, 3,
            (3, 1), new Work(42, 34, 18), .016f, threeTiers,
            BuildWatchtowerT1Prefab.CreatePrefab, BuildWatchtowerT2Prefab.CreatePrefab, BuildWatchtowerT3Prefab.CreatePrefab);
        Add("marketplace", "Marketplace", "An open-air square lined with stalls and merchant carts.", BuildingCategory.Economy, 8,
            (3, 1), new Work(52, 38, 25), .040f, new[] { 1 }, BuildMarketplaceT1Prefab.CreatePrefab);
        Add("treasury", "Treasury", "A guarded vault for the kingdom's valuables.", BuildingCategory.Economy, 7,
            (1, 25), new Work(65, 54, 35), .030f, new[] { 1, 5 },
            BuildTreasuryT1Prefab.CreatePrefab, BuildTreasuryT2Prefab.CreatePrefab);
        Add("tavern", "Tavern", "A gathering place for villagers and travelers.", BuildingCategory.Civic, 5,
            (2, 1), new Work(36, 24, 15), .020f, new[] { 1 }, BuildTavernT1Prefab.CreatePrefab);
        Add("hospital", "Hospital", "A place to care for the injured.", BuildingCategory.Civic, 6,
            (4, 1), new Work(44, 34, 22), .020f, threeTiers,
            BuildHospitalT1Prefab.CreatePrefab, BuildHospitalT2Prefab.CreatePrefab, BuildHospitalT3Prefab.CreatePrefab);
        var tradingPost = Add("trading_post", "Trading Post", "An outpost for exchanging goods with other kingdoms in multiplayer.",
            BuildingCategory.Economy, 8, (5, 1), new Work(55, 40, 30), .025f, new[] { 1 }, BuildTradingPostT1Prefab.CreatePrefab);
        if (tradingPost != null)
        {
            tradingPost.upgrades = Array.Empty<Work>();
            tradingPost.buildUnavailableReason = "Requires multiplayer.";
        }

        BuildingDefinition Add(string id, string title, string description, BuildingCategory category, int size,
            (int castle, int player) unlock, Work construction, float grassHeight, int[] tierStarts, params Action[] builders)
        {
            if (catalog.buildings.Any(item => item.id == id)) return null;
            string assetName = title.Replace(" ", "");
            var models = builders.Select((build, index) => TierPrefab(assetName, index + 1, build)).ToArray();
            var item = Item(id, title, description, category, size, size,
                CopyRule.Unique, 1, unlock.castle, construction.cost.wood, construction.cost.stone, models);
            item.requiredPlayer = unlock.player;
            item.construction = construction;
            item.grassHeight = grassHeight;
            item.appearanceStarts = tierStarts;
            item.heroPreviews = models.Select((model, index) => StarterHudArt.FindHero(model, index + 1)).ToArray();
            catalog.buildings = catalog.buildings.Append(item).ToArray();
            return item;
        }
    }

    internal static void BindMoat(KingdomCatalog catalog)
    {
        const string folder = "Assets/Art/Buildings/Moat";
        var variants = new[] { "Straight", "CornerOuter", "CornerInner", "BridgeCrossing" };
        var modules = variants.Select(name => AssetDatabase.LoadAssetAtPath<GameObject>($"{folder}/Unity/KU_Moat_{name}.prefab")).ToArray();
        if (modules.Any(module => !module))
        {
            BuildMoatPrefabs.Create();
            modules = variants.Select(name => AssetDatabase.LoadAssetAtPath<GameObject>($"{folder}/Unity/KU_Moat_{name}.prefab")).ToArray();
        }
        catalog.moatModules = modules;
        if (catalog.buildings.All(item => item.id != "moat"))
            catalog.buildings = catalog.buildings.Append(new BuildingDefinition
            {
                id = "moat", title = "Moat", description = "A three-tile trench with a bridge at the Gate.",
                category = BuildingCategory.Defense, copies = CopyRule.Perimeter, footprint = new Vector2Int(2, 3),
                movable = false, construction = new Work(1, 1, .25f), appearanceStarts = new[] { 1 },
                heroPreviews = new[] { AssetDatabase.LoadAssetAtPath<Texture2D>($"{folder}/Previews/Hero.png") }
            }).ToArray();
    }

    [MenuItem("Tools/Kingdoms Unbound/Bind Fortifications")]
    public static void BindFortifications()
    {
        var catalog = AssetDatabase.LoadAssetAtPath<KingdomCatalog>(CatalogPath);
        if (!catalog) throw new InvalidOperationException("Create the starter catalog first.");
        BindFortifications(catalog);
        ApplyBuildingTimings(catalog);
        StarterHudArt.Bind(catalog);
        EditorUtility.SetDirty(catalog);
        AssetDatabase.SaveAssets();
    }

    static void BindFortifications(KingdomCatalog catalog)
    {
        foreach (var definition in catalog.buildings.Where(item => item.copies == CopyRule.Perimeter && item.id != "moat"))
        {
            var (folder, model, wood, stone, seconds) = definition.id switch
            {
                "wall_segment" => ("WallSegments", "Wall", 6, 4, 1f),
                "wall_end" => ("WallSegments", "Wall", 3, 2, .5f),
                "corner_tower" => ("Towers", "Tower", 18, 12, 3f),
                "gate" => ("Gates", "Gate", 20, 14, 4f),
                _ => throw new InvalidOperationException($"Unknown defense {definition.id}.")
            };
            definition.models = new GameObject[3];
            definition.appearanceStarts = new[] { 1, 4, 7 };
            for (int i = 0; i < 3; i++)
            {
                int tier = i + 1;
                string path = $"Assets/Art/Buildings/{folder}/Tier0{tier}/Unity/KU_{model}_T{tier}.fbx";
                if (AssetImporter.GetAtPath(path) is ModelImporter importer && !importer.isReadable)
                {
                    importer.isReadable = true;
                    importer.SaveAndReimport();
                }
                definition.models[i] = StarterBuildingArt.Get(folder, model, tier, definition.id == "wall_end");
            }
            if (definition.id == "corner_tower") definition.description = "A tower joining two adjacent walls.";
            if (definition.upgrades.Length != 0) continue;
            definition.construction = new Work(wood, stone, seconds);
            definition.upgrades = Enumerable.Range(2, 8).Select(level =>
                new Work(Math.Max(1, wood * level / 3), Math.Max(1, stone * level / 3), seconds * (.5f + level * .25f))).ToArray();
        }
    }

    static Production Producer(Resource output, int yield, int seconds) => new()
    {
        output = output, yield = yield, additionalYieldPerLevel = 1, cycleSeconds = seconds
    };

    static Production Processor(Resource input, Resource output, int seconds) => new()
    {
        input = input, output = output, inputAmount = 3, yield = 1, additionalYieldPerLevel = 1, cycleSeconds = seconds,
        initialOutputLimit = 80, additionalOutputLimitPerLevel = 40,
        initialReserveLimit = 20, additionalReserveLimitPerLevel = 10
    };

    public static void RefreshBuildingArt()
    {
        var catalog = AssetDatabase.LoadAssetAtPath<KingdomCatalog>(CatalogPath);
        if (!catalog) throw new InvalidOperationException("Create the Starter Kingdom first.");
        foreach (var definition in catalog.buildings)
        {
            if (definition.id is "workshop" or "armory" or "watchtower" or "marketplace" or "treasury"
                or "tavern" or "hospital" or "trading_post") continue;
            if (definition.id == "storehouse")
            {
                definition.models = StorehouseModels();
                definition.grassHeight = StorehouseGrassHeight;
                continue;
            }
            for (int index = 0; index < definition.models.Length; index++)
            {
                int tier = index + 1;
                string model = definition.models[index].name.Split('_')[1];
                string folder = model switch
                {
                    "Gate" => "Gates",
                    "Wall" => "WallSegments",
                    "Tower" => "Towers",
                    _ => model
                };
                definition.models[index] = StarterBuildingArt.Get(folder, model, tier, definition.id == "wall_end");
            }
        }
        StarterHudArt.Bind(catalog);
        EditorUtility.SetDirty(catalog);
        AssetDatabase.SaveAssets();
    }

    static void ConfigureStarterLayout(KingdomCatalog catalog)
    {
        var castle = catalog.buildings.Single(item => item.id == "castle");
        castle.movable = true;
        var wall = catalog.buildings.Single(item => item.id == "wall_segment");
        wall.title = "Wall";
        var gate = catalog.buildings.Single(item => item.id == "gate");
        gate.footprint = new Vector2Int(6, 2);
        gate.description = GateDescription;
        if (gate.models.Length == 0) gate.models = new[] { StarterBuildingArt.Get("Gates", "Gate", 1) };
        if (!catalog.buildings.Any(item => item.id == "wall_end"))
        {
            var end = Item("wall_end", "Wall", wall.description, BuildingCategory.Defense, 1, 2, CopyRule.Perimeter,
                1, 1, 0, 0, new[] { StarterBuildingArt.Get("WallSegments", "Wall", 1, true) }, false);
            catalog.buildings = catalog.buildings.Append(end).ToArray();
        }
        foreach (var item in catalog.buildings)
            item.grassHeight = item.id switch
            {
                "castle" or "lumberyard" => .030f,
                "house" => .042f,
                "farm" => .028f,
                "quarry" or "mine" => .023f,
                "barracks" => .050f,
                "stables" => .060f,
                "bakery" or "foundry" or "wall_segment" or "wall_end" or "corner_tower" => .025f,
                "gate" => .025f,
                "storehouse" => StorehouseGrassHeight,
                "workshop" or "armory" => MilitaryGrassHeight,
                _ => item.grassHeight
            };
    }

    static Material SelectionStyle()
    {
        var shader = Shader.Find("Kingdoms/Selection Silhouette");
        if (!shader) throw new InvalidOperationException("The selection silhouette shader could not be loaded.");
        var style = Material("Selection", Color.white, shader: shader);
        style.SetColor("_Color", new Color(1f, .88f, .40f, .89f));
        EditorUtility.SetDirty(style);
        return style;
    }

    [MenuItem("Tools/Kingdoms Unbound/Apply Starter Layout")]
    public static void ApplyStarterLayout()
    {
        if (SceneManager.GetActiveScene().path != ScenePath || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Open Starter Kingdom in Edit Mode before applying the layout.");
        var game = UnityEngine.Object.FindAnyObjectByType<KingdomGame>();
        var camera = Camera.main;
        var hud = UnityEngine.Object.FindAnyObjectByType<KingdomHud>();
        var catalog = AssetDatabase.LoadAssetAtPath<KingdomCatalog>(CatalogPath);
        var preview = AssetDatabase.LoadAssetAtPath<Material>($"{Generated}/Preview.mat");
        var oldLandscape = GameObject.Find("Scenic Landscape");
        if (!catalog || !game || !camera || !hud || !preview)
            throw new InvalidOperationException("Starter Kingdom is missing scene setup.");

        ConfigureStarterLayout(catalog);
        var grid = StarterLandscape.Create();
        game.Configure(catalog, camera, camera.GetComponent<KingdomCamera>(), grid, preview, SelectionStyle(), hud);
        if (oldLandscape) UnityEngine.Object.DestroyImmediate(oldLandscape);
        EditorUtility.SetDirty(catalog);
        EditorSceneManager.MarkSceneDirty(game.gameObject.scene);
        AssetDatabase.SaveAssets();
    }

    static BuildingDefinition Item(string id, string title, string description, BuildingCategory category, int width, int depth,
        CopyRule copies, int cap, int required, int wood, int stone, GameObject[] models, bool movable = true)
    {
        return new BuildingDefinition
        {
            id = id, title = title, description = description, category = category,
            footprint = new Vector2Int(width, depth), copies = copies, fixedCap = cap, requiredCastle = required,
            inCatalog = copies != CopyRule.Perimeter, movable = movable,
            construction = new Work(wood, stone),
            upgrades = copies == CopyRule.Perimeter ? Array.Empty<Work>() : Enumerable.Range(1, 8)
                .Select(i => new Work((id == "castle" ? 26 : 8) + 3 * i,
                    (id == "castle" ? 18 : 5) + 2 * i, i == 3 || i == 6 ? 2 : 0)).ToArray(),
            models = models,
            appearanceStarts = copies == CopyRule.Perimeter ? new[] { 1 } : new[] { 1, 4, 7 }
        };
    }

    const float StorehouseGrassHeight = .015f;
    const float MilitaryGrassHeight = .012f;

    static GameObject[] StorehouseModels() => new[]
    {
        TierPrefab("Storehouse", 1, BuildStorehouseT1Prefab.CreatePrefab),
        TierPrefab("Storehouse", 2, BuildStorehouseT2Prefab.CreatePrefab),
        TierPrefab("Storehouse", 3, BuildStorehouseT3Prefab.CreatePrefab)
    };

    internal static GameObject TierPrefab(string name, int tier, Action build)
    {
        string path = $"Assets/Art/Buildings/{name}/Tier{tier:00}/Unity/KU_{name}_T{tier}.prefab";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab) return prefab;
        build();
        prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (!prefab) throw new InvalidOperationException($"Could not build the prefab at {path}.");
        return prefab;
    }

    public static Material Material(string label, Color color, bool unlit = false, bool transparent = false, Shader shader = null)
    {
        string path = $"{Generated}/{label}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(shader ? shader : Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        if (shader) material.shader = shader;
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", .06f);
        if (transparent)
        {
            material.SetFloat("_Surface", 1);
            material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
        }
        EditorUtility.SetDirty(material);
        return material;
    }
}

