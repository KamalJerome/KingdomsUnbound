using System;
using System.Linq;
using UnityEngine;

namespace Kingdoms
{
    public enum CopyRule { Fixed, Unique, Production, Storehouse, Perimeter, Housing, Processing, Land }
    public enum BuildingCategory { Government, Civic, Production, Processing, Military, Economy, Defense, Engineering, Research, Decorations }
    public enum Resource { Wood, Stone, Wheat, IronOre, Food, Iron }

    public static class ResourcesList
    {
        public static readonly System.Collections.Generic.IReadOnlyList<Resource> All =
            Array.AsReadOnly((Resource[])Enum.GetValues(typeof(Resource)));
        public static string Name(this Resource resource) => resource == Resource.IronOre ? "Iron Ore" : resource.ToString();
    }

    [Serializable]
    public struct Materials
    {
        [Min(0)] public int wood, stone, wheat, ironOre, food, iron;

        public Materials(int wood, int stone, int wheat = 0, int ironOre = 0, int food = 0, int iron = 0)
        {
            this.wood = wood;
            this.stone = stone;
            this.wheat = wheat;
            this.ironOre = ironOre;
            this.food = food;
            this.iron = iron;
        }

        public int this[Resource resource]
        {
            get => resource switch
            {
                Resource.Wood => wood,
                Resource.Stone => stone,
                Resource.Wheat => wheat,
                Resource.IronOre => ironOre,
                Resource.Food => food,
                Resource.Iron => iron,
                _ => throw new ArgumentOutOfRangeException(nameof(resource))
            };
            set
            {
                switch (resource)
                {
                    case Resource.Wood: wood = value; break;
                    case Resource.Stone: stone = value; break;
                    case Resource.Wheat: wheat = value; break;
                    case Resource.IronOre: ironOre = value; break;
                    case Resource.Food: food = value; break;
                    case Resource.Iron: iron = value; break;
                    default: throw new ArgumentOutOfRangeException(nameof(resource));
                }
            }
        }

        public override string ToString()
        {
            var stock = this;
            var amounts = ResourcesList.All.Where(resource => stock[resource] > 0)
                .Select(resource => $"{stock[resource]} {resource.Name()}");
            var text = string.Join(" / ", amounts);
            return text.Length == 0 ? "Free" : text;
        }

        public bool Covers(Materials cost) => wood >= cost.wood && stone >= cost.stone && wheat >= cost.wheat &&
            ironOre >= cost.ironOre && food >= cost.food && iron >= cost.iron;

        public Materials Pay(Materials cost) => new(wood - cost.wood, stone - cost.stone, wheat - cost.wheat,
            ironOre - cost.ironOre, food - cost.food, iron - cost.iron);
        public Materials Add(Materials amount) => new(wood + amount.wood, stone + amount.stone, wheat + amount.wheat,
            ironOre + amount.ironOre, food + amount.food, iron + amount.iron);
    }

    [Serializable]
    public struct Production
    {
        public Resource output, input;
        [Min(0)] public int yield, additionalYieldPerLevel, inputAmount;
        [Min(0)] public int cycleSeconds;
        [Min(0)] public int initialOutputLimit, additionalOutputLimitPerLevel;
        [Min(0)] public int initialReserveLimit, additionalReserveLimitPerLevel;

        public bool Enabled => cycleSeconds > 0 && yield > 0;
        public bool IsProcessor => Enabled && inputAmount > 0;
        public int YieldAt(int level) => yield + additionalYieldPerLevel * (level - 1);
        public int MaxOutputLimit(int level) => initialOutputLimit + additionalOutputLimitPerLevel * (level - 1);
        public int MaxReserveLimit(int level) => Math.Max(IsProcessor ? 1 : 0,
            initialReserveLimit + additionalReserveLimitPerLevel * (level - 1));
    }

    [Serializable]
    public struct Work
    {
        public Materials cost;
        [Min(0)] public float seconds;
        public Work(int wood, int stone, float seconds = 0)
        {
            cost = new Materials(wood, stone);
            this.seconds = seconds;
        }
    }

    [Serializable]
    public sealed class BuildingDefinition
    {
        public string id, title, description;
        public BuildingCategory category;
        public Vector2Int footprint;
        [Min(1)] public int requiredCastle = 1;
        [Min(1)] public int requiredPlayer = 1;
        public string buildUnavailableReason;
        public CopyRule copies;
        [Min(1)] public int fixedCap = 1;
        public bool inCatalog = true, movable = true;
        public Work construction;
        public Work[] upgrades = Array.Empty<Work>();
        public Production production;
        [Min(0)] public int storagePerResource, additionalStoragePerLevel;
        public GameObject[] models = Array.Empty<GameObject>();
        public Texture2D[] heroPreviews = Array.Empty<Texture2D>();
        [Tooltip("Height of the authored grass surface above the prefab origin, in metres.")]
        public float grassHeight;
        public int[] appearanceStarts = { 1, 4, 7 };

        public int MaxLevel => upgrades.Length + 1;
        public int StorageAt(int level) => storagePerResource + additionalStoragePerLevel * (level - 1);
        public int Tier(int level)
        {
            int tier = 0;
            for (int i = 1; i < appearanceStarts.Length && level >= appearanceStarts[i]; i++) tier = i;
            return tier + 1;
        }

        public int Cap(int castle) => copies switch
        {
            CopyRule.Unique => 1,
            CopyRule.Production or CopyRule.Housing => 2 * castle + 1,
            CopyRule.Processing => (castle + 1) / 2,
            CopyRule.Storehouse => castle < 2 ? 0 : castle < 4 ? 1 : castle < 7 ? 3 : 5,
            CopyRule.Perimeter => 0,
            CopyRule.Land => int.MaxValue,
            _ => fixedCap
        };

        public Vector2Int Size(int turn) => (turn & 1) == 0 ? footprint : new(footprint.y, footprint.x);
        public GameObject Model(int level) => models.Length == 0 ? null : models[Mathf.Min(Tier(level), models.Length) - 1];
    }

    [CreateAssetMenu(menuName = "Kingdoms Unbound/Building Catalog")]
    public sealed class KingdomCatalog : ScriptableObject
    {
        public Materials startingMaterials = new(720, 580);
        public KingdomAudioSettings audioSettings;
        public Texture2D woodIcon, stoneIcon, wheatIcon, ironOreIcon, foodIcon, ironIcon;
        public Texture2D coinIcon;
        public Texture2D resourcesEmblem, militaryEmblem, civicEmblem, engineeringEmblem, researchEmblem, defensesEmblem, economyEmblem;
        public Texture2D crownEmblem, shieldEmblem, decorationsEmblem;
        public Texture2D worldEmblem, focusEmblem, gridEmblem, infoEmblem, previousEmblem, nextEmblem, profileEmblem;
        public Texture2D checkboxEmblem, checkmarkEmblem, actionRingEmblem;
        public Shader layoutShader, constructionFlourishShader;
        public TMPro.TMP_SpriteAsset resourceSprites;
        public BuildingDefinition[] buildings;
        public ConstructionModel[] constructionModels = Array.Empty<ConstructionModel>();
        public GameObject[] moatModules = Array.Empty<GameObject>();

        internal Texture2D DecorationsIcon => decorationsEmblem ? decorationsEmblem : NavigationIcons.Pennant;

        public ConstructionModel ConstructionArt(Vector2Int footprint) =>
            Array.Find(constructionModels, asset => asset.footprint == footprint);

        public Texture2D Icon(Resource resource) => resource switch
        {
            Resource.Wood => woodIcon,
            Resource.Stone => stoneIcon,
            Resource.Wheat => wheatIcon,
            Resource.IronOre => ironOreIcon,
            Resource.Food => foodIcon,
            Resource.Iron => ironIcon,
            _ => null
        };
    }

    [Serializable]
    public struct ConstructionModel
    {
        public Vector2Int footprint;
        public GameObject model;
        public Material material;
    }
}
