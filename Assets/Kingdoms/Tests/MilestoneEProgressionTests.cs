using System;
using System.IO;
using System.Linq;
using Kingdoms;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public sealed class MilestoneEProgressionTests
{
    static readonly DateTime SavedAt = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    KingdomCatalog catalog;

    [SetUp] public void SetUp() => catalog = UnityEngine.Object.Instantiate(
        AssetDatabase.LoadAssetAtPath<KingdomCatalog>("Assets/Kingdoms/BuildingCatalog.asset"));

    [TearDown] public void CleanUp() => UnityEngine.Object.DestroyImmediate(catalog);

    BuildingDefinition Find(string id) => catalog.buildings.Single(b => b.id == id);

    PlacedBuilding Build(Settlement state, string id, Vector2Int anchor)
    {
        Assert.That(state.Place(Find(id), anchor, 0, state.SimulatedAt, out var placed), Is.Null, id);
        if (placed.PendingLevel != 0) state.Advance(placed.ReadyAt);
        return placed;
    }

    void Upgrade(Settlement state, PlacedBuilding building)
    {
        Assert.That(state.Upgrade(building, state.SimulatedAt), Is.Null);
        state.Advance(building.ReadyAt);
    }

    (PlacedBuilding yard, PlacedBuilding quarry) Tutorial(Settlement state)
    {
        var yard = Build(state, "lumberyard", new(14, 0));
        Assert.That(state.PlayerXp, Is.Zero);
        var quarry = Build(state, "quarry", new(14, 7));
        Assert.That(state.PlayerXp, Is.EqualTo(100));
        Build(state, "farm", new(14, 14));
        Build(state, "mine", new(7, 14));
        Assert.That(state.PlayerLevel, Is.EqualTo(3));
        Assert.That(state.PlayerXp, Is.EqualTo(250));
        return (yard, quarry);
    }

    [Test]
    public void TutorialAndQuestsReachTheFirstCastleGateAndBankExcessXp()
    {
        var state = new Settlement(catalog);
        Assert.That(state.UpgradeBlock(state.Castle), Is.EqualTo("Requires Player level 4."));
        var (yard, quarry) = Tutorial(state);
        Assert.That(state.ConstructionSlots, Is.EqualTo(2));
        foreach (var kind in new[] { QuestKind.Wood, QuestKind.Stone })
        {
            Assert.That(state.AcceptQuest(kind), Is.True);
            state.Advance(state.SimulatedAt + 600);
            Assert.That(state.ActiveQuest, Is.EqualTo(QuestKind.None));
        }
        Assert.That(state.PlayerLevel, Is.EqualTo(4));
        for (int i = 0; i < 2; i++)
        {
            Assert.That(state.AcceptQuest(QuestKind.ProducerUpgrades), Is.True);
            Upgrade(state, yard);
            Upgrade(state, quarry);
        }
        Assert.That(state.PlayerLevel, Is.EqualTo(4));
        Assert.That(state.PlayerXp, Is.EqualTo(700));
        Upgrade(state, state.Castle);
        Assert.That(state.PlayerLevel, Is.EqualTo(5));
        Assert.That(state.ConstructionSlots, Is.EqualTo(2));
        Assert.That(Build(state, "storehouse", new(-3, 14)).Level, Is.EqualTo(1));
    }

    [Test]
    public void ConstructionSlotsUnlockAtFifteenLevelIntervalsAndCapAtTen()
    {
        var state = new Settlement(catalog, 61);
        Assert.That(state.PlayerLevel, Is.EqualTo(4));
        Assert.That(state.ConstructionSlots, Is.EqualTo(2), "Banked XP must not unlock slots.");
        while (state.CastleLevel < state.Castle.Definition.MaxLevel) Upgrade(state, state.Castle);

        foreach (var (level, slots) in new[] { (1, 2), (14, 2), (15, 4), (29, 4), (30, 6), (44, 6), (45, 8), (59, 8), (60, 10), (75, 10) })
        {
            state.SetPlayerLevel(level);
            Assert.That(state.PlayerLevel, Is.EqualTo(level));
            Assert.That(state.ConstructionSlots, Is.EqualTo(slots), $"Player level {level}");
        }
    }

    [Test]
    public void AcceptedQuestPaysOnceAcrossOfflineProgressAndReload()
    {
        var state = new Settlement(catalog);
        Tutorial(state);
        Assert.That(state.AcceptQuest(QuestKind.Wood), Is.True);
        state.Advance(state.SimulatedAt + 40);
        WithSave(path =>
        {
            var save = new KingdomSave(path);
            save.Save(state, SavedAt);
            var pending = save.Load(catalog, SavedAt);
            Assert.That(pending.QuestProgress, Is.EqualTo(state.QuestProgress).And.GreaterThan(0));
            Assert.That(pending.ActiveQuestReward, Is.EqualTo(100));
            var done = save.Load(catalog, SavedAt.AddMinutes(15));
            Assert.That(done.PlayerXp, Is.EqualTo(350));
            Assert.That(done.ActiveQuest, Is.EqualTo(QuestKind.None));
            save.Save(done, SavedAt.AddMinutes(15));
            Assert.That(save.Load(catalog, SavedAt.AddHours(1)).PlayerXp, Is.EqualTo(350));
        });
    }

    [Test]
    public void TaxesAccrueOnlyAfterTreasuryAndUseTheRateForEachInterval()
    {
        var state = new Settlement(catalog);
        state.SetPlayerLevel(25);
        while (state.CastleLevel < 5) Upgrade(state, state.Castle);
        Build(state, "tavern", new(-3, 14));
        Build(state, "marketplace", new(13, -1));
        state.Advance(state.SimulatedAt + 600);
        Assert.That(state.Coins, Is.Zero);
        Build(state, "treasury", new(13, 10));
        Assert.That(state.CoinsPerMinute, Is.EqualTo(8.4).Within(.00001));
        state.Advance(state.SimulatedAt + 30);
        Assert.That(state.Coins, Is.Zero);
        int order = state.PublicOrder;
        Assert.That(state.SetTaxRate(TaxRate.High), Is.True);
        Assert.That(state.PublicOrder, Is.LessThan(order));
        WithSave(path =>
        {
            var save = new KingdomSave(path);
            save.Save(state, SavedAt);
            var after = save.Load(catalog, SavedAt.AddSeconds(30));
            Assert.That(after.Coins, Is.EqualTo(10));
            var wood = after.Stock.wood;
            Assert.That(after.BuyMaterials(Resource.Wood), Is.True);
            Assert.That(after.Coins, Is.Zero);
            Assert.That(after.Stock.wood, Is.EqualTo(wood + 20));
            Assert.That(after.BuyMaterials(Resource.Wood), Is.False);
        });
    }

    [Test]
    public void HousesAndOrnamentsChangePublicOrderAndProductionSpeed()
    {
        var state = new Settlement(catalog);
        state.SetPlayerLevel(4);
        Assert.That(state.PublicOrder, Is.EqualTo(77));
        Build(state, "garden", Vector2Int.zero);
        Assert.That(state.PublicOrder, Is.EqualTo(80));
        Assert.That(state.ProductionSpeed, Is.EqualTo(1.1));
        Build(state, "house", new(-3, 12));
        Assert.That(state.Population, Is.EqualTo(16));
        Assert.That(state.PublicOrder, Is.EqualTo(79));
        Assert.That(state.ProductionSpeed, Is.EqualTo(1));
    }

    [Test]
    public void PhaseOneCatalogContainsAllResearchAndOrnamentAssets()
    {
        foreach (var (id, requiredCastle) in new[] { ("academy", 3), ("military_camp", 4) })
        {
            var entry = Find(id);
            Assert.That(entry.requiredCastle, Is.EqualTo(requiredCastle));
            Assert.That(entry.footprint, Is.EqualTo(new Vector2Int(10, 8)));
            Assert.That(entry.copies, Is.EqualTo(CopyRule.Unique));
            Assert.That(entry.appearanceStarts, Is.EqualTo(new[] { 1, 5 }));
            Assert.That(entry.MaxLevel, Is.EqualTo(9));
            Assert.That(entry.models.All(model => model), Is.True);
            Assert.That(entry.heroPreviews.All(hero => hero), Is.True);
        }

        var state = new Settlement(catalog);
        int startOrder = state.PublicOrder;
        foreach (var (id, x) in new[] { ("garden", -3), ("statue", -1), ("fountain", 1), ("flag_decoration", 5) })
        {
            var entry = Find(id);
            Assert.That(entry.category, Is.EqualTo(BuildingCategory.Decorations));
            Assert.That(entry.construction.seconds, Is.Zero);
            Assert.That(entry.models.Single(), Is.Not.Null);
            Assert.That(entry.heroPreviews.Single(), Is.Not.Null);
            Build(state, id, new Vector2Int(x, -1));
        }
        Assert.That(state.OrnamentBonus, Is.EqualTo(13));
        Assert.That(state.PublicOrder, Is.EqualTo(startOrder + 13));
    }

    [Test]
    public void LegacyPlayerLevelMigratesToBankedXpWithoutSkippingTheCastleCeiling()
    {
        var state = new Settlement(catalog);
        state.SetPlayerLevel(6);
        WithSave(path =>
        {
            var save = new KingdomSave(path);
            save.Save(state, SavedAt);
            var json = File.ReadAllText(path).Replace("\"version\":2", "\"version\":1")
                .Replace("\"playerLevel\":4", "\"playerLevel\":6");
            File.WriteAllText(path, json);
            var migrated = save.Load(catalog, SavedAt);
            Assert.That(migrated.PlayerXp, Is.EqualTo(Settlement.XpForLevel(6)));
            Assert.That(migrated.PlayerLevel, Is.EqualTo(4));
            Assert.That(migrated.TutorialStep, Is.EqualTo(2));
            Assert.That(migrated.Stock, Is.EqualTo(state.Stock));
        });
    }

    static void WithSave(Action<string> check)
    {
        var directory = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));
        try { check(Path.Combine(directory.FullName, "kingdom.json")); }
        finally { directory.Delete(true); }
    }
}
