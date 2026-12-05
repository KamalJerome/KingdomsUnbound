using System;
using System.Linq;
using Kingdoms;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public sealed class SettlementTests
{
    KingdomCatalog catalog;
    Settlement settlement;
    static readonly Vector2Int Producer1 = new(12, 3), Producer2 = new(12, 9);

    [SetUp]
    public void StartKingdom()
    {
        var source = AssetDatabase.LoadAssetAtPath<KingdomCatalog>("Assets/Kingdoms/BuildingCatalog.asset");
        Assert.That(source, Is.Not.Null);
        catalog = ScriptableObject.CreateInstance<KingdomCatalog>();
        catalog.startingMaterials = new Materials(1000, 1000);
        catalog.buildings = source.buildings.Select(item => new BuildingDefinition
        {
            id = item.id, title = item.title, footprint = item.footprint, copies = item.copies,
            fixedCap = item.fixedCap, requiredCastle = item.requiredCastle, requiredPlayer = item.requiredPlayer, inCatalog = item.inCatalog,
            movable = item.movable, construction = item.construction, upgrades = (Work[])item.upgrades.Clone(),
            models = item.models, appearanceStarts = item.appearanceStarts
        }).ToArray();
        settlement = new Settlement(catalog);
    }

    [TearDown]
    public void Cleanup() => UnityEngine.Object.DestroyImmediate(catalog);

    BuildingDefinition Find(string id) => catalog.buildings.Single(item => item.id == id);

    [Test]
    public void StarterTerritoryFitsFourProducersAndAStorehouseWithoutMovingStarterBuildings()
    {
        Assert.That(settlement.Buildings.Count(item => item.Definition.id == "corner_tower"), Is.EqualTo(4));
        Assert.That(settlement.Grid.Bounds.size, Is.EqualTo(new Vector2Int(26, 24)));
        Assert.That(settlement.Grid.OccupiedCount, Is.EqualTo(109));
        var startingBuildings = settlement.Buildings.Where(b => b.Definition.copies != CopyRule.Perimeter).ToArray();
        var startingAnchors = startingBuildings.Select(b => b.Anchor).ToArray();
        var sites = new (string id, Vector2Int anchor)[]
        {
            ("lumberyard", new(14, 0)), ("quarry", new(14, 7)),
            ("farm", new(14, 14)), ("mine", new(7, 14)), ("storehouse", new(-3, 14))
        };
        settlement.SetPlayerLevel(4);
        Assert.That(settlement.Upgrade(settlement.Castle, 0), Is.Null);
        settlement.Advance(settlement.Castle.ReadyAt);
        foreach (var (id, anchor) in sites)
        {
            var item = Find(id);
            Assert.That(settlement.Place(item, anchor, 0, settlement.SimulatedAt, out var placed), Is.Null, id);
            if (placed.PendingLevel != 0) settlement.Advance(placed.ReadyAt);
        }
        Assert.That(startingBuildings.Select(b => b.Anchor), Is.EqualTo(startingAnchors));
        Assert.That(settlement.Grid.OccupiedCount, Is.EqualTo(288));
    }

    [TestCase(-5, 8)]
    [TestCase(17, 10)]
    [TestCase(14, 17)]
    [TestCase(-3, -3)]
    [TestCase(3, 4)]
    public void RejectedPlacementDoesNotSpendOrReserve(int x, int y)
    {
        var before = settlement.Stock;
        Assert.That(settlement.Place(Find("lumberyard"), new Vector2Int(x, y), 0, 0, out var building), Is.Not.Null);
        Assert.That(building, Is.Null);
        Assert.That(settlement.Stock, Is.EqualTo(before));
        Assert.That(settlement.Grid.OccupiedCount, Is.EqualTo(109));
    }

    [Test]
    public void MoveCanOverlapItselfAndAnInvalidMoveKeepsTheOriginal()
    {
        Assert.That(settlement.Place(Find("lumberyard"), Producer1, 0, 0, out var building), Is.Null);
        settlement.Advance(building.ReadyAt);
        var id = building.Id;
        var stock = settlement.Stock;
        Assert.That(settlement.Move(building, new Vector2Int(17, 3), 1), Is.Not.Null);
        Assert.That(building.Anchor, Is.EqualTo(Producer1));
        Assert.That(settlement.Grid.At(Producer1), Is.SameAs(building));
        var next = new Vector2Int(12, 4);
        Assert.That(settlement.Move(building, next, 1), Is.Null);
        Assert.That(settlement.Grid.At(Producer1), Is.Null);
        Assert.That(settlement.Grid.At(next), Is.SameAs(building));
        Assert.That(building.Turn, Is.EqualTo(1));
        Assert.That(building.Id, Is.EqualTo(id));
        Assert.That(settlement.Stock, Is.EqualTo(stock));
    }

    [Test]
    public void RotationReservesEveryCellOfTheRotatedStorehouse()
    {
        settlement.SetPlayerLevel(4);
        Assert.That(settlement.Upgrade(settlement.Castle, 0), Is.Null);
        settlement.Advance(settlement.Castle.ReadyAt);
        var anchor = new Vector2Int(6, 16);
        Assert.That(settlement.Place(Find("storehouse"), anchor, 0, settlement.SimulatedAt, out _), Is.Not.Null);
        Assert.That(settlement.Place(Find("storehouse"), anchor, 1, settlement.SimulatedAt, out var item), Is.Null);
        Assert.That(item.Size, Is.EqualTo(new Vector2Int(7, 5)));
        Assert.That(settlement.Grid.At(new Vector2Int(12, 20)), Is.SameAs(item));
        Assert.That(settlement.Grid.At(new Vector2Int(12, 15)), Is.Null);
        Assert.That(settlement.Grid.OccupiedCount, Is.EqualTo(144));
    }

    [Test]
    public void CastleMovesInsideWallsWithoutLosingOwnershipOrMaterials()
    {
        var castle = settlement.Castle;
        var start = castle.Anchor;
        var id = castle.Id;
        var stock = settlement.Stock;
        Assert.That(settlement.Move(castle, new Vector2Int(-5, 3), 0), Does.Contain("territory"));
        Assert.That(settlement.Move(castle, new Vector2Int(13, 3), 0), Does.Contain("territory"));
        Assert.That(castle.Anchor, Is.EqualTo(start));
        Assert.That(settlement.Move(castle, new Vector2Int(3, 3), 0), Is.Null);
        Assert.That(settlement.Grid.At(start), Is.Null);
        Assert.That(settlement.Grid.At(castle.Anchor), Is.SameAs(castle));
        Assert.That(settlement.Castle, Is.SameAs(castle));
        Assert.That(castle.Id, Is.EqualTo(id));
        Assert.That(settlement.Stock, Is.EqualTo(stock));
        Assert.That(settlement.BuildBlock(castle.Definition), Does.Contain("Only one"));
    }

    [Test]
    public void UpgradeTimersAndBothAppearanceTransitionsPreserveIdentityAndFootprint()
    {
        var house = settlement.Buildings.Single(item => item.Definition.id == "house");
        var id = house.Id;
        var cell = house.Anchor;
        double now = 0;
        for (int target = 2; target <= 9; target++)
        {
            var startStock = settlement.Stock;
            var work = house.Definition.upgrades[target - 2];
            Assert.That(settlement.Upgrade(house, now), Is.Null);
            Assert.That(settlement.Stock, Is.EqualTo(startStock.Pay(work.cost)));
            if (work.seconds > 0)
            {
                Assert.That(house.Level, Is.EqualTo(target - 1));
                Assert.That(settlement.Upgrade(house, now), Does.Contain("progress"));
                Assert.That(settlement.Advance(now + work.seconds / 2), Is.False);
                now += work.seconds;
                Assert.That(settlement.Advance(now), Is.True);
            }
            Assert.That(house.Level, Is.EqualTo(target));
            Assert.That(house.Definition.Tier(target), Is.EqualTo((target - 1) / 3 + 1));
            Assert.That(house.Definition.Model(target) == house.Definition.Model(target - 1), Is.EqualTo(target != 4 && target != 7));
            Assert.That(settlement.Grid.At(cell), Is.SameAs(house));
            Assert.That(house.Anchor, Is.EqualTo(cell));
            Assert.That(house.Id, Is.EqualTo(id));
        }
        Assert.That(settlement.Upgrade(house, now), Is.EqualTo("Max level."));
    }

    [Test]
    public void TreasuryUnlocksAtThePlayerLevelRequirement()
    {
        var treasury = Find("treasury");
        settlement.SetPlayerLevel(treasury.requiredPlayer);
        while (settlement.CastleLevel < 5)
        {
            Assert.That(settlement.Upgrade(settlement.Castle, settlement.SimulatedAt), Is.Null);
            settlement.Advance(settlement.Castle.ReadyAt);
        }
        settlement.SetPlayerLevel(treasury.requiredPlayer - 1);
        Assert.That(settlement.BuildBlock(treasury), Does.Contain($"Player level {treasury.requiredPlayer}"));
        settlement.SetPlayerLevel(treasury.requiredPlayer);
        Assert.That(settlement.CastleLevel, Is.EqualTo(5));
        Assert.That(settlement.BuildBlock(treasury), Is.Null);
    }

    [Test]
    public void CapAndUnlockChecksPrecedePlacementAndPreventSpending()
    {
        Assert.That(settlement.BuildBlock(Find("castle")), Does.Contain("Only one"));
        Assert.That(settlement.BuildBlock(Find("storehouse")), Does.Contain("Castle level 2"));
        CollectionAssert.AreEqual(new[] {0, 1, 1, 3, 3, 3, 5, 5, 5},
            Enumerable.Range(1, 9).Select(Find("storehouse").Cap).ToArray());
        CollectionAssert.AreEqual(new[] {3, 5, 7, 9, 11, 13, 15, 17, 19},
            Enumerable.Range(1, 9).Select(Find("lumberyard").Cap).ToArray());
        var house = Find("house");
        house.copies = CopyRule.Fixed;
        house.fixedCap = 1;
        var before = settlement.Stock;
        Assert.That(settlement.Place(house, Producer1, 0, 0, out _), Does.Contain("Copy limit"));
        Assert.That(settlement.Stock, Is.EqualTo(before));
        Find("lumberyard").construction = new Work(before.wood + 1, 0);
        Assert.That(settlement.Place(Find("lumberyard"), Producer1, 0, 0, out _), Does.Contain("1 more Wood"));
        Assert.That(settlement.Stock, Is.EqualTo(before));
    }
}

