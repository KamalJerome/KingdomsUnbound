using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Kingdoms
{
    public sealed partial class KingdomHud
    {
        const int ActionSize = 51, SelectionNameWidth = 232, SelectionNameHeight = 48, SelectionNameOffset = 84;
        RectTransform selectionRing;
        TextMeshProUGUI selectionName, selectionLevel;
        UnityEngine.UI.Button selectionMove, selectionUpgrade;
        RawImage selectionMoveIcon, selectionUpgradeIcon;
        Vector3 selectionAnchor;

        void BuildSelectionRing(RectTransform root)
        {
            selectionRing = Rect(root, "Building Action Ring", UiCenter, Vector2.zero, Vector2.zero);
            selectionRing.SetAsFirstSibling();
            var shadow = ImageAt(selectionRing, "Ring Shadow", -78, -76, 156, 156);
            ShowArt(shadow, game.Catalog.actionRingEmblem, 156, 156);
            shadow.color = Ink;
            var ring = ImageAt(selectionRing, "White Ring", -76, -76, 152, 152);
            ShowArt(ring, game.Catalog.actionRingEmblem, 152, 152);

            var banner = Panel(selectionRing, "Selected Building Label", UiCenter, new(0, SelectionNameOffset),
                new(SelectionNameWidth, SelectionNameHeight));
            banner.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
            selectionName = Label(banner, "", 19, 8, 3, SelectionNameWidth - 16, 23, Cream, true, true);
            selectionName.name = "Building Name";
            selectionName.alignment = TextAlignmentOptions.Center;
            selectionName.enableAutoSizing = true;
            selectionName.fontSizeMin = 12;
            selectionName.fontSizeMax = 19;
            selectionLevel = Label(banner, "", 15, 8, 26, SelectionNameWidth - 16, 18, Muted, singleLine: true);
            selectionLevel.name = "Building Level";
            selectionLevel.alignment = TextAlignmentOptions.Center;

            var info = SelectionAction("Info", -51, 28, () =>
            {
                if (game.Selected is PlacedBuilding building)
                    ShowBuildingInfo(building.Definition, building.Definition.Tier(building.Level));
            });
            SelectionIcon(info, game.Catalog.infoEmblem).color = Cream;

            selectionMove = SelectionAction("Move", 0, -57, game.BeginMove);
            selectionMoveIcon = SelectionIcon(selectionMove, NavigationIcons.Move);
            selectionUpgrade = SelectionAction("Upgrade", 51, 28, OpenSelectionUpgrade, true);
            selectionUpgradeIcon = SelectionIcon(selectionUpgrade, game.Catalog.resourcesEmblem);
            selectionRing.gameObject.SetActive(false);
        }

        UnityEngine.UI.Button SelectionAction(string name, int x, int y, Action action, bool primary = false)
        {
            var button = Button(selectionRing, null, x - ActionSize / 2, -y - ActionSize / 2,
                ActionSize, ActionSize, action, primary);
            button.name = name;
            button.targetGraphic.enabled = false;
            var border = ImageAt(button.transform, "Button Border", 0, 0, ActionSize, ActionSize);
            ShowArt(border, NavigationIcons.Plate, ActionSize, ActionSize);
            border.color = Gold;
            const int inset = 3;
            const int diameter = ActionSize - 2 * inset;
            var surface = ImageAt(button.transform, "Button Surface", inset, inset, diameter, diameter);
            ShowArt(surface, NavigationIcons.Plate, diameter, diameter);
            surface.raycastTarget = true;
            button.targetGraphic = surface;
            var colors = button.colors;
            surface.canvasRenderer.SetColor(colors.normalColor);
            return button;
        }

        RawImage SelectionIcon(UnityEngine.UI.Button button, Texture2D texture)
        {
            const int size = 30;
            const int inset = (ActionSize - size) / 2;
            var icon = ImageAt(button.transform, button.name + " Icon", inset, inset, size, size);
            ShowArt(icon, texture, size, size);
            return icon;
        }

        void RefreshSelectionRing(PlacedBuilding item)
        {
            selectionAnchor = game.BuildingTop(item);
            selectionName.text = item.Definition.title;
            selectionLevel.text = $"Level {item.Level}";
            selectionMove.interactable = moveButton.interactable;
            selectionUpgrade.interactable = item.Definition.id != MoatPlan.Id && item.PendingLevel == 0 &&
                item.Level < item.Definition.MaxLevel;
            selectionMoveIcon.color = selectionMove.interactable ? Cream : Muted * .6f;
            selectionUpgradeIcon.color = selectionUpgrade.interactable ? Cream : Muted * .6f;
        }

        void OpenSelectionUpgrade()
        {
            var building = game.Selected;
            if (building == null) return;
            if (building.Definition.copies == CopyRule.Perimeter)
                OpenDefenseGroup(Settlement.DefenseGroup(building.Definition.id));
            else if (!confirming)
            {
                confirming = true;
                RefreshInspector();
            }
        }

        internal void UpdateSelectionRing(Camera worldCamera)
        {
            if (!selectionRing) return;
            bool visible = game.Selected != null && !game.IsPreviewing && !game.EditingDefenses &&
                appearanceItem == null && auxiliaryMenu == null && !confirming && !IsLevelUpOpen && !IsResetPromptOpen;
            if (visible)
            {
                var viewport = worldCamera.WorldToViewportPoint(selectionAnchor);
                visible = viewport.z > 0 && viewport.x >= 0 && viewport.x <= 1 && viewport.y >= 0 && viewport.y <= 1;
                if (visible)
                {
                    var root = (RectTransform)canvas.transform;
                    var uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
                    visible = RectTransformUtility.ScreenPointToLocalPointInRectangle(root,
                        worldCamera.ViewportToScreenPoint(viewport), uiCamera, out var position);
                    var bounds = root.rect;
                    const float horizontalMargin = SelectionNameWidth * .5f + 8;
                    const float topMargin = ResourceBarTop + ResourceBarHeight + SelectionNameOffset + SelectionNameHeight * .5f + 10;
                    position.x = Mathf.Clamp(position.x, bounds.xMin + horizontalMargin, bounds.xMax - horizontalMargin);
                    position.y = Mathf.Clamp(position.y - 12, bounds.yMin + 88, bounds.yMax - topMargin);
                    selectionRing.anchoredPosition = position - bounds.center;
                }
            }
            selectionRing.gameObject.SetActive(visible);
        }
    }
}
