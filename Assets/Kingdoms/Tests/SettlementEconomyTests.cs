using System;
using System.IO;
using System.Linq;
using Kingdoms;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public sealed class SettlementEconomyTests
{
    static readonly Vector2Int FirstSite = new(12, 3), SecondSite = new(12, 9);
    static readonly DateTime SavedAt = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    KingdomCatalog catalog;

    [SetUp]
    public void SetUp()
    {
        var source = AssetDatabase.LoadAssetAtPath<KingdomCatalog>("Assets/Kingdoms/BuildingCatalog.asset");
        catalog = UnityEngine.Object.Instantiate(source);
    }

    [TearDown]
    public void TearDown() => UnityEngine.Object.DestroyImmediate(catalog);

    BuildingDefinition Definition(string id) => catalog.buildings.Single(item => item.id == id);

    PlacedBuilding Place(Settlement settlement, string id, Vector2Int site, int turn = 0)
    {
        Assert.That(settlement.Place(Definition(id), site, turn, settlement.SimulatedAt, out var building), Is.Null);
        return building;
    }

    [TestCase("lumberyard", Resource.Wood)]
    [TestCase("quarry", Resource.Stone)]
    [TestCase("farm", Resource.Wheat)]
    [TestCase("mine", Resource.IronOre)]
    public void ProducersPreservePausedProgressAndFillTheLastCapacitySlot(string id, Resource output)
    {
        Definition("castle").storagePerResource = 1001;
        var settlement = new Settlement(catalog);
        var building = Place(settlement, id, FirstSite);
        settlement.Advance(building.ReadyAt);
        var production = building.Definition.production;
        int starterAmount = settlement.Stock[output];
        settlement.Advance(settlement.SimulatedAt + 2);
        settlement.SetProductionPaused(building, true);
        settlement.Advance(200);
        Assert.That(building.ProductionProgress, Is.EqualTo(2));
        Assert.That(settlement.Stock[output], Is.EqualTo(starterAmount));
        settlement.SetProductionPaused(building, false);
        settlement.Advance(200 + production.cycleSeconds - 2);
        Assert.That(settlement.Stock[output], Is.EqualTo(starterAmount + production.yield));
        settlement.Advance(86400 * 365);
        Assert.That(settlement.Stock[output], Is.EqualTo(1001));
        Assert.That(settlement.ProductionBlock(building), Is.EqualTo("Storage full"));
    }

    [TestCase("bakery", Resource.Wheat, Resource.Food)]
    [TestCase("foundry", Resource.IronOre, Resource.Iron)]
    public void ProcessorsRespectLimitsAndUpgradesIncreaseBatchYield(string id, Resource input, Resource output)
    {
        var opening = catalog.startingMaterials;
        opening[input] = 18;
        catalog.startingMaterials = opening;
        var settlement = new Settlement(catalog);
        var processor = Place(settlement, id, FirstSite);
        var recipe = processor.Definition.production;
        settlement.SetProcessorLimits(processor, 1, 10);
        settlement.Advance(200);
        Assert.That(settlement.Stock[output], Is.EqualTo(1));
        Assert.That(settlement.Stock[input], Is.EqualTo(15));
        settlement.SetProcessorLimits(processor, 20, 10);
        settlement.Advance(400);
        Assert.That(settlement.Stock[output], Is.EqualTo(2));
        Assert.That(settlement.Stock[input], Is.EqualTo(12));

        Assert.That(settlement.Upgrade(processor, 400), Is.Null);
        settlement.Advance(processor.ReadyAt);
        Assert.That(processor.Level, Is.EqualTo(2));
        settlement.SetProcessorLimits(processor, 90, 26);
        Assert.That(processor.OutputLimit, Is.EqualTo(90));
        Assert.That(processor.ReserveLimit, Is.EqualTo(26));
        settlement.SetProcessorLimits(processor, 20, 9);
        settlement.Advance(settlement.SimulatedAt + recipe.cycleSeconds);
        Assert.That(settlement.Stock[output], Is.EqualTo(4));
        Assert.That(settlement.Stock[input], Is.EqualTo(9));
    }

    [Test]
    public void SimultaneousProcessorsCannotSpendTheSameInput()
    {
        Definition("bakery").copies = CopyRule.Fixed;
        Definition("bakery").fixedCap = 2;
        catalog.startingMaterials.wheat = 5;
        var settlement = new Settlement(catalog);
        var first = Place(settlement, "bakery", FirstSite);
        var second = Place(settlement, "bakery", SecondSite);
        settlement.SetProcessorLimits(first, 40, 1);
        settlement.SetProcessorLimits(second, 40, 1);

        settlement.Advance(1000);
        Assert.That(settlement.Stock.wheat, Is.EqualTo(2));
        Assert.That(settlement.Stock.food, Is.EqualTo(1));
        Assert.That(second.ProductionProgress, Is.EqualTo(second.Definition.production.cycleSeconds));
    }

    [Test]
    public void AFullOutputStoreLeavesIngredientsUntouched()
    {
        catalog.startingMaterials.wheat = 20;
        catalog.startingMaterials.food = 1000;
        var settlement = new Settlement(catalog);
        var bakery = Place(settlement, "bakery", FirstSite);
        settlement.Advance(86400);
        Assert.That(settlement.ProductionBlock(bakery), Is.EqualTo("Storage full"));
        Assert.That(settlement.Stock.food, Is.EqualTo(1000));
        Assert.That(settlement.Stock.wheat, Is.EqualTo(20));
    }

    [Test]
    public void StorageIncreasesOnlyAfterTheBuildingOrUpgradeCompletes()
    {
        var settlement = new Settlement(catalog);
        settlement.SetPlayerLevel(4);
        Assert.That(settlement.ResourceCapacity, Is.EqualTo(1000));
        Assert.That(settlement.Upgrade(settlement.Castle, 0), Is.Null);
        Assert.That(settlement.ResourceCapacity, Is.EqualTo(1000));
        settlement.Advance(settlement.Castle.ReadyAt);
        Assert.That(settlement.ResourceCapacity, Is.EqualTo(1250));
        var building = Place(settlement, "storehouse", new Vector2Int(6, 13), 1);
        settlement.Advance(building.ReadyAt - 1);
        Assert.That(settlement.ResourceCapacity, Is.EqualTo(1250));
        settlement.Advance(building.ReadyAt);
        Assert.That(settlement.ResourceCapacity, Is.EqualTo(3750));
        Assert.That(settlement.Upgrade(building, settlement.SimulatedAt), Is.Null);
        Assert.That(settlement.ResourceCapacity, Is.EqualTo(3750));
        settlement.Advance(building.ReadyAt);
        Assert.That(settlement.ResourceCapacity, Is.EqualTo(4375));
    }

    [Test]
    public void ConstructionSlotsBlockBothKindsOfWorkAndFreeOnCompletion()
    {
        var settlement = new Settlement(catalog);
        var house = settlement.Buildings.Single(b => b.Definition.id == "house");
        Assert.That(settlement.ConstructionSlots, Is.EqualTo(2));
        var bakery = Place(settlement, "bakery", FirstSite);
        Place(settlement, "foundry", SecondSite);
        Assert.That(settlement.ActiveConstructionCount, Is.EqualTo(2));
        var stock = settlement.Stock;

        var blocked = settlement.Place(Definition("house"), new Vector2Int(8, 14), 0, 0, out _);
        Assert.That(blocked, Does.Contain("construction slots"));
        Assert.That(settlement.Upgrade(house, 0), Does.Contain("construction slots"));
        Assert.That(settlement.Stock, Is.EqualTo(stock));
        Assert.That(bakery.WorkProgress(bakery.ReadyAt - bakery.WorkDuration * .5), Is.EqualTo(.5));

        settlement.Advance(bakery.ReadyAt);
        Assert.That(settlement.ActiveConstructionCount, Is.EqualTo(1));
        Assert.That(settlement.Upgrade(house, settlement.SimulatedAt), Is.Null);
        Assert.That(settlement.ActiveConstructionCount, Is.EqualTo(2));
        settlement.SetPlayerLevel(2);
        Assert.That(settlement.ConstructionSlots, Is.EqualTo(2));
    }

    [Test]
    public void SaveAndOfflineCatchUpMatchOnlineWorkAndConversion()
    {
        var online = new Settlement(catalog);
        online.SetPlayerLevel(4);
        Assert.That(online.Upgrade(online.Castle, 0), Is.Null);
        var farm = Place(online, "farm", FirstSite);
        online.Advance(farm.ReadyAt);
        var bakery = Place(online, "bakery", SecondSite);
        var movedAnchor = new Vector2Int(12, 2);
        Assert.That(online.Move(farm, movedAnchor, 1), Is.Null);
        online.SetProcessorLimits(bakery, 32, 12);
        double checkpoint = online.SimulatedAt + .5;
        online.Advance(checkpoint);

        WithSavePath(path =>
        {
            new KingdomSave(path).Save(online, SavedAt);
            var offline = new KingdomSave(path).Load(catalog, SavedAt.AddSeconds(300));
            for (double now = checkpoint + .25; now <= checkpoint + 300; now += .25) online.Advance(now);

            Assert.That(offline.Stock, Is.EqualTo(online.Stock));
            Assert.That(offline.CastleLevel, Is.EqualTo(2));
            Assert.That(offline.ResourceCapacity, Is.EqualTo(1250));
            Assert.That(offline.ConstructionSlots, Is.EqualTo(2));
            var restoredFarm = offline.Buildings.Single(item => item.Id == farm.Id);
            var restoredBakery = offline.Buildings.Single(item => item.Id == bakery.Id);
            Assert.That(restoredFarm.Anchor, Is.EqualTo(movedAnchor));
            Assert.That(restoredFarm.Turn, Is.EqualTo(1));
            Assert.That(restoredBakery.PendingLevel, Is.Zero);
            Assert.That(restoredBakery.OutputLimit, Is.EqualTo(32));
            Assert.That(restoredBakery.ReserveLimit, Is.EqualTo(12));
            Assert.That(restoredBakery.ProductionProgress, Is.EqualTo(bakery.ProductionProgress).Within(.00001));
        });
    }

    [Test]
    public void CorruptPrimaryRecoversBackupAndClockRewindNeverAddsProgress()
    {
        var settlement = new Settlement(catalog);
        var yard = Place(settlement, "lumberyard", FirstSite);
        double checkpoint = yard.ReadyAt + 2;
        settlement.Advance(checkpoint);
        settlement.SetProductionPaused(yard, true);
        WithSavePath(path =>
        {
            var save = new KingdomSave(path);
            save.Save(settlement, SavedAt);
            settlement.SetProductionPaused(yard, false);
            settlement.Advance(checkpoint + 10);
            save.Save(settlement, SavedAt.AddSeconds(10));
            File.WriteAllText(path, "truncated");
            var recovered = new KingdomSave(path);
            var restored = recovered.Load(catalog, SavedAt.AddHours(-1));
            var pausedYard = restored.Buildings.Single(item => item.Id == yard.Id);
            Assert.That(pausedYard.ProductionPaused, Is.True);
            Assert.That(pausedYard.ProductionProgress, Is.EqualTo(2));
            Assert.That(restored.SimulatedAt, Is.EqualTo(checkpoint));
            recovered.Save(restored, SavedAt.AddHours(-1));
            var repeat = new KingdomSave(path).Load(catalog, SavedAt);
            Assert.That(repeat.SimulatedAt, Is.EqualTo(checkpoint));
        });
    }

    [TestCase(1)]
    [TestCase(3)]
    [TestCase(6)]
    [TestCase(9)]
    public void HourOfOnlineWorkMatchesOfflineAndMonthOfOfflineWorkRespectsStorage(int castleLevel)
    {
        var online = new Settlement(catalog, 60);
        while (online.CastleLevel < castleLevel)
        {
            Assert.That(online.Upgrade(online.Castle, online.SimulatedAt), Is.Null);
            online.Advance(online.Castle.ReadyAt);
        }
        var sites = new (string id, Vector2Int cell)[]
        {
            ("farm", new(14, 0)), ("mine", new(14, 7)), ("bakery", new(14, 14)), ("foundry", new(7, 14))
        };
        foreach (var (id, cell) in sites)
        {
            var building = Place(online, id, cell);
            online.Advance(building.ReadyAt);
        }
        if (castleLevel > 1)
        {
            var storehouse = Place(online, "storehouse", new Vector2Int(-3, 14));
            online.Advance(storehouse.ReadyAt);
        }

        WithSavePath(path =>
        {
            var save = new KingdomSave(path);
            double checkpoint = online.SimulatedAt;
            save.Save(online, SavedAt);
            var offline = save.Load(catalog, SavedAt.AddHours(1));
            for (int second = 1; second <= 3600; second++) online.Advance(checkpoint + second);
            Assert.That(offline.Stock, Is.EqualTo(online.Stock));
            foreach (var item in online.Buildings.Where(item => item.Definition.production.Enabled))
            {
                var saved = offline.Buildings.Single(other => other.Id == item.Id);
                Assert.That(saved.ProductionProgress, Is.EqualTo(item.ProductionProgress).Within(.00001));
            }

            var month = save.Load(catalog, SavedAt.AddDays(30));
            Assert.That(month.Buildings.Select(item => item.Id), Is.EqualTo(online.Buildings.Select(item => item.Id)));
            foreach (var resource in ResourcesList.All)
                Assert.That(month.Stock[resource], Is.InRange(0, month.ResourceCapacity), resource.Name());
            Assert.That(month.Stock[Resource.Food], Is.GreaterThan(0));
            Assert.That(month.Stock[Resource.Iron], Is.GreaterThan(0));
        });
    }

    [Test]
    public void InterruptedTemporaryWriteRestoresTheLastCommittedConstruction()
    {
        var state = new Settlement(catalog);
        var bakery = Place(state, "bakery", FirstSite);
        WithSavePath(path =>
        {
            new KingdomSave(path).Save(state, SavedAt);
            File.WriteAllText(path + ".tmp", "{\"version\":");
            var loaded = new KingdomSave(path).Load(catalog, SavedAt);
            Assert.That(loaded.Stock, Is.EqualTo(state.Stock));
            var restored = loaded.Buildings.Single(item => item.Id == bakery.Id);
            Assert.That(restored.PendingLevel, Is.EqualTo(1));
            Assert.That(restored.ReadyAt, Is.EqualTo(bakery.ReadyAt));
            loaded.Advance(restored.ReadyAt);
            Assert.That(restored.PendingLevel, Is.Zero);
        });
    }

    static void WithSavePath(Action<string> check)
    {
        var folder = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));
        try { check(Path.Combine(folder.FullName, "kingdom.json")); }
        finally { folder.Delete(true); }
    }
}
