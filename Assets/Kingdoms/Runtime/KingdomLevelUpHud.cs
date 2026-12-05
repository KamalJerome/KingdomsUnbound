using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Kingdoms
{
    public sealed partial class KingdomHud
    {
        const int LevelUpWidth = 684, UnlocksPerPage = 3, UnlockCardWidth = 180;
        readonly List<(string title, string detail, Texture2D art)> unlocks = new();
        readonly (RectTransform card, TextMeshProUGUI title, TextMeshProUGUI detail, RawImage art)[] unlockCards =
            new (RectTransform, TextMeshProUGUI, TextMeshProUGUI, RawImage)[UnlocksPerPage];
        RectTransform levelUpOverlay;
        TextMeshProUGUI levelUpTitle, levelUpSection, levelUpPages;
        Button previousUnlockPage, nextUnlockPage;
        (int player, int castle) levelUpBaseline;
        int unlockPage;

        public bool IsLevelUpOpen => levelUpOverlay && levelUpOverlay.gameObject.activeSelf;

        void BuildLevelUp(RectTransform root)
        {
            levelUpOverlay = Rect(root, "Level Up Overlay", UiCenter, Vector2.zero, Vector2.zero);
            levelUpOverlay.anchorMin = Vector2.zero;
            levelUpOverlay.anchorMax = Vector2.one;
            levelUpOverlay.offsetMin = levelUpOverlay.offsetMax = Vector2.zero;
            Fill(levelUpOverlay, new Color(0, 0, 0, .55f), true);

            var dialog = Panel(levelUpOverlay, "Level Up", UiCenter, Vector2.zero, new(LevelUpWidth, 451));
            Fill(Rect(dialog, "Level Up Banner", TopLeft, new(2, -2), new(LevelUpWidth - 4, 111)), Wine, false);
            Fill(Rect(dialog, "Banner Gold Rule", TopLeft, new(2, -113), new(LevelUpWidth - 4, 1)), Gold, false);
            ShowArt(ImageAt(dialog, "Kingdom Crown", 314, 10, 56, 43), game.Catalog.crownEmblem, 56, 43);
            levelUpTitle = Label(dialog, "", 33, 56, 53, LevelUpWidth - 112, 53, Cream, true, true);
            levelUpTitle.alignment = TextAlignmentOptions.Center;
            Button(dialog, "×", LevelUpWidth - 48, 9, 34, 29, DismissLevelUp).name = "Close Level Up";
            levelUpSection = Label(dialog, "", 20, 40, 119, LevelUpWidth - 80, 33, Gold, true, true);
            levelUpSection.alignment = TextAlignmentOptions.Center;

            for (int i = 0; i < unlockCards.Length; i++)
            {
                var card = Rect(dialog, "Unlock Card", TopLeft, new(0, -161), new(UnlockCardWidth, 195));
                Fill(card, Dark, false);
                Fill(Rect(card, "Preview Background", TopLeft, new(7, -7), new(166, 113)), Card, false);
                var art = ImageAt(card, "Unlock Art", 10, 9, 160, 109);
                var title = Label(card, "", 18, 5, 123, 170, 26, Cream, true, true);
                title.alignment = TextAlignmentOptions.Center;
                var detail = Label(card, "", 15, 10, 153, 160, 35, Muted);
                detail.alignment = TextAlignmentOptions.Top;
                unlockCards[i] = (card, title, detail, art);
            }
            previousUnlockPage = IconButton(dialog, game.Catalog.previousEmblem, 12, 237, 28, 42, 24, () => ShowUnlockPage(unlockPage - 1));
            previousUnlockPage.name = "Previous Unlocks";
            nextUnlockPage = IconButton(dialog, game.Catalog.nextEmblem, LevelUpWidth - 40, 237, 28, 42, 24, () => ShowUnlockPage(unlockPage + 1));
            nextUnlockPage.name = "Next Unlocks";
            levelUpPages = Label(dialog, "", 15, 0, 360, LevelUpWidth, 25, Muted, singleLine: true);
            levelUpPages.alignment = TextAlignmentOptions.Center;
            Button(dialog, "Continue", 256, 392, 172, 39, DismissLevelUp, true);
            levelUpOverlay.gameObject.SetActive(false);
        }

        void SetLevelUpBaseline((int player, int castle) levels)
        {
            levelUpBaseline = levels;
            levelUpOverlay.gameObject.SetActive(false);
        }

        void RefreshLevelUp(Settlement state)
        {
            var (player, castle) = (state.PlayerLevel, state.CastleLevel);
            if (player < levelUpBaseline.player || castle < levelUpBaseline.castle)
            {
                SetLevelUpBaseline((player, castle));
                return;
            }
            if ((player, castle) == levelUpBaseline || IsLevelUpOpen || IsResetPromptOpen || game.IsPreviewing || game.EditingDefenses)
                return;

            var previous = levelUpBaseline;
            levelUpBaseline = (player, castle);
            levelUpTitle.text = player > previous.player ? $"Player Level {player}" : $"Castle Level {castle}";
            levelUpSection.text = "New Unlocks";
            unlocks.Clear();

            var candidates = game.Catalog.buildings.Where(definition => definition.inCatalog &&
                definition.copies != CopyRule.Perimeter && string.IsNullOrEmpty(definition.buildUnavailableReason)).ToArray();
            foreach (var definition in candidates)
            {
                if (definition.requiredCastle <= castle && definition.requiredPlayer <= player &&
                    (definition.requiredCastle > previous.castle || definition.requiredPlayer > previous.player))
                    AddBuildingUnlock(definition, "Available in Build");
            }

            if (state.ConstructionSlots > Settlement.ConstructionSlotsAt(previous.player))
                unlocks.Add(("Construction Slots", $"{state.ConstructionSlots} total slots", game.Catalog.resourcesEmblem));
            if (previous.player < 3 && player >= 3)
                unlocks.Add(("Kingdom Quests", "Medium and hard quests", game.Catalog.researchEmblem));
            if (player == state.PlayerLevelCeiling && castle < state.Castle.Definition.MaxLevel &&
                (previous.player < player || previous.castle < castle))
                AddBuildingUnlock(state.Castle.Definition, $"Level {castle + 1} upgrade available", castle + 1);
            if (castle > previous.castle)
                unlocks.Add(("Castle Storage", $"{state.Castle.Definition.StorageAt(castle):N0} per resource", game.Catalog.economyEmblem));

            if (unlocks.Count == 0) ShowNextUnlocks(state, candidates);
            ShowUnlockPage(0);
            levelUpOverlay.SetAsLastSibling();
            levelUpOverlay.gameObject.SetActive(true);
            if (sound) sound.Unlock();
        }

        void ShowNextUnlocks(Settlement state, BuildingDefinition[] candidates)
        {
            int player = state.PlayerLevel, castle = state.CastleLevel;
            int ceiling = state.PlayerLevelCeiling;
            int castleLevel = castle < state.Castle.Definition.MaxLevel && player < ceiling ? ceiling : int.MaxValue;
            int slotLevel = state.NextConstructionSlotLevel ?? int.MaxValue;
            int questLevel = player < 3 ? 3 : int.MaxValue;
            var nextBuilding = candidates.Where(definition => definition.requiredCastle <= castle &&
                definition.requiredPlayer > player && definition.requiredPlayer <= ceiling)
                .OrderBy(definition => definition.requiredPlayer).FirstOrDefault();
            int buildingLevel = nextBuilding?.requiredPlayer ?? int.MaxValue;
            int nextLevel = Mathf.Min(castleLevel, slotLevel, questLevel, buildingLevel);
            if (nextLevel == int.MaxValue)
            {
                levelUpSection.text = $"{state.PlayerXp:N0} total XP";
                return;
            }

            levelUpSection.text = $"Next Unlocks · Player Level {nextLevel}";
            if (nextLevel == castleLevel)
                AddBuildingUnlock(state.Castle.Definition, $"Level {castle + 1} upgrade", castle + 1);
            if (nextLevel == slotLevel)
                unlocks.Add(("Construction Slots", $"{Settlement.ConstructionSlotsAt(slotLevel)} total slots", game.Catalog.resourcesEmblem));
            if (nextLevel == questLevel)
                unlocks.Add(("Kingdom Quests", "Medium and hard quests", game.Catalog.researchEmblem));
            if (nextLevel == buildingLevel)
                AddBuildingUnlock(nextBuilding, "Available in Build");
        }

        void AddBuildingUnlock(BuildingDefinition definition, string detail, int level = 1)
        {
            var previews = definition.heroPreviews;
            var art = previews.Length > 0 ? previews[Mathf.Min(definition.Tier(level), previews.Length) - 1] : null;
            unlocks.Add((definition.title, detail, art ? art : game.Catalog.crownEmblem));
        }

        void ShowUnlockPage(int page)
        {
            int pages = Mathf.Max(1, (unlocks.Count + UnlocksPerPage - 1) / UnlocksPerPage);
            unlockPage = Mathf.Clamp(page, 0, pages - 1);
            int start = unlockPage * UnlocksPerPage;
            int count = Mathf.Min(UnlocksPerPage, unlocks.Count - start);
            const int stride = UnlockCardWidth + 16;
            int offset = (LevelUpWidth - (count * stride - 16)) / 2;
            for (int i = 0; i < unlockCards.Length; i++)
            {
                var (card, title, detail, art) = unlockCards[i];
                card.gameObject.SetActive(i < count);
                if (i >= count) continue;
                card.anchoredPosition = new Vector2(offset + i * stride, card.anchoredPosition.y);
                var item = unlocks[start + i];
                title.text = item.title;
                detail.text = item.detail;
                ShowArt(art, item.art, 160, 109);
            }
            previousUnlockPage.gameObject.SetActive(pages > 1);
            nextUnlockPage.gameObject.SetActive(pages > 1);
            previousUnlockPage.interactable = unlockPage > 0;
            nextUnlockPage.interactable = unlockPage + 1 < pages;
            levelUpPages.text = pages > 1 ? $"{unlockPage + 1} / {pages}" : "";
        }

        void DismissLevelUp() => levelUpOverlay.gameObject.SetActive(false);
    }
}
