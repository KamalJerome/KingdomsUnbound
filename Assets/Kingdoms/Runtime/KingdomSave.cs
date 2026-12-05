using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Kingdoms
{
    public sealed class KingdomSave
    {
        const int Version = 2;
        readonly string path;
        long lastTimestamp;
        bool recoveredBackup;

        public KingdomSave(string path) => this.path = path;

        public Settlement Load(KingdomCatalog catalog, DateTime utcNow, int startingPlayerLevel = 1) =>
            Load(catalog, utcNow, out _, startingPlayerLevel);

        internal Settlement Load(KingdomCatalog catalog, DateTime utcNow, out (int player, int castle) previousLevels, int startingPlayerLevel)
        {
            if (!File.Exists(path) && !File.Exists(path + ".bak"))
            {
                var starter = new Settlement(catalog, startingPlayerLevel);
                previousLevels = (starter.PlayerLevel, starter.CastleLevel);
                return starter;
            }
            Settlement settlement;
            long timestamp;
            try { settlement = Read(path, catalog, startingPlayerLevel, out timestamp); }
            catch (Exception error) when (error is IOException || error is InvalidDataException || error is ArgumentException)
            {
                settlement = Read(path + ".bak", catalog, startingPlayerLevel, out timestamp);
                recoveredBackup = true;
            }

            previousLevels = (settlement.PlayerLevel, settlement.CastleLevel);
            lastTimestamp = Math.Max(timestamp, utcNow.Ticks);
            settlement.Advance(settlement.SimulatedAt + TimeSpan.FromTicks(lastTimestamp - timestamp).TotalSeconds);
            return settlement;
        }

        static Settlement Read(string source, KingdomCatalog catalog, int startingPlayerLevel, out long timestamp)
        {
            var save = JsonUtility.FromJson<SettlementSnapshot>(File.ReadAllText(source));
            if (save == null || save.version == 0) throw new InvalidDataException("Invalid kingdom save.");
            if (save.version < 1 || save.version > Version) throw new NotSupportedException($"Kingdom save version {save.version} is unsupported.");
            timestamp = save.savedAtUtcTicks;
            if (timestamp <= 0 || timestamp > DateTime.MaxValue.Ticks)
                throw new InvalidDataException("Invalid save timestamp.");
            var settlement = Settlement.Restore(catalog, save);
            settlement.RestoreProgression(save, startingPlayerLevel);
            settlement.RestoreCivics(save.civics);
            return settlement;
        }

        public void Save(Settlement settlement, DateTime utcNow)
        {
            long timestamp = Math.Max(lastTimestamp, utcNow.Ticks);
            Write(settlement, timestamp, recoveredBackup ? null : path + ".bak");
            recoveredBackup = false;
            lastTimestamp = timestamp;
        }

        internal void Reset(Settlement starter, DateTime utcNow)
        {
            Write(starter, utcNow.Ticks, null);
            recoveredBackup = false;
            lastTimestamp = utcNow.Ticks;
            try { File.Delete(path + ".bak"); }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                Debug.LogWarning($"Starter save committed. The previous recovery backup could not be removed: {error.Message}");
            }
        }

        void Write(Settlement settlement, long timestamp, string backup)
        {
            string temporary = path + ".tmp";
            var snapshot = settlement.Snapshot(Version, timestamp);
            using (var file = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
            using (var writer = new StreamWriter(file))
            {
                writer.Write(JsonUtility.ToJson(snapshot));
                writer.Flush();
                file.Flush(true);
            }

            if (File.Exists(path)) File.Replace(temporary, path, backup);
            else File.Move(temporary, path);
        }
    }

    [Serializable]
    internal sealed class SettlementSnapshot
    {
        public int version;
        public int playerLevel;
        public ProgressionSnapshot progression;
        public CivicsSnapshot civics;
        public bool moatBuilt;
        public long savedAtUtcTicks;
        public double simulatedAt;
        public Materials stock;
        public BuildingSnapshot[] buildings;
        public Vector2Int[] outline;
        public Vector2Int gateAnchor;
        public int gateTurn;
        public DefenseJobSnapshot[] defenseJobs;
    }

    [Serializable]
    internal sealed class DefenseJobSnapshot
    {
        public string id;
        public DefenseWork kind;
        public int level, gateTurn;
        public Vector2Int gateAnchor;
        public Vector2Int[] outline;
        public bool perimeterInstalled;
        public string[] newPieces;
        public float duration;
        public double readyAt;
    }

    [Serializable]
    internal sealed class BuildingSnapshot
    {
        public string id, definition;
        public Vector2Int anchor;
        public int turn, level, pendingLevel, outputLimit, reserveLimit;
        public double readyAt, productionProgress;
        public float workDuration;
        public bool productionPaused;
    }

    public sealed partial class Settlement
    {
        internal SettlementSnapshot Snapshot(int version, long timestamp)
        {
            var snapshot = new SettlementSnapshot
            {
                version = version, playerLevel = PlayerLevel, savedAtUtcTicks = timestamp, simulatedAt = SimulatedAt,
                stock = stock, moatBuilt = HasMoat, progression = progression, civics = civics, buildings = new BuildingSnapshot[buildings.Count]
            };
            SaveOutline(Perimeter, out snapshot.outline, out snapshot.gateAnchor, out snapshot.gateTurn);
            snapshot.defenseJobs = new DefenseJobSnapshot[defenseJobs.Count];
            for (int i = 0; i < defenseJobs.Count; i++)
            {
                var job = defenseJobs[i];
                var row = new DefenseJobSnapshot { id = job.Id.ToString(), kind = job.Kind, level = job.Level,
                    duration = job.Duration, readyAt = job.ReadyAt };
                if (job.Plan != null)
                {
                    SaveOutline(job.Plan, out row.outline, out row.gateAnchor, out row.gateTurn);
                    row.perimeterInstalled = true;
                    row.newPieces = job.NewPieces.Select(id => id.ToString()).ToArray();
                }
                snapshot.defenseJobs[i] = row;
            }
            for (int i = 0; i < buildings.Count; i++)
            {
                var building = buildings[i];
                snapshot.buildings[i] = new BuildingSnapshot
                {
                    id = building.Id.ToString(), definition = building.Definition.id,
                    anchor = building.Anchor, turn = building.Turn, level = building.Level,
                    pendingLevel = building.PendingLevel, readyAt = building.ReadyAt, workDuration = building.TimedDuration,
                    productionPaused = building.ProductionPaused, productionProgress = building.ProductionProgress,
                    outputLimit = building.OutputLimit, reserveLimit = building.ReserveLimit
                };
            }
            return snapshot;
        }

        static void SaveOutline(PerimeterPlan plan, out Vector2Int[] points, out Vector2Int gateAnchor, out int gateTurn)
        {
            points = new Vector2Int[plan.Outline.Count];
            for (int i = 0; i < points.Length; i++) points[i] = plan.Outline[i];
            gateAnchor = plan.Gate.Anchor;
            gateTurn = plan.Gate.Turn;
        }

        static PerimeterPlan ReadOutline(Vector2Int[] outline, Vector2Int gateAnchor, int gateTurn)
        {
            string problem = PerimeterPlan.Create(outline, new DefensePiece("gate", gateAnchor, gateTurn), out var plan, true);
            if (problem != null) throw new InvalidDataException("Invalid perimeter outline in the save.");
            return plan;
        }

        internal static Settlement Restore(KingdomCatalog catalog, SettlementSnapshot save)
        {
            if (save.buildings == null || !NonNegative(save.simulatedAt))
                throw new InvalidDataException("Invalid settlement data.");
            var settlement = new Settlement(catalog, false) { SimulatedAt = save.simulatedAt, stock = save.stock };
            bool hasSavedOutline = save.outline != null && save.outline.Length != 0;
            settlement.Perimeter = hasSavedOutline ? ReadOutline(save.outline, save.gateAnchor, save.gateTurn) : PerimeterPlan.LegacyStarter;
            settlement.Grid.SetTerritory(settlement.Perimeter);
            var ids = new HashSet<Guid>();
            var expectedPerimeter = new HashSet<DefensePiece>(settlement.Perimeter.Pieces);
            var defenseLevels = new Dictionary<DefenseWork, int>();

            foreach (var item in save.buildings)
            {
                if (item == null || !Guid.TryParse(item.id, out var id) || id == Guid.Empty || !ids.Add(id) ||
                    item.definition == null || !settlement.definitions.TryGetValue(item.definition, out var definition))
                    throw new InvalidDataException("Invalid building identifier in the save.");

                if (item.turn < 0 || item.turn > 3 || item.level < 1 || item.level > definition.MaxLevel ||
                    item.pendingLevel < 0 || item.pendingLevel > definition.MaxLevel ||
                    (item.pendingLevel != 0 && definition.copies == CopyRule.Perimeter) ||
                    (item.pendingLevel == 1 && (item.level != 1 || definition.id == "castle")) ||
                    (item.pendingLevel > 1 && item.pendingLevel != item.level + 1) ||
                    !NonNegative(item.workDuration) ||
                    (item.pendingLevel == 0 ? item.readyAt != 0 : !NonNegative(item.readyAt) || item.readyAt <= save.simulatedAt))
                    throw new InvalidDataException("Invalid building work in the save.");

                var production = definition.production;
                if (!NonNegative(item.productionProgress) || item.productionProgress > production.cycleSeconds ||
                    item.outputLimit < 0 || item.outputLimit > production.MaxOutputLimit(item.level) ||
                    item.reserveLimit < (production.IsProcessor ? 1 : 0) || item.reserveLimit > production.MaxReserveLimit(item.level))
                    throw new InvalidDataException("Invalid production state in the save.");

                var size = definition.Size(item.turn);
                if (definition.copies == CopyRule.Perimeter)
                {
                    if (!expectedPerimeter.Remove(new DefensePiece(definition.id, item.anchor, item.turn)) ||
                        settlement.Grid.Overlap(item.anchor, size) != null)
                        throw new InvalidDataException("Invalid perimeter in the save.");
                    var kind = DefenseGroup(definition.id);
                    if (defenseLevels.TryGetValue(kind, out int groupLevel) && groupLevel != item.level)
                        throw new InvalidDataException("Defense levels in the save are inconsistent.");
                    defenseLevels[kind] = item.level;
                }
                else if (settlement.Grid.Check(item.anchor, size) != null)
                    throw new InvalidDataException("Invalid building placement in the save.");

                var building = settlement.Add(definition, item.anchor, item.turn, id);
                building.Level = item.level;
                building.PendingLevel = item.pendingLevel;
                building.ReadyAt = item.readyAt;
                building.TimedDuration = item.workDuration;
                building.ProductionProgress = item.productionProgress;
                building.ProductionPaused = item.productionPaused;
                building.OutputLimit = item.outputLimit;
                building.ReserveLimit = item.reserveLimit;
                if (definition.id != "castle") continue;
                if (settlement.Castle != null) throw new InvalidDataException("The save contains multiple castles.");
                settlement.Castle = building;
            }

            if (settlement.Castle == null || expectedPerimeter.Count != 0)
                throw new InvalidDataException("The save is missing the Castle or perimeter.");
            if (save.moatBuilt)
            {
                if (settlement.MoatDefinition == null || MoatPlan.TryCreate(settlement.Perimeter, out var moat) != null)
                    throw new InvalidDataException("Invalid Moat in the save.");
                settlement.Moat = moat;
            }
            if (save.defenseJobs != null)
            {
                var kinds = new HashSet<DefenseWork>();
                foreach (var row in save.defenseJobs)
                {
                    if (row == null || !Enum.IsDefined(typeof(DefenseWork), row.kind) || !kinds.Add(row.kind) ||
                        !Guid.TryParse(row.id, out var jobId) || jobId == Guid.Empty || !ids.Add(jobId) ||
                        !NonNegative(row.duration) || row.duration <= 0 ||
                        !NonNegative(row.readyAt) || row.readyAt <= save.simulatedAt)
                        throw new InvalidDataException("Invalid defense work in the save.");
                    PerimeterPlan plan = null;
                    HashSet<Guid> newPieces = null;
                    if (row.kind == DefenseWork.Expansion)
                    {
                        plan = ReadOutline(row.outline, row.gateAnchor, row.gateTurn);
                        if (row.level != settlement.DefenseLevel(DefenseWork.Walls))
                            throw new InvalidDataException("Invalid expansion in the save.");
                        newPieces = new HashSet<Guid>();
                        if (row.perimeterInstalled)
                        {
                            if (!hasSavedOutline || !settlement.Perimeter.Interior.SetEquals(plan.Interior) ||
                                !settlement.Perimeter.Gate.Equals(plan.Gate) || row.newPieces == null)
                                throw new InvalidDataException("Invalid active perimeter in the save.");
                            var eligible = new HashSet<Guid>(settlement.buildings.Where(building =>
                                building.Definition.copies == CopyRule.Perimeter && building.Definition.id != "gate")
                                .Select(building => building.Id));
                            foreach (string id in row.newPieces)
                                if (!Guid.TryParse(id, out var piece) || !eligible.Contains(piece) || !newPieces.Add(piece))
                                    throw new InvalidDataException("Invalid expansion piece in the save.");
                        }
                        else
                        {
                            // Older saves kept the previous perimeter in place during construction.
                            if (!settlement.Perimeter.Interior.IsProperSubsetOf(plan.Interior))
                                throw new InvalidDataException("Invalid pending expansion in the save.");
                            settlement.ApplyPerimeter(plan, newPieces);
                        }
                    }
                    else if (row.kind == DefenseWork.Moat)
                    {
                        if (save.moatBuilt || row.level != 1 || settlement.MoatDefinition == null ||
                            MoatPlan.TryCreate(settlement.Perimeter, out _) != null)
                            throw new InvalidDataException("Invalid Moat construction in the save.");
                    }
                    else
                    {
                        var piece = settlement.DefenseRepresentative(row.kind);
                        if (piece == null || row.level != piece.Level + 1 || row.level > piece.Definition.MaxLevel)
                            throw new InvalidDataException("Invalid defense upgrade level in the save.");
                    }
                    settlement.defenseJobs.Add(new DefenseJob(jobId, row.kind, row.level, row.duration, row.readyAt, plan, newPieces));
                }
                if (kinds.Count != 1 && (kinds.Contains(DefenseWork.Expansion) || kinds.Contains(DefenseWork.Moat)))
                    throw new InvalidDataException("The saved expansion overlaps other defense work.");
            }
            settlement.EnlargeLegacyStarter();
            settlement.RefreshCapacity();
            foreach (var resource in ResourcesList.All)
                if (save.stock[resource] < 0 || save.stock[resource] > settlement.ResourceCapacity)
                    throw new InvalidDataException("Invalid resource amounts in the save.");
            return settlement;
        }

        void EnlargeLegacyStarter()
        {
            if (!Perimeter.Interior.SetEquals(PerimeterPlan.LegacyStarter.Interior) ||
                defenseJobs.Any(job => job.Kind == DefenseWork.Expansion)) return;
            var plan = PerimeterPlan.Starter;
            if (!Perimeter.Gate.Equals(PerimeterPlan.LegacyStarter.Gate))
            {
                var problem = PerimeterPlan.Create(plan.Outline, Perimeter.Gate, out plan);
                if (problem != null) throw new InvalidDataException(problem);
            }
            ApplyPerimeter(plan);
        }

        static bool NonNegative(double value) => value >= 0 && !double.IsInfinity(value);
    }
}
