using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Kingdoms;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public sealed class PerimeterTests
{
    static readonly Vector2Int[] EastExtension =
    {
        new(-4, -2), new(22, -2), new(22, 7), new(30, 7),
        new(30, 14), new(22, 14), new(22, 22), new(-4, 22)
    };
    KingdomCatalog catalog;
    Settlement state;

    [SetUp]
    public void SetUp()
    {
        catalog = UnityEngine.Object.Instantiate(
            AssetDatabase.LoadAssetAtPath<KingdomCatalog>("Assets/Kingdoms/BuildingCatalog.asset"));
        state = new Settlement(catalog);
    }

    [TearDown]
    public void TearDown() => UnityEngine.Object.DestroyImmediate(catalog);

    [Test]
    public void StarterPerimeterIsEquivalentToItsDrawnOutline()
    {
        var old = state.Buildings.Where(piece => piece.Definition.copies == CopyRule.Perimeter)
            .Select(piece => new DefensePiece(piece.Definition.id, piece.Anchor, piece.Turn));
        CollectionAssert.AreEquivalent(old, state.Perimeter.Pieces);
    }

    [Test]
    public void IrregularExpansionPricesNewWallsAtCurrentLevel()
    {
        var originalCastle = state.Castle.Anchor;
        var gateId = state.DefenseRepresentative(DefenseWork.Gate).Id;
        var initialQuote = state.QuoteExpansion(EastExtension, out var plan);
        Assert.That(initialQuote.Problem, Is.Null);
        Assert.That(plan.Pieces.Count(piece => piece.Id == "corner_tower"), Is.EqualTo(8));
        Assert.That(initialQuote.NewWalls, Is.GreaterThan(0));
        Assert.That(initialQuote.NewTowers, Is.EqualTo(4));
        Assert.That(state.UpgradeDefense(DefenseWork.Walls, 0), Is.Null);
        state.Advance(state.DefenseJobs.Single().ReadyAt);
        Assert.That(state.DefenseLevel(DefenseWork.Walls), Is.EqualTo(2));

        var quote = state.QuoteExpansion(EastExtension, out _);
        Assert.That(quote.Level, Is.EqualTo(2));
        Assert.That(quote.Seconds, Is.GreaterThan(initialQuote.Seconds));
        Assert.That(quote.Cost.wood, Is.GreaterThan(initialQuote.Cost.wood));
        var before = state.Stock;
        Assert.That(state.ExpandWalls(EastExtension, state.SimulatedAt), Is.Null);
        Assert.That(state.Stock, Is.EqualTo(before.Pay(quote.Cost)));
        var added = new Vector2Int(26, 10);
        Assert.That(state.Grid.IsBuildable(added), Is.True);
        var newTower = state.Buildings.First(piece => piece.Definition.id == "corner_tower" && piece.Anchor.x >= 30);
        Assert.That(state.DefenseJobFor(newTower)?.Kind, Is.EqualTo(DefenseWork.Expansion));
        Assert.That(state.Place(catalog.buildings.Single(item => item.id == "house"), new(23, 9), 0,
            state.SimulatedAt, out _), Is.Null);
        state.Advance(state.DefenseJobs.Single().ReadyAt);
        Assert.That(state.Grid.IsBuildable(added), Is.True);
        Assert.That(state.Grid.IsBuildable(new Vector2Int(22, 5)), Is.False);
        Assert.That(state.Castle.Anchor, Is.EqualTo(originalCastle));
        Assert.That(state.DefenseRepresentative(DefenseWork.Gate).Id, Is.EqualTo(gateId));
        Assert.That(state.Buildings.Where(piece => Settlement.DefenseGroup(piece.Definition.id) == DefenseWork.Walls)
            .All(piece => piece.Level == 2), Is.True);
        Assert.That(state.DefenseLevel(DefenseWork.Towers), Is.EqualTo(1));
        Assert.That(state.DefenseJobFor(newTower), Is.Null);
    }

    [Test]
    public void ExpansionFollowsOpenTerrainPastTheOldDrawingGrid()
    {
        var farther = EastExtension.Select(point => point.x == 30 ? new Vector2Int(34, point.y) : point).ToArray();
        Assert.That(state.QuoteExpansion(farther, out var plan).Problem, Is.Null);
        Assert.That(plan.Bounds.xMax, Is.GreaterThan(32));
        var mountain = KingdomTerrain.Mountains().Select(item => WorldGrid.WorldToCell(item.Center))
            .First(PerimeterPlan.CanDraw);
        var starter = PerimeterPlan.StarterBounds;
        var bounds = new RectInt(Math.Min(mountain.x - 1, starter.xMin), Math.Min(mountain.y - 1, starter.yMin), 0, 0);
        bounds.xMax = Math.Max(mountain.x + 2, starter.xMax);
        bounds.yMax = Math.Max(mountain.y + 2, starter.yMax);
        var outline = new[] { bounds.min, new Vector2Int(bounds.xMax, bounds.yMin), bounds.max,
            new Vector2Int(bounds.xMin, bounds.yMax) };
        Assert.That(state.QuoteExpansion(outline, out _).Problem, Does.Contain("mountains"));
    }

    [Test]
    public void ExpansionGridFillsAllTenCornersOfTheDecagonAndStopsAtItsSides()
    {
        var exterior = WorldGrid.WorldToCell(new Vector3(-49, 0, -38));
        Assert.That(KingdomTerrain.ExpansionBounds.Contains(exterior), Is.True);
        Assert.That(KingdomTerrain.AllowsExpansion(exterior), Is.False);
        Assert.That(KingdomTerrain.AllowsExpansion(new Vector2Int(33, 10)), Is.True);
        for (int corner = 0; corner < 10; corner++)
        {
            float angle = corner * Mathf.PI / 5;
            Assert.That(KingdomTerrain.AllowsExpansion(CellAt(52, angle)), Is.True, $"Corner {corner}");
            Assert.That(KingdomTerrain.AllowsExpansion(CellAt(52, angle + Mathf.PI / 10)), Is.False, $"Side {corner}");
        }

        static Vector2Int CellAt(float radius, float angle) => WorldGrid.WorldToCell(
            new Vector3(10 + radius * Mathf.Cos(angle), 0, 10 + radius * Mathf.Sin(angle)));
    }

    [Test]
    public void InvalidOrUnaffordablePathsNeverSpendStock()
    {
        catalog.startingMaterials = default;
        state = new Settlement(catalog);
        var old = state.Perimeter;
        var intersecting = new[] { new Vector2Int(2, 2), new Vector2Int(25, 2), new Vector2Int(25, 20),
            new Vector2Int(9, 20), new Vector2Int(9, 0), new Vector2Int(2, 0) };
        Assert.That(state.ExpandWalls(intersecting, 0), Does.Contain("cross"));
        Assert.That(state.ExpandWalls(EastExtension, 0), Does.Contain("Need"));
        Assert.That(state.Perimeter, Is.SameAs(old));
        Assert.That(state.Stock, Is.EqualTo(default(Materials)));
        Assert.That(state.DefenseJobs, Is.Empty);
    }

    [Test]
    public void DefenseGroupsUpgradeSeparatelyAndRespectConstructionSlots()
    {
        Assert.That(state.UpgradeDefense(DefenseWork.Towers, 0), Is.Null);
        Assert.That(state.UpgradeDefense(DefenseWork.Gate, 0), Is.Null);
        Assert.That(state.ActiveConstructionCount, Is.EqualTo(2));
        Assert.That(state.UpgradeDefense(DefenseWork.Walls, 0), Does.Contain("construction slots"));
        state.Advance(state.DefenseJobs.Max(job => job.ReadyAt));
        Assert.That(state.DefenseLevel(DefenseWork.Towers), Is.EqualTo(2));
        Assert.That(state.DefenseLevel(DefenseWork.Gate), Is.EqualTo(2));
        Assert.That(state.DefenseLevel(DefenseWork.Walls), Is.EqualTo(1));
        var gate = state.DefenseRepresentative(DefenseWork.Gate);
        var alternate = state.Perimeter.GateSockets.First(socket => socket.Turn == 2);
        Assert.That(state.MoveGate(alternate), Is.Null);
        Assert.That(state.DefenseRepresentative(DefenseWork.Gate), Is.SameAs(gate));
        Assert.That(gate.Anchor, Is.EqualTo(alternate.Anchor));
        Assert.That(gate.Level, Is.EqualTo(2));
        Assert.That(state.Buildings.Count(piece => piece.Definition.id == "gate"), Is.EqualTo(1));
    }

    [Test]
    public void MoatUsesOneSlotAndFinishesOffline()
    {
        var directory = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));
        try
        {
            var save = new KingdomSave(Path.Combine(directory.FullName, "kingdom.json"));
            var now = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var quote = state.QuoteMoat();
            Assert.That(quote.Problem, Is.Null);
            Assert.That(quote.MoatTiles, Is.EqualTo(408));
            var stockAfter = state.Stock.Pay(quote.Cost);
            Assert.That(state.BuildMoat(0), Is.Null);
            Assert.That(state.ActiveConstructionCount, Is.EqualTo(1));
            Assert.That(state.HasMoat, Is.False);
            Assert.That(state.BuildMoat(0), Is.Not.Null);
            save.Save(state, now);
            var pending = save.Load(catalog, now);
            Assert.That(pending.BuildingMoat, Is.True);
            var done = save.Load(catalog, now.AddSeconds(quote.Seconds + 1));
            Assert.That(done.HasMoat, Is.True);
            Assert.That(done.ActiveConstructionCount, Is.Zero);
            Assert.That(done.Stock, Is.EqualTo(stockAfter));
            save.Save(done, now.AddSeconds(quote.Seconds + 1));
            Assert.That(save.Load(catalog, now.AddSeconds(quote.Seconds + 1)).HasMoat, Is.True);
        }
        finally { directory.Delete(true); }
    }

    [Test]
    public void MoatFollowsGateAndAddsOnlyNewTilesToExpansionQuote()
    {
        catalog.startingMaterials = new Materials(1000, 1000);
        state = new Settlement(catalog);
        var baseQuote = state.QuoteExpansion(EastExtension, out _);
        var starterGate = state.Perimeter.Gate;
        int starterMoatTiles = state.QuoteMoat().MoatTiles;
        Assert.That(state.BuildMoat(0), Is.Null);
        state.Advance(state.DefenseJobs.Single().ReadyAt);
        var stock = state.Stock;
        foreach (var socket in state.Perimeter.GateSockets.GroupBy(socket => socket.Turn).Select(sockets => sockets.First()).ToArray())
        {
            Assert.That(state.MoveGate(socket), Is.Null);
            Assert.That(state.Perimeter.Gate, Is.EqualTo(socket));
            Assert.That(state.HasMoat, Is.True);
        }
        Assert.That(state.Stock, Is.EqualTo(stock));
        Assert.That(state.MoveGate(starterGate), Is.Null);
        var quote = state.QuoteExpansion(EastExtension, out _);
        Assert.That(quote.Problem, Is.Null);
        Assert.That(quote.MoatTiles, Is.GreaterThan(0).And.LessThan(starterMoatTiles));
        var tile = catalog.buildings.Single(item => item.id == "moat").construction;
        Assert.That(quote.Cost.stone - baseQuote.Cost.stone, Is.EqualTo(quote.MoatTiles * tile.cost.stone));
        Assert.That(quote.Seconds - baseQuote.Seconds, Is.EqualTo(quote.MoatTiles * tile.seconds));
        Assert.That(state.ExpandWalls(EastExtension, state.SimulatedAt), Is.Null);
        Assert.That(state.HasMoat, Is.True);
        Assert.That(state.Grid.IsBuildable(new(22, 10)), Is.True);
        Assert.That(state.Stock, Is.EqualTo(stock.Pay(quote.Cost)));
    }

    [Test]
    public void PendingExpansionFinishesOfflineAndRoundTrips()
    {
        var directory = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));
        try
        {
            string path = Path.Combine(directory.FullName, "kingdom.json");
            var now = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            Assert.That(state.ExpandWalls(EastExtension, 0), Is.Null);
            var job = state.DefenseJobs.Single();
            var save = new KingdomSave(path);
            save.Save(state, now);
            var pending = save.Load(catalog, now);
            Assert.That(pending.DefenseJobs.Single().Id, Is.EqualTo(job.Id));
            Assert.That(pending.Grid.IsBuildable(new(22, 10)), Is.True);
            Assert.That(pending.Buildings.Any(building => pending.DefenseJobFor(building)?.Id == job.Id), Is.True);
            var done = save.Load(catalog, now.AddSeconds(job.Duration + 1));
            Assert.That(done.DefenseJobs, Is.Empty);
            Assert.That(done.Grid.IsBuildable(new(22, 10)), Is.True);
            Assert.That(done.Stock, Is.EqualTo(state.Stock));
            save.Save(done, now.AddSeconds(job.Duration + 1));
            Assert.That(save.Load(catalog, now.AddSeconds(job.Duration + 1)).Grid.IsBuildable(new(22, 10)), Is.True);
        }
        finally { directory.Delete(true); }
    }

    [Serializable]
    sealed class LegacyWork
    {
        public LegacyJob[] defenseJobs;
    }

    [TestCase(false)]
    [TestCase(true)]
    public void OldStarterSavesGainRoomWithoutPayingAgainOrLosingExistingState(bool customGate)
    {
        var directory = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));
        try
        {
            var outline = new[] { new Vector2Int(2, 2), new Vector2Int(18, 2), new Vector2Int(18, 18), new Vector2Int(2, 18) };
            var gateSocket = customGate ? new DefensePiece("gate", new(8, 0), 2) : new DefensePiece("gate", new(7, 18), 0);
            Assert.That(PerimeterPlan.Create(outline, gateSocket, out var oldPlan, true), Is.Null);
            typeof(Settlement).GetMethod("ApplyPerimeter", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(state, new object[] { oldPlan, null });
            Assert.That(state.BuildMoat(0), Is.Null);
            state.Advance(state.DefenseJobs.Single().ReadyAt);
            Assert.That(state.UpgradeDefense(DefenseWork.Walls, state.SimulatedAt), Is.Null);
            var house = state.Buildings.Single(b => b.Definition.id == "house");
            var gate = state.DefenseRepresentative(DefenseWork.Gate);
            var path = Path.Combine(directory.FullName, "kingdom.json");
            var save = new KingdomSave(path);
            var now = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            save.Save(state, now);
            if (!customGate)
            {
                // Version 1 starter saves only wrote an outline after a Gate move or expansion.
                var json = File.ReadAllText(path);
                int from = json.IndexOf(",\"outline\":", StringComparison.Ordinal);
                int to = json.IndexOf(",\"gateAnchor\":", from, StringComparison.Ordinal);
                File.WriteAllText(path, json.Remove(from, to - from));
            }
            var restored = save.Load(catalog, now);
            Assert.That(restored.Grid.Bounds, Is.EqualTo(PerimeterPlan.StarterBounds));
            Assert.That(restored.Stock, Is.EqualTo(state.Stock));
            Assert.That(restored.HasMoat, Is.True);
            Assert.That(restored.Castle.Id, Is.EqualTo(state.Castle.Id));
            Assert.That(restored.Grid.At(house.Anchor).Id, Is.EqualTo(house.Id));
            Assert.That(restored.DefenseRepresentative(DefenseWork.Gate).Id, Is.EqualTo(gate.Id));
            Assert.That(restored.Perimeter.Gate.Turn, Is.EqualTo(gate.Turn));
            Assert.That(restored.DefenseJobs.Single().Id, Is.EqualTo(state.DefenseJobs.Single().Id));
            restored.Advance(restored.DefenseJobs.Single().ReadyAt);
            Assert.That(restored.DefenseLevel(DefenseWork.Walls), Is.EqualTo(2));
        }
        finally { directory.Delete(true); }
    }

    [Serializable]
    sealed class LegacyJob
    {
        public string id;
        public DefenseWork kind;
        public int level, gateTurn;
        public Vector2Int gateAnchor;
        public Vector2Int[] outline;
        public float duration;
        public double readyAt;
    }

    [Test]
    public void LegacyPendingExpansionUnlocksOnLoadWithoutASecondCharge()
    {
        var directory = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));
        try
        {
            string path = Path.Combine(directory.FullName, "kingdom.json");
            var now = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var quote = state.QuoteExpansion(EastExtension, out var plan);
            catalog.startingMaterials = state.Stock.Pay(quote.Cost);
            var prepaid = new Settlement(catalog);
            new KingdomSave(path).Save(prepaid, now);
            var legacy = new LegacyWork
            {
                defenseJobs = new[] { new LegacyJob { id = Guid.NewGuid().ToString(), kind = DefenseWork.Expansion,
                    level = quote.Level, gateAnchor = plan.Gate.Anchor, gateTurn = plan.Gate.Turn, outline = EastExtension,
                    duration = quote.Seconds, readyAt = quote.Seconds } }
            };
            var json = File.ReadAllText(path);
            int field = json.IndexOf("\"defenseJobs\":", StringComparison.Ordinal);
            File.WriteAllText(path, json.Substring(0, field) + JsonUtility.ToJson(legacy).Substring(1));
            var restored = new KingdomSave(path).Load(catalog, now);
            Assert.That(restored.Grid.IsBuildable(new(22, 10)), Is.True);
            Assert.That(restored.Stock, Is.EqualTo(prepaid.Stock));
            Assert.That(restored.DefenseJobs.Single().ReadyAt, Is.EqualTo(quote.Seconds));
            Assert.That(restored.Buildings.Any(building => restored.DefenseJobFor(building) != null), Is.True);
        }
        finally { directory.Delete(true); }
    }
}
