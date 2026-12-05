using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Kingdoms
{
    public enum QuestKind { None, Wood, Stone, ProducerUpgrades, Food, Iron, Storehouse, Supplies, Processing, Expansion }

    public readonly struct QuestOption
    {
        public readonly QuestKind Kind;
        public readonly string Title, Objective;
        public readonly int Target, SecondaryTarget;
        public bool Hard => SecondaryTarget > 0;

        internal QuestOption(QuestKind kind, string title, string objective, int target, int secondaryTarget = 0) =>
            (Kind, Title, Objective, Target, SecondaryTarget) = (kind, title, objective, target, secondaryTarget);
    }

    [Serializable]
    internal struct ProgressionSnapshot
    {
        public long xp, questReward;
        public int tutorialStep, progress, secondary;
        public bool storehouseQuestCompleted;
        public QuestKind quest;
    }

    public sealed partial class Settlement
    {
        static readonly int[] PlayerCeilings = { 4, 9, 15, 22, 30, 39, 49, 60 };
        public static IReadOnlyList<QuestOption> QuestOptions { get; } = Array.AsReadOnly(new[]
        {
            new QuestOption(QuestKind.Wood, "Timber Supply", "Produce 120 Wood", 120),
            new QuestOption(QuestKind.Stone, "Stone Supply", "Produce 120 Stone", 120),
            new QuestOption(QuestKind.ProducerUpgrades, "Better Tools", "Complete two raw producer upgrades", 2),
            new QuestOption(QuestKind.Food, "Bakery Orders", "Produce 12 Food", 12),
            new QuestOption(QuestKind.Iron, "Foundry Orders", "Produce 12 Iron", 12),
            new QuestOption(QuestKind.Storehouse, "Room to Store", "Complete a Storehouse", 1),
            new QuestOption(QuestKind.Supplies, "Supply the Kingdom", "Produce 120 Wood and 120 Stone", 120, 120),
            new QuestOption(QuestKind.Processing, "Industry at Work", "Produce 30 Food and 30 Iron", 30, 30),
            new QuestOption(QuestKind.Expansion, "Grow the Kingdom", "Complete a wall expansion and two building upgrades", 1, 2)
        });

        ProgressionSnapshot progression;
        int earnedPlayerLevel = 1;
        public long PlayerXp => progression.xp;
        public int PlayerLevel => Math.Min(earnedPlayerLevel, PlayerLevelCeiling);
        public int PlayerLevelCeiling => CastleLevel <= PlayerCeilings.Length ? PlayerCeilings[CastleLevel - 1] : int.MaxValue;
        public int TutorialStep => progression.tutorialStep;
        public QuestKind ActiveQuest => progression.quest;
        public int QuestProgress => progression.progress;
        public int QuestSecondaryProgress => progression.secondary;
        public long ActiveQuestReward => progression.questReward;
        public string LatestQuestReward { get; private set; }

        public static long XpForLevel(int level)
        {
            decimal n = Math.Max(1, level) - 1;
            return (long)Math.Min(long.MaxValue, 25 * n * n + 75 * n);
        }

        public void SetPlayerLevel(int level)
        {
            progression.xp = XpForLevel(level);
            progression.tutorialStep = Math.Clamp(level, 1, 3) - 1;
            if (TutorialStep < 2)
            {
                progression.quest = QuestKind.None;
                progression.progress = progression.secondary = 0;
                progression.questReward = 0;
            }
            UpdateEarnedPlayerLevel();
            CheckTutorial();
        }

        public long QuestReward(QuestOption option) => (option.Hard ? 50L : 25L) * (PlayerLevel + 1L);

        public bool HasCompleted(string id) => buildings.Any(b => b.Definition.id == id && b.PendingLevel != 1);

        public bool CanOfferQuest(QuestKind kind)
        {
            if (TutorialStep < 2 || PlayerLevel < 3) return false;
            return kind switch
            {
                QuestKind.Wood or QuestKind.Stone or QuestKind.Supplies => true,
                QuestKind.ProducerUpgrades => buildings.Any(b => b.Definition.copies == CopyRule.Production && b.Level < b.Definition.MaxLevel),
                QuestKind.Food => HasCompleted("bakery"),
                QuestKind.Iron => HasCompleted("foundry"),
                QuestKind.Processing => HasCompleted("bakery") && HasCompleted("foundry"),
                QuestKind.Storehouse => CastleLevel >= 2 && !progression.storehouseQuestCompleted && !HasCompleted("storehouse"),
                QuestKind.Expansion => Perimeter.Outline.Any(point =>
                    (KingdomTerrain.AllowsExpansion(point + UnityEngine.Vector2Int.right * 6) && point.x == Perimeter.Bounds.xMax) ||
                    (KingdomTerrain.AllowsExpansion(point + UnityEngine.Vector2Int.left * 6) && point.x == Perimeter.Bounds.xMin) ||
                    (KingdomTerrain.AllowsExpansion(point + UnityEngine.Vector2Int.up * 6) && point.y == Perimeter.Bounds.yMax) ||
                    (KingdomTerrain.AllowsExpansion(point + UnityEngine.Vector2Int.down * 6) && point.y == Perimeter.Bounds.yMin)),
                _ => false
            };
        }

        public bool AcceptQuest(QuestKind kind)
        {
            if (kind == ActiveQuest || !CanOfferQuest(kind)) return false;
            progression.quest = kind;
            progression.progress = progression.secondary = 0;
            progression.questReward = QuestReward(QuestOptions.First(option => option.Kind == kind));
            LatestQuestReward = null;
            return true;
        }

        void CheckTutorial()
        {
            if (TutorialStep == 0 && HasCompleted("lumberyard") && HasCompleted("quarry"))
            {
                progression.tutorialStep = 1;
                AwardQuest("Establish Supplies", 100);
            }
            if (TutorialStep == 1 && HasCompleted("farm") && HasCompleted("mine"))
            {
                progression.tutorialStep = 2;
                AwardQuest("Diversify Production", 150);
            }
        }

        void RecordProduction(Resource resource, int amount)
        {
            switch (ActiveQuest, resource)
            {
                case (QuestKind.Wood or QuestKind.Supplies, Resource.Wood):
                case (QuestKind.Stone, Resource.Stone):
                case (QuestKind.Food or QuestKind.Processing, Resource.Food):
                case (QuestKind.Iron, Resource.Iron):
                    AdvanceQuest(amount);
                    break;
                case (QuestKind.Supplies, Resource.Stone):
                case (QuestKind.Processing, Resource.Iron):
                    AdvanceQuest(0, amount);
                    break;
            }
        }

        void RecordBuildingCompletion(PlacedBuilding building, int level)
        {
            if (level == 1 && building.Definition.copies == CopyRule.Production) CheckTutorial();
            if (ActiveQuest == QuestKind.Storehouse && level == 1 && building.Definition.id == "storehouse")
                AdvanceQuest(1);
            if (level <= 1) return;
            if (ActiveQuest == QuestKind.ProducerUpgrades && building.Definition.copies == CopyRule.Production)
                AdvanceQuest(1);
            if (ActiveQuest == QuestKind.Expansion) AdvanceQuest(0, 1);
        }

        void AdvanceQuest(int primary, int secondary = 0)
        {
            var option = QuestOptions.First(item => item.Kind == ActiveQuest);
            progression.progress = Math.Min(option.Target, progression.progress + primary);
            progression.secondary = Math.Min(option.SecondaryTarget, progression.secondary + secondary);
            if (progression.progress < option.Target || progression.secondary < option.SecondaryTarget) return;
            if (ActiveQuest == QuestKind.Storehouse) progression.storehouseQuestCompleted = true;
            AwardQuest(option.Title, ActiveQuestReward);
            progression.quest = QuestKind.None;
            progression.progress = progression.secondary = 0;
            progression.questReward = 0;
        }

        void AwardQuest(string title, long reward)
        {
            progression.xp += Math.Min(reward, long.MaxValue - progression.xp);
            LatestQuestReward = $"{title} completed · +{reward:N0} XP";
            UpdateEarnedPlayerLevel();
        }

        void UpdateEarnedPlayerLevel()
        {
            int level = 1 + (int)Math.Max(0, (Math.Sqrt(9 + 4 * (PlayerXp / 25d)) - 3) / 2);
            while (level > 1 && XpForLevel(level) > PlayerXp) level--;
            if (PlayerXp < long.MaxValue && XpForLevel(level + 1) <= PlayerXp) level++;
            earnedPlayerLevel = level;
        }

        internal void RestoreProgression(SettlementSnapshot save, int startingPlayerLevel)
        {
            if (save.version == 1)
            {
                SetPlayerLevel(save.playerLevel == 0 ? startingPlayerLevel : save.playerLevel);
                return;
            }
            var saved = save.progression;
            if (saved.xp < 0 || saved.tutorialStep < 0 || saved.tutorialStep > 2 ||
                saved.xp < XpForLevel(saved.tutorialStep + 1) || saved.progress < 0 || saved.secondary < 0)
                throw new InvalidDataException("Invalid progression in the save.");
            if (saved.quest != QuestKind.None)
            {
                var option = QuestOptions.FirstOrDefault(item => item.Kind == saved.quest);
                if (option.Kind == QuestKind.None || saved.tutorialStep != 2 || saved.questReward <= 0 ||
                    saved.progress > option.Target || saved.secondary > option.SecondaryTarget ||
                    (saved.progress == option.Target && saved.secondary == option.SecondaryTarget) ||
                    (saved.quest == QuestKind.Storehouse && saved.storehouseQuestCompleted))
                    throw new InvalidDataException("Invalid active quest in the save.");
            }
            progression = saved;
            UpdateEarnedPlayerLevel();
        }
    }
}
