using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Kingdoms
{
    public enum DefenseWork { Expansion, Walls, Towers, Gate, Moat }

    public readonly struct DefenseQuote
    {
        public readonly Materials Cost;
        public readonly float Seconds;
        public readonly string Problem;
        public readonly int Level, NewWalls, NewTowers, MoatTiles;
        public bool CanStart => Problem == null;

        internal DefenseQuote(Work work, string problem, int level = 0, int newWalls = 0, int newTowers = 0, int moatTiles = 0) =>
            (Cost, Seconds, Problem, Level, NewWalls, NewTowers, MoatTiles) =
            (work.cost, work.seconds, problem, level, newWalls, newTowers, moatTiles);
    }

    public sealed class DefenseJob
    {
        public Guid Id { get; }
        public DefenseWork Kind { get; }
        public int Level { get; }
        public float Duration { get; }
        public double ReadyAt { get; }
        public PerimeterPlan Plan { get; }
        internal HashSet<Guid> NewPieces { get; }

        internal DefenseJob(Guid id, DefenseWork kind, int level, float duration, double readyAt,
            PerimeterPlan plan = null, HashSet<Guid> newPieces = null) =>
            (Id, Kind, Level, Duration, ReadyAt, Plan, NewPieces) = (id, kind, level, duration, readyAt, plan, newPieces);
    }

    public sealed partial class Settlement
    {
        readonly List<DefenseJob> defenseJobs = new();

        public IReadOnlyList<DefenseJob> DefenseJobs => defenseJobs;
        public int PerimeterRevision { get; private set; }
        public PerimeterPlan Perimeter { get; private set; }
        internal MoatPlan Moat { get; private set; }
        public bool HasMoat => Moat != null;
        public bool BuildingMoat => defenseJobs.Any(job => job.Kind == DefenseWork.Moat);
        internal BuildingDefinition MoatDefinition => definitions.TryGetValue(MoatPlan.Id, out var definition) ? definition : null;

        public static DefenseWork DefenseGroup(string id) => id switch
        {
            "wall_segment" or "wall_end" => DefenseWork.Walls,
            "corner_tower" => DefenseWork.Towers,
            "gate" => DefenseWork.Gate,
            MoatPlan.Id => DefenseWork.Moat,
            _ => DefenseWork.Expansion
        };

        public PlacedBuilding DefenseRepresentative(DefenseWork kind) =>
            buildings.FirstOrDefault(building => DefenseGroup(building.Definition.id) == kind);

        public int DefenseLevel(DefenseWork kind) => DefenseRepresentative(kind)?.Level ?? 1;

        public DefenseJob DefenseJobFor(PlacedBuilding building)
        {
            if (building.Definition.copies != CopyRule.Perimeter) return null;
            var group = DefenseGroup(building.Definition.id);
            return defenseJobs.FirstOrDefault(job => job.Kind == DefenseWork.Expansion
                ? job.NewPieces.Contains(building.Id) : job.Kind == group);
        }

        public string ExpansionBlock() => defenseJobs.Count > 0 ? "Finish the current defense work first." : null;

        public DefenseQuote QuoteExpansion(IReadOnlyList<Vector2Int> outline, out PerimeterPlan plan)
        {
            var current = Perimeter;
            var problem = PerimeterPlan.Create(outline, current.Gate, out plan);
            if (problem != null) return new DefenseQuote(default, problem);
            if (!current.Interior.IsSubsetOf(plan.Interior))
                return new DefenseQuote(default, "Keep the current kingdom land inside the new walls.");
            if (current.Interior.Count == plan.Interior.Count)
                return new DefenseQuote(default, "Enclose some additional land.");
            if (plan.Interior.Any(cell => !KingdomTerrain.AllowsExpansion(cell) && !current.Interior.Contains(cell)))
                return new DefenseQuote(default, "Keep the new perimeter on open ground inside the mountains.");

            var existing = new HashSet<DefensePiece>(current.Pieces);
            var work = new Work();
            int walls = 0, towers = 0;
            int wallLevel = DefenseLevel(DefenseWork.Walls), towerLevel = DefenseLevel(DefenseWork.Towers);
            foreach (var piece in plan.Pieces)
            {
                var kind = DefenseGroup(piece.Id);
                if (existing.Contains(piece)) continue;
                foreach (var cell in new RectInt(piece.Anchor, PerimeterPlan.Footprint(piece)).allPositionsWithin)
                    if (!KingdomTerrain.AllowsExpansion(cell) &&
                        Grid.At(cell)?.Definition.copies != CopyRule.Perimeter)
                        return new DefenseQuote(default, "Keep walls and towers on open ground inside the playable landscape.");
                if (kind == DefenseWork.Gate) continue;
                if (kind == DefenseWork.Towers) towers++;
                else walls++;
                int level = kind == DefenseWork.Towers ? towerLevel : wallLevel;
                AddWork(ref work, DefenseBuildWork(definitions[piece.Id], level));
            }
            int moatTiles = 0;
            if (HasMoat)
            {
                problem = MoatPlan.TryCreate(plan, out var expandedMoat);
                if (problem != null) return new DefenseQuote(work, problem, wallLevel, walls, towers);
                moatTiles = expandedMoat.Cells.Except(Moat.Cells).Count();
                AddMoatWork(ref work, moatTiles);
            }
            return new DefenseQuote(work, ExpansionBlock() ?? ConstructionBlock() ?? Shortage(work.cost),
                wallLevel, walls, towers, moatTiles);
        }

        public DefenseQuote QuoteMoat()
        {
            if (MoatDefinition is not BuildingDefinition definition) return new DefenseQuote(default, "Moat assets are unavailable.");
            if (HasMoat || BuildingMoat) return new DefenseQuote(default, HasMoat ? "Moat built." : "Moat under construction.");
            if (CastleLevel < definition.requiredCastle) return new DefenseQuote(default, $"Requires Castle level {definition.requiredCastle}.");
            string problem = MoatPlan.TryCreate(Perimeter, out var layout);
            if (problem != null) return new DefenseQuote(default, problem);
            var work = new Work();
            AddMoatWork(ref work, layout.Cells.Count);
            return new DefenseQuote(work, ExpansionBlock() ?? ConstructionBlock() ?? Shortage(work.cost), 1, moatTiles: layout.Cells.Count);
        }

        public string BuildMoat(double now)
        {
            Advance(now);
            var quote = QuoteMoat();
            if (!quote.CanStart) return quote.Problem;
            StartDefenseWork(DefenseWork.Moat, quote);
            return null;
        }

        void AddMoatWork(ref Work work, int tiles)
        {
            var tile = MoatDefinition.construction;
            foreach (var resource in ResourcesList.All) work.cost[resource] += tile.cost[resource] * tiles;
            work.seconds += tile.seconds * tiles;
        }

        internal Work DefenseBuildWork(BuildingDefinition definition, int level)
        {
            var work = definition.construction;
            for (int i = 0; i < level - 1; i++) AddWork(ref work, definition.upgrades[i]);
            return work;
        }

        public string ExpandWalls(IReadOnlyList<Vector2Int> outline, double now)
        {
            Advance(now);
            var quote = QuoteExpansion(outline, out var plan);
            if (!quote.CanStart) return quote.Problem;
            StartDefenseWork(DefenseWork.Expansion, quote, plan);
            return null;
        }

        public DefenseQuote QuoteDefenseUpgrade(DefenseWork kind)
        {
            if (kind is DefenseWork.Expansion or DefenseWork.Moat) return new DefenseQuote(default, "Choose a defense to upgrade.");
            var representative = DefenseRepresentative(kind);
            if (representative == null) return new DefenseQuote(default, "No pieces to upgrade.");
            if (representative.Level >= representative.Definition.MaxLevel) return new DefenseQuote(default, "Max level.");
            var work = new Work();
            foreach (var building in buildings.Where(building => DefenseGroup(building.Definition.id) == kind))
                AddWork(ref work, building.Definition.upgrades[building.Level - 1]);
            bool busy = defenseJobs.Any(job => job.Kind == kind || job.Kind is DefenseWork.Expansion or DefenseWork.Moat);
            string problem = busy ? "Defense work in progress." : ConstructionBlock() ?? Shortage(work.cost);
            return new DefenseQuote(work, problem, representative.Level + 1);
        }

        public string UpgradeDefense(DefenseWork kind, double now)
        {
            Advance(now);
            var quote = QuoteDefenseUpgrade(kind);
            if (!quote.CanStart) return quote.Problem;
            StartDefenseWork(kind, quote);
            return null;
        }

        public string MoveGate(DefensePiece socket)
        {
            string problem = QuoteGateMove(socket, out var plan);
            if (problem == null) ApplyPerimeter(plan);
            return problem;
        }

        internal string QuoteGateMove(DefensePiece socket, out PerimeterPlan plan)
        {
            plan = null;
            if (ExpansionBlock() is string problem) return problem;
            if (socket.Id != "gate") return "Choose a six-tile Gate position.";
            var current = Perimeter;
            if (current.Gate.Equals(socket)) return "The Gate already occupies that span.";
            problem = PerimeterPlan.Create(current.Outline, socket, out plan, true);
            return problem ?? (HasMoat ? MoatPlan.TryCreate(plan, out _) : null);
        }

        void StartDefenseWork(DefenseWork kind, DefenseQuote quote, PerimeterPlan plan = null)
        {
            stock = stock.Pay(quote.Cost);
            HashSet<Guid> newPieces = null;
            if (plan != null)
            {
                newPieces = new HashSet<Guid>();
                ApplyPerimeter(plan, newPieces);
            }
            var job = new DefenseJob(Guid.NewGuid(), kind, quote.Level, quote.Seconds, SimulatedAt + quote.Seconds, plan, newPieces);
            if (quote.Seconds > 0) defenseJobs.Add(job);
            else CompleteDefenseJob(job);
        }

        void CompleteDefenseJob(DefenseJob job)
        {
            if (job.Kind == DefenseWork.Expansion)
            {
                if (ActiveQuest == QuestKind.Expansion) AdvanceQuest(1);
                return;
            }
            if (job.Kind == DefenseWork.Moat)
            {
                MoatPlan.TryCreate(Perimeter, out var layout);
                Moat = layout;
                PerimeterRevision++;
                return;
            }
            foreach (var building in buildings)
                if (DefenseGroup(building.Definition.id) == job.Kind) building.Level = job.Level;
        }

        void ApplyPerimeter(PerimeterPlan plan, HashSet<Guid> newPieces = null)
        {
            int wallLevel = DefenseLevel(DefenseWork.Walls);
            int towerLevel = DefenseLevel(DefenseWork.Towers);
            var gate = DefenseRepresentative(DefenseWork.Gate);
            var existing = buildings.Where(building => building.Definition.copies == CopyRule.Perimeter)
                .ToDictionary(building => new DefensePiece(building.Definition.id, building.Anchor, building.Turn));
            var keep = new HashSet<DefensePiece>(plan.Pieces);
            foreach (var (piece, building) in existing)
            {
                if (keep.Contains(piece)) continue;
                Grid.Set(building, false);
                if (building != gate) buildings.Remove(building);
            }
            foreach (var piece in plan.Pieces)
            {
                if (existing.ContainsKey(piece)) continue;
                if (piece.Id == "gate")
                {
                    gate.Anchor = piece.Anchor;
                    gate.Turn = piece.Turn;
                    Grid.Set(gate, true);
                }
                else
                {
                    var building = Add(definitions[piece.Id], piece.Anchor, piece.Turn);
                    building.Level = piece.Id == "corner_tower" ? towerLevel : wallLevel;
                    newPieces?.Add(building.Id);
                }
            }
            Perimeter = plan;
            if (HasMoat)
            {
                MoatPlan.TryCreate(plan, out var layout);
                Moat = layout;
            }
            Grid.SetTerritory(plan);
            PerimeterRevision++;
        }

        static void AddWork(ref Work total, Work item)
        {
            total.cost = total.cost.Add(item.cost);
            total.seconds += item.seconds;
        }
    }
}
