using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Kingdoms
{
    public sealed class WorldGrid
    {
        // Existing save coordinates are measured from this fixed world Z origin.
        public const int Side = 20;
        readonly Dictionary<Vector2Int, PlacedBuilding> cells = new();
        HashSet<Vector2Int> territory;
        public RectInt Bounds { get; private set; } = new(0, 0, Side, Side);

        internal void SetTerritory(PerimeterPlan plan)
        {
            Bounds = plan.Bounds;
            territory = plan.Interior;
        }

        public bool IsBuildable(Vector2Int cell) => Bounds.Contains(cell) && (territory == null || territory.Contains(cell));

        public static Vector2Int WorldToCell(Vector3 point) => new(Mathf.FloorToInt(point.x), Mathf.FloorToInt(Side - point.z));

        public static Vector3 Center(Vector2Int anchor, Vector2Int size) =>
            new(anchor.x + size.x * .5f, 0, Side - anchor.y - size.y * .5f);

        public static Vector2Int CenteredAnchor(Vector3 point, Vector2Int size) =>
            new(Mathf.FloorToInt(point.x - (size.x - 1) * .5f),
                Mathf.FloorToInt(Side - point.z - (size.y - 1) * .5f));

        public PlacedBuilding At(Vector2Int point) =>
            cells.TryGetValue(point, out var owner) ? owner : null;

        public string Check(Vector2Int anchor, Vector2Int size, PlacedBuilding moving = null)
        {
            if (!Bounds.Contains(anchor) || !Bounds.Contains(anchor + size - Vector2Int.one))
                return "Outside kingdom territory.";
            if (territory != null)
                foreach (var cell in new RectInt(anchor, size).allPositionsWithin)
                    if (!territory.Contains(cell)) return "Outside kingdom territory.";
            return Overlap(anchor, size, moving);
        }

        internal string Overlap(Vector2Int anchor, Vector2Int size, PlacedBuilding moving = null)
        {
            foreach (var point in new RectInt(anchor, size).allPositionsWithin)
            {
                var owner = At(point);
                if (owner != null && owner != moving) return $"Occupied by {owner.Definition.title}.";
            }
            return null;
        }

        public int OccupiedCount
        {
            get
            {
                int count = 0;
                foreach (var point in cells.Keys)
                    if (Bounds.Contains(point)) count++;
                return count;
            }
        }

        public bool HasSpace(Vector2Int size)
        {
            for (int y = Bounds.yMin; y <= Bounds.yMax - size.y; y++)
                for (int x = Bounds.xMin; x <= Bounds.xMax - size.x; x++)
                    if (Check(new Vector2Int(x, y), size) == null) return true;
            return false;
        }

        internal void Set(PlacedBuilding owner, bool occupy)
        {
            foreach (var point in new RectInt(owner.Anchor, owner.Size).allPositionsWithin)
                if (occupy) cells.Add(point, owner);
                else cells.Remove(point);
        }
    }

    public sealed class PlacedBuilding
    {
        public Guid Id { get; }
        public BuildingDefinition Definition { get; }
        public Vector2Int Anchor { get; internal set; }
        public int Turn { get; internal set; }
        public int Level { get; internal set; } = 1;
        public int PendingLevel { get; internal set; }
        public double ReadyAt { get; internal set; }
        public double ProductionProgress { get; internal set; }
        public bool ProductionPaused { get; internal set; }
        public int OutputLimit { get; internal set; }
        public int ReserveLimit { get; internal set; }
        internal float TimedDuration { get; set; }
        public Vector2Int Size => Definition.Size(Turn);
        public float WorkDuration => TimedDuration > 0 ? TimedDuration : PendingLevel switch
        {
            0 => 0,
            1 => Definition.construction.seconds,
            _ => Definition.upgrades[PendingLevel - 2].seconds
        };
        public float WorkProgress(double now) => WorkDuration > 0
            ? Mathf.Clamp01(1 - (float)((ReadyAt - now) / WorkDuration)) : 1;

        internal PlacedBuilding(BuildingDefinition definition, Vector2Int anchor, int turn, Guid id)
        {
            Id = id;
            Definition = definition;
            Anchor = anchor;
            Turn = turn;
            OutputLimit = definition.production.initialOutputLimit / 2;
            if (definition.production.IsProcessor)
                ReserveLimit = Math.Max(1, definition.production.MaxReserveLimit(1) / 2);
        }
    }

    public sealed partial class Settlement
    {
        readonly List<PlacedBuilding> buildings = new();
        readonly Dictionary<string, BuildingDefinition> definitions = new();
        public IReadOnlyList<PlacedBuilding> Buildings => buildings;
        public WorldGrid Grid { get; } = new();
        Materials stock;
        public Materials Stock => stock;
        public PlacedBuilding Castle { get; private set; }
        public int CastleLevel => Castle.Level;
        const int ConstructionSlotInterval = 15, MaximumConstructionSlots = 10;
        public int ConstructionSlots => ConstructionSlotsAt(PlayerLevel);
        internal static int ConstructionSlotsAt(int playerLevel) =>
            Math.Min(MaximumConstructionSlots, 2 + 2 * (playerLevel / ConstructionSlotInterval));
        internal int? NextConstructionSlotLevel => ConstructionSlots == MaximumConstructionSlots
            ? null : (PlayerLevel / ConstructionSlotInterval + 1) * ConstructionSlotInterval;
        public int ActiveConstructionCount => buildings.Count(building => building.PendingLevel != 0) + defenseJobs.Count;

        string ConstructionBlock() => ActiveConstructionCount >= ConstructionSlots
            ? "No free construction slots." : null;

        Settlement(KingdomCatalog catalog, bool seed)
        {
            foreach (var definition in catalog.buildings) definitions.Add(definition.id, definition);
            if (!seed) return;
            stock = catalog.startingMaterials;
            Perimeter = PerimeterPlan.Starter;
            Grid.SetTerritory(Perimeter);
            Castle = Seed("castle", 2, 3, 2);
            Seed("house", 3, 14, 0);
            foreach (var piece in Perimeter.Pieces) Add(definitions[piece.Id], piece.Anchor, piece.Turn);
            RefreshCapacity();
        }

        public Settlement(KingdomCatalog catalog, int playerLevel = 1) : this(catalog, true) => SetPlayerLevel(playerLevel);

        PlacedBuilding Seed(string id, int x, int y, int turn)
        {
            var definition = definitions[id];
            Vector2Int anchor = new(x, y);
            var problem = Grid.Check(anchor, definition.Size(turn));
            if (problem != null) throw new InvalidOperationException($"Invalid starting {id} at {anchor}: {problem}");
            return Add(definition, anchor, turn);
        }

        PlacedBuilding Add(BuildingDefinition definition, Vector2Int anchor, int turn, Guid? id = null)
        {
            var building = new PlacedBuilding(definition, anchor, turn & 3, id ?? Guid.NewGuid());
            buildings.Add(building);
            Grid.Set(building, true);
            return building;
        }

        public int Count(BuildingDefinition definition)
        {
            int count = 0;
            foreach (var item in buildings) if (item.Definition == definition) count++;
            return count;
        }

        string Shortage(Materials cost)
        {
            if (Stock.Covers(cost)) return null;
            var missing = ResourcesList.All.Where(resource => Stock[resource] < cost[resource])
                .Select(resource => $"{cost[resource] - Stock[resource]} more {resource.Name()}");
            return $"Need {string.Join(" and ", missing)}.";
        }

        public string BuildBlock(BuildingDefinition definition)
        {
            if (definition == null || !definitions.TryGetValue(definition.id, out var known) || known != definition)
                return "Unknown building.";
            if (definition.copies == CopyRule.Unique && Count(definition) > 0)
                return $"Only one {definition.title} can be owned.";
            if (!definition.inCatalog || definition.copies == CopyRule.Perimeter)
                return "Part of the starter settlement.";
            if (CastleLevel < definition.requiredCastle)
                return $"Requires Castle level {definition.requiredCastle}.";
            if (PlayerLevel < definition.requiredPlayer)
                return $"Requires Player level {definition.requiredPlayer}.";
            if (!string.IsNullOrEmpty(definition.buildUnavailableReason)) return definition.buildUnavailableReason;
            if (Count(definition) >= definition.Cap(CastleLevel)) return "Copy limit reached.";
            return ConstructionBlock() ?? Shortage(definition.construction.cost);
        }

        public string PlacementBlock(BuildingDefinition definition, Vector2Int anchor, int turn) =>
            BuildBlock(definition) ?? Grid.Check(anchor, definition.Size(turn));

        public string Place(BuildingDefinition definition, Vector2Int anchor, int turn, double now, out PlacedBuilding building)
        {
            Advance(now);
            building = null;
            string problem = PlacementBlock(definition, anchor, turn);
            if (problem != null) return problem;
            building = Add(definition, anchor, turn);
            stock = stock.Pay(definition.construction.cost);
            StartWork(building, definition.construction, 1);
            return null;
        }

        public string MoveBlock(PlacedBuilding building)
        {
            if (building == null || !buildings.Contains(building) || !building.Definition.movable)
                return "This building stays in place.";
            return building.PendingLevel == 0 ? null : "Wait for the current work to finish.";
        }

        public string MoveBlock(PlacedBuilding building, Vector2Int anchor, int turn) =>
            MoveBlock(building) ?? Grid.Check(anchor, building.Definition.Size(turn), building);

        public string Move(PlacedBuilding building, Vector2Int anchor, int turn)
        {
            var problem = MoveBlock(building, anchor, turn);
            if (problem != null) return problem;
            Grid.Set(building, false);
            building.Anchor = anchor;
            building.Turn = turn & 3;
            Grid.Set(building, true);
            return null;
        }

        public string UpgradeBlock(PlacedBuilding building)
        {
            if (building == null || !buildings.Contains(building)) return "Choose a building.";
            if (building.Definition.copies == CopyRule.Perimeter) return "Use the Defenses build tab.";
            if (building.PendingLevel != 0) return "Work already in progress.";
            if (building.Level >= building.Definition.MaxLevel)
                return building.Definition.MaxLevel == 1 ? "No upgrades available." : "Max level.";
            if (building == Castle && PlayerLevel < PlayerLevelCeiling)
                return $"Requires Player level {PlayerLevelCeiling}.";
            return ConstructionBlock() ?? Shortage(building.Definition.upgrades[building.Level - 1].cost);
        }

        public string Upgrade(PlacedBuilding building, double now)
        {
            Advance(now);
            var problem = UpgradeBlock(building);
            if (problem != null) return problem;
            var work = building.Definition.upgrades[building.Level - 1];
            stock = stock.Pay(work.cost);
            StartWork(building, work, building.Level + 1);
            return null;
        }

        void StartWork(PlacedBuilding building, Work work, int target)
        {
            if (work.seconds <= 0)
            {
                building.Level = target;
                if (building.Definition.storagePerResource > 0) RefreshCapacity();
                RecordBuildingCompletion(building, target);
            }
            else
            {
                building.PendingLevel = target;
                building.TimedDuration = work.seconds;
                building.ReadyAt = SimulatedAt + work.seconds;
            }
        }
    }
}

