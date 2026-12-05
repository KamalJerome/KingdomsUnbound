using System;
using System.IO;
using System.Linq;
using Kingdoms;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore;

public static class StarterHudArt
{
    [MenuItem("Tools/Kingdoms Unbound/Bind HUD Art")]
    public static void BindStarterArt()
    {
        var catalog = AssetDatabase.LoadAssetAtPath<KingdomCatalog>(StarterKingdomAuthoring.CatalogPath);
        if (!catalog) throw new InvalidOperationException("Create the Starter Kingdom catalog first.");
        Bind(catalog);
        EditorUtility.SetDirty(catalog);
        AssetDatabase.SaveAssets();
    }

    public static void Bind(KingdomCatalog catalog)
    {
        catalog.woodIcon = RequireTexture("Assets/Art/Icons/Wood Icon.png");
        catalog.coinIcon = RequireTexture("Assets/Art/Icons/Coin Icon.png");
        catalog.stoneIcon = RequireTexture("Assets/Art/Icons/Stone Icon.png");
        catalog.wheatIcon = RequireTexture("Assets/Art/Icons/Wheat Icon.png");
        catalog.ironOreIcon = RequireTexture("Assets/Art/Icons/Iron Ore Icon.png");
        catalog.foodIcon = RequireTexture("Assets/Art/Icons/Food Icon.png");
        catalog.ironIcon = RequireTexture("Assets/Art/Icons/Iron Icon.png");
        catalog.resourceSprites = ResourceSprites();
        Texture2D Emblem(string name) => RequireTexture($"Assets/Art/Icons/Emblems/{name}.png");
        catalog.resourcesEmblem = Emblem("Right_Leaning_Hammer");
        catalog.militaryEmblem = Emblem("Crossed_Swords");
        catalog.civicEmblem = Emblem("House");
        catalog.engineeringEmblem = Emblem("Gear");
        catalog.researchEmblem = Emblem("Open_Book");
        catalog.defensesEmblem = Emblem("Castle");
        catalog.economyEmblem = Emblem("Stacked_Boxes");
        catalog.crownEmblem = Emblem("Crown");
        catalog.shieldEmblem = Emblem("Shield");
        catalog.decorationsEmblem = Emblem("Decorations");
        BindControlEmblems(catalog);
        catalog.layoutShader = Shader.Find("Kingdoms/Layout Overlay");
        catalog.constructionFlourishShader = Shader.Find("Kingdoms/Construction Flourish");

        foreach (var item in catalog.buildings)
        {
            if (item.id == "moat") continue;
            item.inCatalog = item.id switch
            {
                "castle" or "wall_end" => false,
                "wall_segment" or "corner_tower" or "gate" => true,
                _ => item.inCatalog
            };
            int previews = item.copies == CopyRule.Perimeter ? 3 : item.models.Length;
            item.heroPreviews = item.inCatalog || item.id == "castle" ? new Texture2D[previews] : Array.Empty<Texture2D>();
            for (int i = 0; i < item.heroPreviews.Length; i++)
                item.heroPreviews[i] = FindHero(item.models[0], i + 1);
        }
    }

    internal static void BindControlEmblems(KingdomCatalog catalog)
    {
        Texture2D Emblem(string name) => RequireTexture($"Assets/Art/Icons/Emblems/{name}.png");
        catalog.worldEmblem = Emblem("Internet_Globe");
        catalog.focusEmblem = Emblem("Eye");
        catalog.gridEmblem = Emblem("Grid_3x3");
        catalog.infoEmblem = Emblem("Info");
        catalog.profileEmblem = Emblem("Profile_Placeholder");
        catalog.checkboxEmblem = Emblem("Square_Outline");
        catalog.checkmarkEmblem = Emblem("Green_Tick");
        catalog.actionRingEmblem = Emblem("Circle_Outline");
        catalog.previousEmblem = Emblem("Chevron_Left");
        catalog.nextEmblem = Emblem("Chevron_Right");
    }

    static TMP_SpriteAsset ResourceSprites()
    {
        string path = $"{StarterKingdomAuthoring.Generated}/Resource Icons.asset";
        var cached = AssetDatabase.LoadAssetAtPath<TMP_SpriteAsset>(path);
        if (cached) return cached;

        string[] resources = { "Wood", "Stone", "Wheat", "Iron Ore", "Iron", "Food" };
        var icons = resources.Select(name => RequireTexture($"Assets/Art/Icons/{name} Icon.png")).ToArray();
        var shader = Shader.Find("TextMeshPro/Sprite");
        if (!shader) throw new InvalidOperationException("The TextMesh Pro sprite shader is missing.");
        var root = ScriptableObject.CreateInstance<TMP_SpriteAsset>();
        root.name = "Resource Icons";
        root.fallbackSpriteAssets = new System.Collections.Generic.List<TMP_SpriteAsset>();
        AssetDatabase.CreateAsset(root, path);

        for (int index = 0; index < icons.Length; index++)
        {
            var texture = icons[index];
            var sprites = index == 0 ? root : ScriptableObject.CreateInstance<TMP_SpriteAsset>();
            if (sprites != root)
            {
                sprites.name = resources[index] + " Sprite";
                AssetDatabase.AddObjectToAsset(sprites, root);
                root.fallbackSpriteAssets.Add(sprites);
            }
            var serialized = new SerializedObject(sprites);
            serialized.FindProperty("m_Version").stringValue = "1.1.0";
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var material = new Material(shader) { name = resources[index] + " Icon", mainTexture = texture };
            AssetDatabase.AddObjectToAsset(material, root);
            sprites.material = material;
            sprites.spriteSheet = texture;
            sprites.faceInfo = new FaceInfo { pointSize = 64, scale = 1, ascentLine = 50, descentLine = -14 };
            float scale = 64f / Mathf.Max(texture.width, texture.height);
            var metrics = new GlyphMetrics(texture.width * scale, texture.height * scale, 1, 50, texture.width * scale + 2);
            var glyph = new TMP_SpriteGlyph(0, metrics, new GlyphRect(0, 0, texture.width, texture.height), 1, 0);
            sprites.spriteGlyphTable.Add(glyph);
            sprites.spriteCharacterTable.Add(new TMP_SpriteCharacter(0xFFFE, sprites, glyph)
            {
                name = resources[index].ToLowerInvariant().Replace(' ', '_'),
                scale = 1
            });
            sprites.UpdateLookupTables();
            EditorUtility.SetDirty(sprites);
        }

        EditorUtility.SetDirty(root);
        return root;
    }

    internal static Texture2D FindHero(GameObject model, int tier)
    {
        string assetName = model.name.Split('_')[1];
        string categoryFolder = assetName switch
        {
            "Wall" => "WallSegments",
            "Tower" => "Towers",
            "Gate" => "Gates",
            _ => assetName
        };
        string folder = $"Assets/Art/Buildings/{categoryFolder}/Tier{tier:00}/Previews";
        string hero = $"{folder}/{assetName}_T{tier}_Hero.png";
        if (File.Exists(hero)) return RequireTexture(hero);
        var path = Directory.EnumerateFiles(folder, "*_Hero.png").Single();
        return RequireTexture(path.Replace('\\', '/'));
    }

    static Texture2D RequireTexture(string path)
    {
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (!texture) throw new InvalidOperationException($"HUD art could not be loaded at {path}.");
        return texture;
    }
}
