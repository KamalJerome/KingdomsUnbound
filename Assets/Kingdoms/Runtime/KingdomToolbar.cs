using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Kingdoms
{
    public sealed partial class KingdomHud
    {
        readonly List<(string name, Button button, RawImage icon)> navigationButtons = new();
        RectTransform auxiliaryPanel, navigationTooltip;
        TextMeshProUGUI auxiliaryTitle, navigationTooltipText;
        string auxiliaryMenu;
        double tooltipExpiresAt;
        const double TooltipDuration = 2;

        void BuildToolbar(RectTransform root)
        {
            const int width = 466, size = 50, stride = 56;
            const int right = 24, bottom = 22, height = 68, tooltipWidth = 104, tooltipHeight = 28;
            const int gap = 8, questWidth = 176, questHeight = 44, aboveToolbar = bottom + height + gap;
            var toolbar = Panel(root, "Toolbar", BottomRight, new(-right, bottom), new(width, height));
            var catalog = game.Catalog;
            var actions = new (string name, Texture2D icon, Action click)[]
            {
                ("World", NavigationIcons.World, game.OpenWorld),
                ("Kingdom", catalog.crownEmblem, () => GameScenes.Open(GameScenes.Kingdom)),
                ("Build", catalog.resourcesEmblem, ToggleCatalog),
                ("Army", catalog.militaryEmblem, () => ToggleAuxiliary("Army")),
                ("Defenses", catalog.shieldEmblem, () => ToggleAuxiliary("Defenses")),
                ("Research", catalog.researchEmblem, () => ToggleAuxiliary("Research")),
                ("Focus", NavigationIcons.Eye, game.FocusSelection),
                ("Grid", NavigationIcons.Grid, game.ToggleGrid)
            };
            var questShortcut = Panel(root, "Quest Journal Shortcut", BottomRight,
                new(-right, aboveToolbar + tooltipHeight + gap), new(questWidth, questHeight));
            var questButton = Button(questShortcut, null, 4, 4, questWidth - 8, questHeight - 8, () =>
            {
                HideNavigationTooltip();
                ToggleAuxiliary("Quests");
            });
            questButton.name = "Open Quest Journal";
            var questIcon = ImageAt(questButton.transform, "Quest Icon", 8, 6, 24, 24);
            ShowArt(questIcon, catalog.researchEmblem, 24, 24);
            Label(questButton.transform, "Quest Journal", 17, 42, 0, 118, 36, Cream, true, true);
            navigationButtons.Add(("Quests", questButton, questIcon));

            navigationTooltip = Panel(root, "Toolbar Tooltip", BottomRight, Vector2.zero, new(tooltipWidth, tooltipHeight));
            navigationTooltip.pivot = Bottom;
            navigationTooltip.GetComponent<Image>().raycastTarget = false;
            navigationTooltipText = Label(navigationTooltip, "", 15, 3, 0, 98, 27, Cream, true, true);
            navigationTooltipText.alignment = TextAlignmentOptions.Center;
            navigationTooltip.gameObject.SetActive(false);
            for (int i = 0; i < actions.Length; i++)
            {
                var action = actions[i];
                int x = 12 + i * stride;
                var button = Button(toolbar, null, x, 9, size, size, () =>
                {
                    HideNavigationTooltip();
                    action.click();
                });
                button.name = action.name;
                var icon = ImageAt(button.transform, action.name + " Icon", 8, 8, 34, 34);
                ShowArt(icon, action.icon, 34, 34);
                navigationButtons.Add((action.name, button, icon));
                var events = button.gameObject.AddComponent<EventTrigger>();
                var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
                enter.callback.AddListener(_ =>
                {
                    navigationTooltipText.text = action.name;
                    float center = Mathf.Min(x + size * .5f - width - right, -right - tooltipWidth * .5f);
                    navigationTooltip.anchoredPosition = new Vector2(center, aboveToolbar);
                    navigationTooltip.SetAsLastSibling();
                    tooltipExpiresAt = Time.unscaledTimeAsDouble + TooltipDuration;
                    navigationTooltip.gameObject.SetActive(true);
                });
                var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
                exit.callback.AddListener(_ => HideNavigationTooltip());
                events.triggers.Add(enter);
                events.triggers.Add(exit);
            }
            auxiliaryPanel = CenteredMenu(root, "Navigation Menu", "", out auxiliaryTitle);
            BuildDefenseControls(root);
        }

        void HideNavigationTooltip() => navigationTooltip.gameObject.SetActive(false);

        void UpdateNavigationTooltip()
        {
            if (navigationTooltip.gameObject.activeSelf && Time.unscaledTimeAsDouble >= tooltipExpiresAt)
                HideNavigationTooltip();
        }

        void ToggleAuxiliary(string name)
        {
            if (game.IsPreviewing) game.CancelPreview();
            if (game.EditingDefenses) game.ExitDefenseMode();
            catalogOpen = false;
            appearanceItem = null;
            confirming = false;
            auxiliaryMenu = auxiliaryMenu == name ? null : name;
            Refresh();
        }

        void RefreshToolbar()
        {
            foreach (var (name, button, icon) in navigationButtons)
            {
                bool active = name == "Kingdom" || name == auxiliaryMenu || (name == "Build" && catalogOpen) ||
                    (name == "Grid" && (game.LayoutView || game.EditingDefenses));
                var colors = button.colors;
                colors.normalColor = colors.selectedColor = active ? Wine : Card;
                colors.highlightedColor = active ? new Color(.51f, .16f, .19f) : new Color(.40f, .28f, .19f);
                button.colors = colors;
                icon.color = active ? Cream : Gold;
            }
            auxiliaryPanel.gameObject.SetActive(auxiliaryMenu != null && auxiliaryMenu != "Quests");
            auxiliaryTitle.text = auxiliaryMenu ?? "";
        }
    }
}
