using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Kingdoms
{
    public sealed partial class KingdomHud : MonoBehaviour
    {
        [SerializeField] Canvas canvas;
        [SerializeField] GraphicRaycaster raycaster;
        [SerializeField] TMP_FontAsset headingFont, bodyFont;
        [SerializeField] string username = "Player";
        [SerializeField, Min(1)] int playerLevel = 1;
        static readonly Color Ink = new(.115f, .083f, .067f), Dark = new(.17f, .12f, .095f),
            Card = new(.255f, .177f, .137f), Wine = new(.35f, .09f, .115f), Gold = new(.77f, .58f, .31f),
            Cream = new(1f, .93f, .78f), Muted = new(.85f, .74f, .57f), Red = new(1f, .57f, .50f);
        static readonly Vector2 TopLeft = new(0, 1), TopCenter = new(.5f, 1), TopRight = new(1, 1),
            Bottom = new(.5f, 0), BottomRight = new(1, 0), RightMiddle = new(1, .5f), UiCenter = new(.5f, .5f);
        const int CenteredMenuWidth = 820, CenteredMenuHeight = 506, CenteredMenuBodyTop = 48, CenteredMenuPadding = 24;
        const int CenteredMenuContentWidth = CenteredMenuWidth - 2 * CenteredMenuPadding, CenteredMenuColumnGap = 12;
        const int CardWidth = 144, CardHeight = 238, CardGap = 8, DeckPadding = 10;
        const int CardResourceIconSize = 26;
        const int ResourceBarTop = 56, ResourceBarHeight = 50;
        const int TabWidth = 54, TabHeight = 48, TabGap = 5;
        const int InspectorWidth = 316, InspectorActionsTop = 155, InspectorActionHeight = 39;
        const int InspectorCostTop = InspectorActionsTop + InspectorActionHeight + 2;
        const int InspectorCostHeight = 26, InspectorHintHeight = 38;
        const int UpgradePreviewHeight = 126;
        const int BuildingInfoWidth = 322, InfoHeroWidth = 298, InfoHeroHeight = 196;
        const string ResourceNamePattern = "Iron Ore|Wood|Stone|Wheat|Iron|Food";
        static readonly Regex ResourceNames = new($@"\b(?:{ResourceNamePattern})\b",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        static readonly Regex DescriptionResources = new($@"\[({ResourceNamePattern})\]", RegexOptions.CultureInvariant);
        static readonly Regex ShortageResources = new($@"(?<= more )(?:{ResourceNamePattern})\b", RegexOptions.CultureInvariant);
        readonly List<RaycastResult> hits = new();

        KingdomGame game;
        KingdomAudio sound;
        RectTransform catalogPanel, catalogBody, inspector, previewBar, rowArea, tabs, buildingInfoPanel;
        readonly List<(TextMeshProUGUI total, TextMeshProUGUI capacity)> stockLabels = new();
        readonly List<(BuildingDefinition item, Button card, TextMeshProUGUI owned, TextMeshProUGUI warning,
            TextMeshProUGUI time, TextMeshProUGUI price)> catalogCards = new();
        TextMeshProUGUI placementStatus, previewTitle, selectedTitle, details, upgradeCost, actionHint;
        TextMeshProUGUI saveWarning, productionText, outputMaximum, reserveMaximum, pauseLabel;
        TextMeshProUGUI upgradePreviewText;
        RectTransform productionPanel, processorLimits, upgradeArtPanel;
        TMP_InputField outputLimit, reserveLimit;
        Button pauseProduction;
        TextMeshProUGUI buildingInfoTitle, tierCaption, infoDescription, infoBuildTime, infoProduction;
        RawImage appearanceArt, upgradeArt;
        UnityEngine.UI.Button previousTier, nextTier;
        BuildingDefinition appearanceItem;
        int appearanceTier;
        PointerEventData pointer;
        UnityEngine.UI.Button moveButton, upgradeButton;
        int category;
        bool catalogOpen, confirming;
        int inspectedSecond = -1;
        double nextProductionRefresh;
        public bool IsConfirming => confirming;
        public bool EditingLimits => (outputLimit && outputLimit.isFocused) || (reserveLimit && reserveLimit.isFocused);
        public int StartingPlayerLevel => Mathf.Max(1, playerLevel);
        RectTransform resetPrompt;
        public bool IsResetPromptOpen => resetPrompt && resetPrompt.gameObject.activeSelf;

        static readonly (string label, Func<KingdomCatalog, Texture2D> emblem, BuildingCategory[] types)[] Groups =
        {
            ("Resources", catalog => catalog.resourcesEmblem, new[] { BuildingCategory.Production, BuildingCategory.Processing }),
            ("Military", catalog => catalog.militaryEmblem, new[] { BuildingCategory.Military }),
            ("Civic", catalog => catalog.civicEmblem, new[] { BuildingCategory.Civic }),
            ("Engineering", catalog => catalog.engineeringEmblem, new[] { BuildingCategory.Engineering }),
            ("Research", catalog => catalog.researchEmblem, new[] { BuildingCategory.Research }),
            ("Defenses", catalog => catalog.defensesEmblem, new[] { BuildingCategory.Defense }),
            ("Economy", catalog => catalog.economyEmblem, new[] { BuildingCategory.Economy }),
            ("Decorations", catalog => catalog.DecorationsIcon, new[] { BuildingCategory.Decorations })
        };

        public void Configure(Canvas target, GraphicRaycaster graphics, TMP_FontAsset heading, TMP_FontAsset body)
        {
            canvas = target;
            raycaster = graphics;
            headingFont = heading;
            bodyFont = body;
        }

        public void Initialize(KingdomGame owner, (int player, int castle)? levelsBeforeCatchup = null)
        {
            game = owner;
            sound = GetComponent<KingdomAudio>();
            if (!sound && Application.isPlaying) sound = gameObject.AddComponent<KingdomAudio>();
            if (sound) sound.StartAmbience(game.Catalog.audioSettings);
            var root = (RectTransform)canvas.transform;
            var identity = BuildPlayerBanner(root);
            BuildResources(root);
            BuildConstructionPanel(root);

            BuildToolbar(root);
            BuildProgressionControls(identity);
            SetLevelUpBaseline(levelsBeforeCatchup ?? (game.State.PlayerLevel, game.State.CastleLevel));

            int deckHeight = CardHeight + DeckPadding * 2;
            catalogPanel = Rect(root, "Build Catalog", Bottom, new(0, 119), new(0, deckHeight));
            catalogBody = Panel(catalogPanel, "Card Strip", TopCenter, Vector2.zero, new(DeckPadding * 2, deckHeight));
            tabs = Rect(catalogPanel, "Categories", TopCenter, new(0, TabHeight + 4),
                new(Groups.Length * TabWidth + (Groups.Length - 1) * TabGap, TabHeight));
            rowArea = Rect(catalogBody, "Building Cards", TopLeft, new(DeckPadding, -DeckPadding), new(0, CardHeight));

            inspector = Panel(root, "Building Inspector", TopRight, new(-24 - ConstructionSidebarSpace, -110), new(InspectorWidth, 229));
            selectedTitle = Ribbon(inspector, "", InspectorWidth);
            selectedTitle.rectTransform.sizeDelta = new Vector2(InspectorWidth - 66, 40);
            selectedTitle.textWrappingMode = TextWrappingModes.NoWrap;
            selectedTitle.overflowMode = TextOverflowModes.Ellipsis;
            Button(inspector, "×", InspectorWidth - 46, 7, 34, 29, () => game.Select(null)).name = "Close Inspector";
            details = Label(inspector, "", 20, 16, 54, 284, 94, Cream);
            details.alignment = TextAlignmentOptions.TopLeft;
            details.enableAutoSizing = true;
            details.fontSizeMin = 16;
            details.fontSizeMax = 20;
            details.spriteAsset = game.Catalog.resourceSprites;
            moveButton = Button(inspector, "Move", 16, InspectorActionsTop, 98, InspectorActionHeight, game.BeginMove);
            upgradeButton = Button(inspector, "Upgrade", 122, InspectorActionsTop, 178, InspectorActionHeight, BeginConfirm, true);
            upgradeCost = Label(inspector, "", 16, 122, InspectorCostTop, 178, InspectorCostHeight, Cream);
            upgradeCost.name = "Upgrade Cost";
            upgradeCost.spriteAsset = game.Catalog.resourceSprites;
            upgradeCost.alignment = TextAlignmentOptions.Center;
            upgradeCost.enableAutoSizing = true;
            upgradeCost.fontSizeMin = 12;
            upgradeCost.fontSizeMax = 16;
            actionHint = Label(inspector, "", 15, 122, InspectorCostTop + InspectorCostHeight, 178, InspectorHintHeight, Muted);
            actionHint.spriteAsset = game.Catalog.resourceSprites;
            actionHint.alignment = TextAlignmentOptions.Top;
            upgradeArtPanel = Rect(inspector, "Upgrade Appearance", TopLeft, Vector2.zero, new(284, UpgradePreviewHeight));
            Fill(upgradeArtPanel, Dark, false);
            upgradeArt = ImageAt(upgradeArtPanel, "Next Appearance", 8, 4, 268, 98);
            upgradePreviewText = Label(upgradeArtPanel, "", 15, 4, 101, 276, 21, Muted, singleLine: true);
            upgradePreviewText.alignment = TextAlignmentOptions.Center;
            BuildProductionPanel();

            BuildBuildingInfoPanel(root);
            BuildSelectionRing(root);

            previewBar = Panel(root, "Placement Controls", Bottom, new(0, 123), new(454, 84));
            previewTitle = Label(previewBar, "", 19, 12, 5, 252, 47, Cream, true);
            Button(previewBar, "Rotate [R]", 266, 9, 100, 39, () => game.Rotate(1));
            Button(previewBar, "Cancel", 373, 9, 70, 39, game.CancelPreview);
            placementStatus = Label(previewBar, "", 16, 12, 50, 430, 28, Cream);
            placementStatus.spriteAsset = game.Catalog.resourceSprites;
            placementStatus.gameObject.name = "Placement Feedback";
            if (Debug.isDebugBuild) BuildResetControls(root, identity);
            if (game.State.TutorialStep < 2) auxiliaryMenu = "Quests";
            Refresh();
        }

        internal void PlayPlacement() { if (sound) sound.Place(); }
        internal void PlayWorkComplete() { if (sound) sound.CompleteWork(); }

        void BuildResetControls(RectTransform root, RectTransform identity)
        {
            resetPrompt = Rect(root, "Reset Save Confirmation", TopLeft, Vector2.zero, Vector2.zero);
            resetPrompt.anchorMin = Vector2.zero;
            resetPrompt.anchorMax = Vector2.one;
            resetPrompt.offsetMin = resetPrompt.offsetMax = Vector2.zero;
            Fill(resetPrompt, new Color(0, 0, 0, .22f), true);
            var dialog = Panel(resetPrompt, "Reset Save Dialog", TopLeft,
                new(24, -(PlayerBannerTop + ResetButtonTop + ResetButtonHeight + 3)), new(PlayerBannerWidth, 171));
            Ribbon(dialog, "Reset local save?", 322);
            var message = Label(dialog, "", 17, 16, 53, 290, 58, Cream);
            Button(dialog, "Cancel", 16, 121, 108, 35, () => resetPrompt.gameObject.SetActive(false));
            Button(dialog, "Reset to starter", 132, 121, 174, 35, () =>
            {
                if (game.ResetLocalSave()) resetPrompt.gameObject.SetActive(false);
                else message.text = "The save could not be reset. Try again or cancel.";
            }, true);
            resetPrompt.gameObject.SetActive(false);
            Button(identity, "Dev · Reset local save", 0, ResetButtonTop, 204, ResetButtonHeight, () =>
            {
                message.text = "Replace this local kingdom with the starter setup?";
                resetPrompt.gameObject.SetActive(true);
            });
        }

        internal void ResetPanels()
        {
            SetLevelUpBaseline((game.State.PlayerLevel, game.State.CastleLevel));
            viewedQuest = QuestKind.None;
            lastTutorialStep = -1;
            auxiliaryMenu = "Quests";
            catalogOpen = false;
            appearanceItem = null;
            confirming = false;
            category = 0;
            inspectedSecond = -1;
            nextProductionRefresh = 0;
            ShowSaveWarning(false);
            Refresh();
        }

        void Update()
        {
            if (game == null) return;
            RefreshLevelUp(game.State);
            AnimatePublicOrder();
            UpdateNavigationTooltip();
            if (game.IsPreviewing)
            {
                var size = game.PreviewSize;
                previewTitle.text = $"{(game.Moving ? "Move" : "Build")} {game.PreviewTitle}  {size.x}×{size.y}";
            }
            var selected = game.Selected;
            double? ready = selected == null ? null : selected.PendingLevel > 0 ? selected.ReadyAt :
                game.State.DefenseJobFor(selected)?.ReadyAt;
            if (ready.HasValue)
            {
                int remaining = Mathf.Max(0, Mathf.CeilToInt((float)(ready.Value - game.Now)));
                if (remaining != inspectedSecond) { inspectedSecond = remaining; RefreshInspector(); }
            }
            if (productionPanel.gameObject.activeInHierarchy && game.Now >= nextProductionRefresh)
            {
                nextProductionRefresh = game.Now + .25;
                RefreshProductionStatus(game.Selected);
            }
        }

        public bool Covers(Vector2 position)
        {
            if (!raycaster || !EventSystem.current) return false;
            hits.Clear();
            pointer ??= new PointerEventData(EventSystem.current);
            pointer.position = position;
            raycaster.Raycast(pointer, hits);
            return hits.Count > 0;
        }

        public void EnterPreview()
        {
            auxiliaryMenu = null;
            catalogOpen = false;
            appearanceItem = null;
            confirming = false;
            Refresh();
        }

        void ToggleCatalog()
        {
            if (game.IsPreviewing) game.CancelPreview();
            if (game.EditingDefenses) game.ExitDefenseMode();
            auxiliaryMenu = null;
            catalogOpen = !catalogOpen;
            appearanceItem = null;
            confirming = false;
            Refresh();
        }

        public void ClosePanel()
        {
            if (IsLevelUpOpen)
            {
                DismissLevelUp();
                return;
            }
            if (IsResetPromptOpen)
            {
                resetPrompt.gameObject.SetActive(false);
                return;
            }
            if (appearanceItem != null) CloseBuildingInfo();
            else if (auxiliaryMenu != null) { auxiliaryMenu = null; Refresh(); }
            else if (confirming) { confirming = false; Refresh(); }
            else if (catalogOpen) { catalogOpen = false; Refresh(); }
            else game.Select(null);
        }

        public void SelectionChanged()
        {
            auxiliaryMenu = null;
            confirming = false;
            appearanceItem = null;
            Refresh();
        }

        public void Refresh()
        {
            if (game == null) return;
            RefreshToolbar();
            catalogPanel.gameObject.SetActive(catalogOpen);
            RefreshSidePanels();
            previewBar.gameObject.SetActive(game.IsPreviewing);
            if (catalogOpen) RefreshCatalog();
            RefreshEconomy();
            RefreshStatus();
        }

        public void RefreshStatus()
        {
            if (!placementStatus || game == null || !game.IsPreviewing) return;
            placementStatus.text = FormatStatus(game.Status);
            placementStatus.color = game.StatusError ? Red : Cream;
        }

        void BuildResources(RectTransform root)
        {
            const int cellWidth = 110;
            int width = cellWidth * ResourcesList.All.Count;
            BuildPublicOrderMeter(root);
            var resources = Panel(root, "Resources", TopCenter, new(0, -ResourceBarTop), new(width, ResourceBarHeight));
            foreach (var resource in ResourcesList.All)
            {
                int x = cellWidth * (int)resource;
                string name = resource.Name();
                if (x != 0) Fill(Rect(resources, "Stockpile Divider", TopLeft, new(x, -9), new(1, 32)), Gold, false);
                ShowArt(ImageAt(resources, name + " Icon", x + 8, 7, 36, 36), game.Catalog.Icon(resource), 36, 36);
                var total = Label(resources, "", 19, x + 47, 4, 59, 24, Cream, true, true);
                var capacity = Label(resources, "", 13, x + 47, 27, 59, 17, Muted, false, true);
                total.name = name + " Total";
                capacity.name = name + " Capacity";
                stockLabels.Add((total, capacity));
            }
            var warning = Panel(root, "Save Warning", TopCenter, new(0, -(ResourceBarTop + ResourceBarHeight + 7)), new(310, 31));
            saveWarning = Label(warning, "Could not save kingdom progress.", 15, 8, 2, 294, 27, Red);
            saveWarning.alignment = TextAlignmentOptions.Center;
            ShowSaveWarning(false);
        }

        public void ShowSaveWarning(bool visible) => saveWarning.transform.parent.gameObject.SetActive(visible);

        public void RefreshEconomy()
        {
            RefreshConstructionJobs();
            RefreshDefenseHud();
            RefreshProgressionHud();
            var stock = game.State.Stock;
            string capacity = $"/ {game.State.ResourceCapacity:N0}";
            foreach (var resource in ResourcesList.All)
            {
                var labels = stockLabels[(int)resource];
                labels.total.text = stock[resource].ToString("N0");
                labels.capacity.text = capacity;
            }
            if (catalogOpen) RefreshCatalogAvailability();
            if (appearanceItem != null) RefreshInfoBuildTime();
            RefreshInspector();
        }

        void RefreshCatalogAvailability()
        {
            foreach (var entry in catalogCards)
            {
                var item = entry.item;
                if (item.id == MoatPlan.Id)
                {
                    var quote = game.State.QuoteMoat();
                    entry.owned.text = game.State.HasMoat ? "1/1 owned" : "0/1 owned";
                    entry.time.text = quote.MoatTiles > 0 ? BuildTimeText(quote.Seconds) : "";
                    entry.price.text = quote.MoatTiles > 0 ? CostText(quote.Cost) : "";
                    entry.warning.text = FormatStatus(quote.Problem);
                    continue;
                }
                int owned = game.State.Count(item);
                if (item.copies == CopyRule.Perimeter)
                {
                    if (item.id == "wall_segment")
                        owned += game.State.Buildings.Count(placed => placed.Definition.id == "wall_end");
                    entry.owned.text = $"{owned} built";
                    int level = game.State.DefenseLevel(Settlement.DefenseGroup(item.id));
                    entry.warning.text = $"Level {level}";
                    entry.time.text = BuildTimeText(BuildSeconds(item));
                    entry.card.interactable = true;
                    continue;
                }
                entry.owned.text = item.copies == CopyRule.Land ? $"{owned:N0} owned" : $"{owned}/{item.Cap(game.State.CastleLevel)} owned";
                string reason = game.State.BuildBlock(item);
                if (reason == null && !game.State.Grid.HasSpace(item.Size(0)) && !game.State.Grid.HasSpace(item.Size(1)))
                    reason = "No space available";
                entry.warning.text = FormatStatus(reason);
                entry.card.interactable = reason == null;
            }
        }

        void RefreshCatalog()
        {
            catalogCards.Clear();
            Clear(tabs);
            Clear(rowArea);
            for (int i = 0; i < Groups.Length; i++)
            {
                int index = i;
                var group = Groups[i];
                bool active = i == category;
                var tab = Button(tabs, null, i * (TabWidth + TabGap), 0, TabWidth, TabHeight, () =>
                {
                    if (index == category) return;
                    category = index;
                    CloseBuildingInfo();
                    RefreshCatalog();
                }, active);
                tab.name = group.label;
                var icon = ImageAt(tab.transform, group.label + " Emblem", 7, 3, 40, 40);
                ShowArt(icon, group.emblem(game.Catalog), 40, 40);
                icon.color = active ? Cream : Gold;
                if (active)
                    Fill(Rect(tab.transform, "Active Tab Rule", TopLeft, new(0, 2 - TabHeight), new(TabWidth, 2)), Gold, false);
            }

            var current = Groups[category];
            var items = game.Catalog.buildings.Where(definition => definition.inCatalog &&
                Array.IndexOf(current.types, definition.category) >= 0);
            if (current.types.Length == 1 && current.types[0] == BuildingCategory.Defense)
                items = items.OrderBy(definition => definition.id switch { "wall_segment" => 0, "corner_tower" => 1, "gate" => 2, _ => 3 });
            int count = 0;
            foreach (var definition in items) AddCatalogCard(definition, count++);

            int cardsWidth = count == 0 ? 320 : count * CardWidth + (count - 1) * CardGap;
            int contentHeight = count == 0 ? 42 : CardHeight;
            if (count == 0)
            {
                var empty = Label(rowArea, $"No {current.label.ToLowerInvariant()} buildings yet.", 17, 0, 0, cardsWidth,
                    contentHeight, Muted, false, true);
                empty.alignment = TextAlignmentOptions.Center;
            }
            rowArea.sizeDelta = new Vector2(cardsWidth, contentHeight);
            catalogBody.sizeDelta = rowArea.sizeDelta + new Vector2(DeckPadding * 2, DeckPadding * 2);
            var inset = (RectTransform)catalogBody.Find("Dark Inset");
            inset.sizeDelta = catalogBody.sizeDelta - new Vector2(4, 4);
            RefreshCatalogAvailability();
        }

        void AddCatalogCard(BuildingDefinition item, int index)
        {
            bool perimeter = item.copies == CopyRule.Perimeter;
            var card = Button(rowArea, null, index * (CardWidth + CardGap), 0, CardWidth, CardHeight, () =>
            {
                if (perimeter) OpenDefenseGroup(Settlement.DefenseGroup(item.id));
                else game.BeginBuild(item);
            });
            string title = CatalogTitle(item);
            card.name = title + " Card";
            var colors = card.colors;
            colors.normalColor = colors.selectedColor = colors.disabledColor = Dark;
            colors.highlightedColor = colors.pressedColor = Card;
            card.colors = colors;

            var rect = (RectTransform)card.transform;
            Fill(Rect(rect, "Hero Background", TopLeft, new(7, -7), new(130, 102)), Card, false);
            var hero = ImageAt(rect, "Tier 1 Hero", 7, 7, 130, 102);
            ShowArt(hero, item.heroPreviews.Length > 0 ? item.heroPreviews[0] : null, 130, 102);
            var info = IconButton(rect, game.Catalog.infoEmblem, 108, 11, 25, 25, 22, () => ShowBuildingInfo(item), true);
            info.name = "Building Info Button";

            var name = Label(rect, title, 17, 7, 110, 130, 24, Cream, true, true);
            name.alignment = TextAlignmentOptions.Center;
            var cost = item.construction.cost;
            TextMeshProUGUI price = null;
            if (item.id == MoatPlan.Id)
            {
                price = Label(rect, "", 15, 7, 132, 130, 26, Muted, false, true);
                price.spriteAsset = game.Catalog.resourceSprites;
                price.alignment = TextAlignmentOptions.Center;
            }
            var usedResources = ResourcesList.All.Where(resource => cost[resource] > 0).ToArray();
            if (!perimeter && usedResources.Length <= 2)
            {
                for (int i = 0; i < usedResources.Length; i++)
                {
                    var resource = usedResources[i];
                    AddCardCost(rect, resource.Name(), game.Catalog.Icon(resource), cost[resource], 12 + 64 * i, Muted);
                }
                if (usedResources.Length == 0) Label(rect, "Free", 15, 12, 135, 112, 23, Muted);
            }
            bool detailedCost = !perimeter && usedResources.Length > 2;
            if (detailedCost)
            {
                var amounts = usedResources.Select(resource => $"{resource.Name()} {cost[resource]}").ToArray();
                var costs = string.Join("  ", amounts.Take(3)) + "\n" + string.Join("  ", amounts.Skip(3));
                var costLabel = Label(rect, WithResourceIcons(costs), 13, 7, 130, 130, 36, Muted);
                costLabel.spriteAsset = game.Catalog.resourceSprites;
                costLabel.alignment = TextAlignmentOptions.Center;
            }
            var buildTime = Label(rect, BuildTimeText(item.construction.seconds), 15, 7, 170, 130, 22, Cream, false, true);
            buildTime.name = "Build Time";
            buildTime.alignment = TextAlignmentOptions.Center;
            var count = Label(rect, "", 14, 7, 195, 130, 20, Muted, false, true);
            count.alignment = TextAlignmentOptions.Center;
            var blocked = Label(rect, "", 13, 7, 216, 130, 16, Red, false, true);
            blocked.spriteAsset = game.Catalog.resourceSprites;
            blocked.alignment = TextAlignmentOptions.Center;
            blocked.enableAutoSizing = true;
            blocked.fontSizeMin = 10;
            blocked.fontSizeMax = 13;
            blocked.overflowMode = TextOverflowModes.Ellipsis;
            catalogCards.Add((item, card, count, blocked, buildTime, price));
        }

        static string BuildTimeText(float seconds) => seconds > 0 ? $"Build time · {seconds:0.##}s" : "Build time · Instant";

        float BuildSeconds(BuildingDefinition definition) => definition.copies == CopyRule.Perimeter
            ? game.State.DefenseBuildWork(definition, game.State.DefenseLevel(Settlement.DefenseGroup(definition.id))).seconds
            : definition.construction.seconds;

        void AddCardCost(RectTransform card, string resource, Texture2D icon, int cost, int x, Color color)
        {
            ShowArt(ImageAt(card, resource + " Cost Icon", x, 133, CardResourceIconSize, CardResourceIconSize),
                icon, CardResourceIconSize, CardResourceIconSize);
            var label = Label(card, cost.ToString(), 15, x + CardResourceIconSize + 4, 135, 32, 23, color, false, true);
            label.name = resource + " Cost";
        }

        void BuildBuildingInfoPanel(RectTransform root)
        {
            buildingInfoPanel = Panel(root, "Building Info", RightMiddle, new(-24 - ConstructionSidebarSpace, 55), new(BuildingInfoWidth, 420));
            buildingInfoTitle = Ribbon(buildingInfoPanel, "", BuildingInfoWidth);
            buildingInfoTitle.name = "Building Name";
            buildingInfoTitle.rectTransform.sizeDelta = new Vector2(BuildingInfoWidth - 64, 40);
            buildingInfoTitle.textWrappingMode = TextWrappingModes.NoWrap;
            buildingInfoTitle.overflowMode = TextOverflowModes.Ellipsis;
            var close = Button(buildingInfoPanel, "×", 278, 8, 31, 29, CloseBuildingInfo);
            close.name = "Close Building Info";
            Fill(Rect(buildingInfoPanel, "Hero Background", TopLeft, new(12, -54), new(InfoHeroWidth, InfoHeroHeight)), Card, false);
            appearanceArt = ImageAt(buildingInfoPanel, "Tier Hero Preview", 12, 54, InfoHeroWidth, InfoHeroHeight);
            previousTier = IconButton(buildingInfoPanel, game.Catalog.previousEmblem, 12, 258, 44, 32, 24, () => ChangeAppearance(-1));
            previousTier.name = "Previous Tier";
            nextTier = IconButton(buildingInfoPanel, game.Catalog.nextEmblem, 266, 258, 44, 32, 24, () => ChangeAppearance(1));
            nextTier.name = "Next Tier";
            tierCaption = Label(buildingInfoPanel, "", 17, 62, 258, 198, 32, Gold, false, true);
            tierCaption.name = "Tier Caption";
            tierCaption.alignment = TextAlignmentOptions.Center;

            infoDescription = InfoLabel("Description", 17, Cream);
            infoBuildTime = InfoLabel("Build Time", 17, Gold);
            infoProduction = InfoLabel("Production Rates", 17, Cream);

            TextMeshProUGUI InfoLabel(string name, int fontSize, Color color)
            {
                var label = Label(buildingInfoPanel, "", fontSize, 14, 0, BuildingInfoWidth - 28, 24, color);
                label.name = name;
                label.alignment = TextAlignmentOptions.TopLeft;
                label.spriteAsset = game.Catalog.resourceSprites;
                return label;
            }
        }

        void ShowBuildingInfo(BuildingDefinition definition, int tier = 1)
        {
            appearanceItem = definition;
            appearanceTier = Mathf.Clamp(tier - 1, 0, Mathf.Max(0, definition.heroPreviews.Length - 1));
            confirming = false;
            RefreshSidePanels();
            RefreshBuildingInfo();
        }

        void ChangeAppearance(int step)
        {
            int count = appearanceItem?.heroPreviews.Length ?? 0;
            if (count < 2) return;
            appearanceTier = (appearanceTier + step + count) % count;
            RefreshBuildingInfo();
        }

        void RefreshBuildingInfo()
        {
            var item = appearanceItem;
            int count = item.heroPreviews.Length;
            buildingInfoTitle.text = item.title;
            var hero = count > 0 ? item.heroPreviews[appearanceTier] : null;
            ShowArt(appearanceArt, hero, InfoHeroWidth, InfoHeroHeight);
            tierCaption.text = count > 1 ? $"Tier {appearanceTier + 1} / {count}" : hero ? "" : "Preview unavailable";
            previousTier.gameObject.SetActive(count > 1);
            nextTier.gameObject.SetActive(count > 1);

            infoDescription.text = FormatDescription(item.description);
            RefreshInfoBuildTime();
            infoProduction.text = "No resource production";
            if (item.production.Enabled)
            {
                int first = item.appearanceStarts.Length > appearanceTier ? item.appearanceStarts[appearanceTier] : 1;
                int last = item.appearanceStarts.Length > appearanceTier + 1 ? item.appearanceStarts[appearanceTier + 1] - 1 : item.MaxLevel;
                string levels = first == last ? $"Level {first}" : $"Levels {first}–{last}";
                infoProduction.text = $"<color=#DCC094>Production · {levels}</color>\n{WithResourceIcons(ProductionRate(item.production, first, last))}";
            }

            float y = tierCaption.text.Length > 0 ? 302 : 262;
            foreach (var label in new[] { infoDescription, infoBuildTime, infoProduction })
            {
                var rect = label.rectTransform;
                float height = Mathf.Ceil(label.GetPreferredValues(label.text, rect.sizeDelta.x, 0).y);
                rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, -y);
                rect.sizeDelta = new Vector2(rect.sizeDelta.x, height);
                y += height + 12;
            }
            buildingInfoPanel.sizeDelta = new Vector2(BuildingInfoWidth, y + 2);
            ((RectTransform)buildingInfoPanel.Find("Dark Inset")).sizeDelta = buildingInfoPanel.sizeDelta - new Vector2(4, 4);
            float panelHeight = buildingInfoPanel.sizeDelta.y;
            float canvasHeight = ((RectTransform)canvas.transform).rect.height;
            float topMargin = (canvasHeight - panelHeight) * .5f - 24;
            float middle = 55 + (panelHeight - 330) * .5f;
            if (catalogOpen)
                middle = Mathf.Max(middle, catalogPanel.anchoredPosition.y + catalogPanel.rect.height + 10 + (panelHeight - canvasHeight) * .5f);
            buildingInfoPanel.anchoredPosition = new Vector2(-24 - ConstructionSidebarSpace,
                Mathf.Min(middle, topMargin));
        }

        void RefreshInfoBuildTime()
        {
            var item = appearanceItem;
            if (item.id == MoatPlan.Id)
            {
                var layout = game.State.Moat;
                if (layout == null) MoatPlan.TryCreate(game.State.Perimeter, out layout);
                infoBuildTime.text = layout == null ? "Build time · Varies by perimeter" :
                    BuildTimeText(item.construction.seconds * layout.Cells.Count);
                return;
            }
            infoBuildTime.text = BuildTimeText(BuildSeconds(item)) + (item.id is "wall_segment" or "corner_tower" ? " per piece" : "");
        }

        void CloseBuildingInfo()
        {
            appearanceItem = null;
            RefreshSidePanels();
            RefreshInspector();
        }

        static string CatalogTitle(BuildingDefinition item) => item.id switch
        {
            "wall_segment" => "Walls",
            "corner_tower" => "Towers",
            "gate" => "Gates",
            _ => item.title
        };

        void RefreshSidePanels()
        {
            bool showingInfo = appearanceItem != null;
            buildingInfoPanel.gameObject.SetActive(showingInfo);
            inspector.gameObject.SetActive(!showingInfo && auxiliaryMenu == null && game.Selected != null && !game.IsPreviewing);
        }

        Button IconButton(Transform parent, Texture2D emblem, int x, int y, int width, int height, int size,
            Action click, bool primary = false)
        {
            var button = Button(parent, null, x, y, width, height, click, primary);
            var icon = ImageAt(button.transform, "Button Icon", (width - size) / 2, (height - size) / 2, size, size);
            ShowArt(icon, emblem, size, size);
            icon.color = Cream;
            return button;
        }

        static RawImage ImageAt(Transform parent, string name, int x, int y, int width, int height)
        {
            var rect = Rect(parent, name, TopLeft, new(x + width * .5f, -y - height * .5f), new(width, height));
            rect.pivot = new Vector2(.5f, .5f);
            var image = rect.gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            return image;
        }

        static void ShowArt(RawImage image, Texture2D texture, int width, int height)
        {
            image.texture = texture;
            image.enabled = texture != null;
            if (!texture) return;
            float scale = Mathf.Min((float)width / texture.width, (float)height / texture.height);
            image.rectTransform.sizeDelta = new Vector2(texture.width * scale, texture.height * scale);
        }

        void BuildProductionPanel()
        {
            productionPanel = Rect(inspector, "Production", TopLeft, Vector2.zero, new(InspectorWidth, 197));
            Fill(Rect(productionPanel, "Production Rule", TopLeft, new(16, 0), new(284, 1)), Gold, false);
            productionText = Label(productionPanel, "", 17, 16, 5, 284, 54, Cream);
            productionText.spriteAsset = game.Catalog.resourceSprites;
            pauseProduction = Button(productionPanel, "Pause production", 16, 58, 284, 30, game.ToggleProduction);
            pauseLabel = pauseProduction.GetComponentInChildren<TextMeshProUGUI>();
            processorLimits = Rect(productionPanel, "Processor Limits", TopLeft, new(0, -93), new(316, 97));
            Label(processorLimits, "Production limit", 16, 16, 0, 160, 22, Cream, true);
            outputMaximum = Label(processorLimits, "", 13, 16, 21, 180, 20, Muted);
            outputLimit = LimitField("Production Limit", 2, true);
            Label(processorLimits, "Reserve limit", 16, 16, 48, 160, 22, Cream, true);
            reserveMaximum = Label(processorLimits, "", 13, 16, 69, 180, 20, Muted);
            reserveLimit = LimitField("Reserve Limit", 50, false);
            productionPanel.gameObject.SetActive(false);
        }

        TMP_InputField LimitField(string name, int y, bool output)
        {
            var rect = Rect(processorLimits, name, TopLeft, new(202, -y), new(98, 34));
            var field = rect.gameObject.AddComponent<TMP_InputField>();
            field.targetGraphic = Fill(rect, Card, true);
            var viewport = Rect(rect, "Text Viewport", TopLeft, new(5, -2), new(88, 30));
            viewport.gameObject.AddComponent<RectMask2D>();
            field.textViewport = viewport;
            field.textComponent = Label(viewport, "", 18, 0, 0, 88, 30, Cream, false, true);
            field.textComponent.alignment = TextAlignmentOptions.Center;
            field.contentType = TMP_InputField.ContentType.IntegerNumber;
            field.characterLimit = 9;
            PlacedBuilding editing = null;
            field.onSelect.AddListener(_ => editing = game.Selected);
            field.onEndEdit.AddListener(value =>
            {
                if (editing != null && !field.wasCanceled && int.TryParse(value, out int limit))
                    game.SetProcessorLimits(editing, output ? limit : editing.OutputLimit,
                        output ? editing.ReserveLimit : limit);
                if (editing == game.Selected && editing != null)
                    field.SetTextWithoutNotify((output ? editing.OutputLimit : editing.ReserveLimit).ToString());
                editing = null;
            });
            return field;
        }

        void RefreshProductionPanel(PlacedBuilding item, int summaryHeight)
        {
            var production = item.Definition.production;
            bool visible = production.Enabled && !confirming;
            productionPanel.gameObject.SetActive(visible);
            processorLimits.gameObject.SetActive(visible && production.IsProcessor);
            inspector.anchoredPosition = new Vector2(-24 - ConstructionSidebarSpace, visible ? -91 : -110);
            productionPanel.anchoredPosition = new Vector2(0, -summaryHeight);
            int productionHeight = !visible ? 0 : production.IsProcessor ? 197 : 96;
            inspector.sizeDelta = new Vector2(InspectorWidth, summaryHeight + productionHeight);
            ((RectTransform)inspector.Find("Dark Inset")).sizeDelta = inspector.sizeDelta - new Vector2(4, 4);
            if (!visible) return;

            RefreshProductionStatus(item);
            pauseLabel.text = item.ProductionPaused ? "Resume production" : "Pause production";
            pauseProduction.interactable = item.PendingLevel == 0;
            if (!production.IsProcessor) return;
            outputMaximum.text = $"Output stock · Max {production.MaxOutputLimit(item.Level)}";
            reserveMaximum.text = $"Input kept · Max {production.MaxReserveLimit(item.Level)}";
            outputLimit.interactable = reserveLimit.interactable = item.PendingLevel == 0;
            if (!outputLimit.isFocused) outputLimit.SetTextWithoutNotify(item.OutputLimit.ToString());
            if (!reserveLimit.isFocused) reserveLimit.SetTextWithoutNotify(item.ReserveLimit.ToString());
        }

        void RefreshProductionStatus(PlacedBuilding item)
        {
            if (item == null) return;
            var production = item.Definition.production;
            string status = game.State.ProductionBlock(item) ??
                $"Next batch in {Math.Max(0, Math.Ceiling((production.cycleSeconds - item.ProductionProgress) / game.State.ProductionSpeed)):0}s";
            productionText.text = $"{WithResourceIcons(ProductionRate(production, item.Level, item.Level))}\n{status}";
        }

        static string ProductionRate(Production production, int firstLevel, int lastLevel)
        {
            int first = production.YieldAt(firstLevel), last = production.YieldAt(lastLevel);
            string yield = first == last ? first.ToString() : $"{first}–{last}";
            string batch = $"{yield} {production.output.Name()}";
            if (production.IsProcessor) batch = $"{production.inputAmount} {production.input.Name()} → {batch}";
            return $"{batch} / {production.cycleSeconds}s";
        }

        static string UpgradeEffect(PlacedBuilding item, int next)
        {
            var definition = item.Definition;
            if (definition.storagePerResource > 0)
                return $"\nStorage {definition.StorageAt(item.Level):N0} → {definition.StorageAt(next):N0} per resource";
            if (!definition.production.Enabled) return "";
            return $"\nYield {definition.production.YieldAt(item.Level)} → {definition.production.YieldAt(next)} per batch";
        }

        void RefreshInspector()
        {
            var item = game.Selected;
            if (item == null) return;
            var definition = item.Definition;
            bool perimeter = definition.copies == CopyRule.Perimeter;
            int tier = definition.Tier(item.Level);
            string problem = game.State.UpgradeBlock(item);
            selectedTitle.text = definition.title;
            moveButton.interactable = !confirming && (definition.id == "gate"
                ? game.State.ExpansionBlock() == null : game.State.MoveBlock(item) == null);
            RefreshSelectionRing(item);
            var action = upgradeButton.GetComponentInChildren<TextMeshProUGUI>();
            upgradeButton.interactable = problem == null;
            action.text = confirming ? "Confirm upgrade" : problem == "Max level." ? "Max level" : "Upgrade";
            upgradeButton.gameObject.SetActive(!perimeter && definition.MaxLevel > 1);
            bool canShowCost = !perimeter && item.PendingLevel == 0 && item.Level < definition.MaxLevel;
            upgradeCost.text = canShowCost ? CostText(definition.upgrades[item.Level - 1].cost) : "";
            string hint = canShowCost ? problem ?? (confirming ? "Esc to go back" : null) : null;
            actionHint.text = FormatStatus(hint);
            int summaryHeight = (canShowCost ? InspectorCostTop + InspectorCostHeight : InspectorCostTop) + 8;
            if (hint != null) summaryHeight += InspectorHintHeight;
            bool showPreview = confirming && canShowCost && definition.heroPreviews.Length > 0;
            upgradeArtPanel.gameObject.SetActive(showPreview);
            if (showPreview)
            {
                int next = item.Level + 1;
                int previewIndex = Mathf.Min(definition.Tier(next), definition.heroPreviews.Length) - 1;
                ShowArt(upgradeArt, definition.heroPreviews[previewIndex], 268, 98);
                upgradePreviewText.text = $"Level {next} appearance";
                upgradeArtPanel.anchoredPosition = new Vector2(16, -summaryHeight);
                summaryHeight += UpgradePreviewHeight + 8;
            }
            RefreshProductionPanel(item, summaryHeight);
            if (item.PendingLevel != 0)
            {
                int seconds = Mathf.Max(0, Mathf.CeilToInt((float)(item.ReadyAt - game.Now)));
                details.text = $"<color=#DCC094>{(item.PendingLevel == 1 ? "Under construction" : $"Upgrading to level {item.PendingLevel}")}  ·  {seconds}s</color>\n{FormatDescription(definition.description)}";
                return;
            }
            if (game.State.DefenseJobFor(item) is DefenseJob defense)
            {
                int seconds = Mathf.Max(0, Mathf.CeilToInt((float)(defense.ReadyAt - game.Now)));
                string work = defense.Kind == DefenseWork.Expansion ? "Under construction" : $"Upgrading to level {defense.Level}";
                details.text = $"<color=#DCC094>{work}  ·  {seconds}s</color>\n{FormatDescription(definition.description)}";
                return;
            }

            if (confirming && item.Level < definition.MaxLevel)
            {
                int next = item.Level + 1;
                int nextTier = definition.Tier(next);
                var work = definition.upgrades[item.Level - 1];
                string appearance = nextTier == tier ? "" : "\nChanges building appearance";
                string effect = UpgradeEffect(item, next);
                details.text = $"Level {item.Level} → {next}{appearance}\n{(work.seconds > 0 ? $"{work.seconds:0.#} seconds" : "Completes immediately")}{effect}";
                return;
            }

            string storage = definition.storagePerResource > 0
                ? $"\nStorage  +{definition.StorageAt(item.Level):N0} per resource" : "";
            details.text = $"<color=#DCC094>Level {item.Level}</color>\n{FormatDescription(definition.description)}{storage}";
        }

        // Authored descriptions mark actual resources, for example [Stone].
        string FormatDescription(string text) => DescriptionResources.Replace(text ?? "", match =>
            FormatResource(match.Groups[1].Value));

        // Material shortages use "Need N more Resource"; other status text may contain building names.
        string FormatStatus(string text) => string.IsNullOrEmpty(text) || !text.StartsWith("Need ", StringComparison.Ordinal)
            ? text ?? "" : ShortageResources.Replace(text, match => FormatResource(match.Value));

        string FormatResource(string name) => game.Catalog.resourceSprites
            ? SpriteTag(name.ToLowerInvariant().Replace(' ', '_'))
            : name;

        string WithResourceIcons(string text) => game.Catalog.resourceSprites
            ? ResourceNames.Replace(text, match => FormatResource(match.Value))
            : text;

        string CostText(Materials cost) => WithResourceIcons(cost.ToString());

        static string SpriteTag(string key) => $"<size=135%><sprite name=\"{key}\"></size>";

        void BeginConfirm()
        {
            if (confirming)
            {
                confirming = false;
                game.Upgrade();
            }
            else confirming = true;
            RefreshInspector();
        }

        public void ShowStartupError(string message)
        {
            if (!canvas) return;
            var panel = Panel((RectTransform)canvas.transform, "Startup Error", TopLeft, new(24, -24), new(600, 120));
            Label(panel, message, 24, 16, 12, 568, 96, Cream);
        }

        static void Clear(RectTransform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                var child = parent.GetChild(i);
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
        }

        static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        static UnityEngine.UI.Image Fill(RectTransform rect, Color color, bool raycast)
        {
            var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.color = color;
            image.raycastTarget = raycast;
            return image;
        }

        static RectTransform Panel(Transform parent, string name, Vector2 anchor, Vector2 at, Vector2 size)
        {
            var rect = Rect(parent, name, anchor, at, size);
            Fill(rect, Gold, true);
            var inset = Rect(rect, "Dark Inset", TopLeft, new(2, -2), size - new Vector2(4, 4));
            Fill(inset, Ink, false);
            return rect;
        }

        RectTransform CenteredMenu(RectTransform root, string name, string title, out TextMeshProUGUI heading)
        {
            var panel = Panel(root, name, UiCenter, Vector2.zero, new(CenteredMenuWidth, CenteredMenuHeight));
            heading = Ribbon(panel, title, CenteredMenuWidth);
            Button(panel, "×", CenteredMenuWidth - 48, 7, 34, 29, ClosePanel).name = "Close " + name;
            return panel;
        }

        TextMeshProUGUI Ribbon(RectTransform panel, string label, float width)
        {
            Fill(Rect(panel, "Burgundy Header", TopLeft, new(2, -2), new(width - 4, 43)), Wine, false);
            Fill(Rect(panel, "Gold Rule", TopLeft, new(2, -45), new(width - 4, 1)), Gold, false);
            return Label(panel, label, 26, 16, 3, width - 32, 40, Cream, true);
        }

        TextMeshProUGUI Label(Transform parent, string label, int fontSize, float x, float y, float width, float height,
            Color color, bool serif = false, bool singleLine = false)
        {
            var rect = Rect(parent, string.IsNullOrEmpty(label) ? "Value" : label, TopLeft, new(x, -y), new(width, height));
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = serif ? headingFont : bodyFont;
            text.fontSize = fontSize;
            text.color = color;
            text.raycastTarget = false;
            text.alignment = TextAlignmentOptions.MidlineLeft;
            if (singleLine) text.textWrappingMode = TextWrappingModes.NoWrap;
            text.text = label;
            return text;
        }

        UnityEngine.UI.Button Button(Transform parent, string title, int x, int y, int width, int height, Action click, bool primary = false)
        {
            var rect = Rect(parent, title ?? "Building Card", TopLeft, new(x, -y), new(width, height));
            var image = Fill(rect, Color.white, true);
            var button = rect.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = image;
            button.colors = new ColorBlock
            {
                normalColor = primary ? Wine : Card, highlightedColor = primary ? new Color(.51f, .16f, .19f) : new Color(.40f, .28f, .19f),
                pressedColor = Gold, selectedColor = primary ? Wine : Card, disabledColor = Dark, colorMultiplier = 1, fadeDuration = .12f
            };
            button.onClick.AddListener(() =>
            {
                if (sound) sound.Click();
                click();
            });
            var navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;
            if (title != null)
            {
                var label = Label(rect, title, 17, 2, 0, width - 4, height, Cream, true, true);
                label.alignment = TextAlignmentOptions.Center;
            }
            return button;
        }
    }
}
