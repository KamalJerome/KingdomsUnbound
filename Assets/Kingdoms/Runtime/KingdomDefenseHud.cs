using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Kingdoms
{
    public sealed partial class KingdomHud
    {
        RectTransform defenseGroupPanel, defenseDrawingPanel;
        TextMeshProUGUI defenseQuote, defenseStatus, defensePrimaryText, defenseUpgradeText;
        TextMeshProUGUI drawingTitle, drawingStatus, drawingQuote;
        Button defensePrimary, defenseUpgrade, undoCorner, finishOutline;

        static string DefenseName(DefenseWork kind) => kind switch
        {
            DefenseWork.Walls => "Walls", DefenseWork.Towers => "Towers", DefenseWork.Gate => "Gate",
            DefenseWork.Moat => "Moat", _ => "Expand Walls"
        };

        DefenseWork? ActiveDefenseGroup => auxiliaryMenu switch
        {
            "Walls" => DefenseWork.Walls, "Towers" => DefenseWork.Towers, "Gate" => DefenseWork.Gate,
            "Moat" => DefenseWork.Moat, _ => null
        };

        void BuildDefenseControls(RectTransform root)
        {
            const int x = CenteredMenuPadding, width = CenteredMenuContentWidth, gap = CenteredMenuColumnGap;
            const int buttonWidth = (width - gap) / 2, backHeight = 40;
            const int bodyHeight = CenteredMenuHeight - CenteredMenuBodyTop;
            defenseGroupPanel = Rect(auxiliaryPanel, "Defense Group", TopLeft, new(0, -CenteredMenuBodyTop),
                new(CenteredMenuWidth, bodyHeight));
            defenseQuote = Label(defenseGroupPanel, "", 21, x, 12, width, 102, Cream);
            defenseQuote.spriteAsset = game.Catalog.resourceSprites;
            defenseStatus = Label(defenseGroupPanel, "", 17, x, 119, width, 37, Muted);
            defenseStatus.spriteAsset = game.Catalog.resourceSprites;
            defenseUpgrade = Button(defenseGroupPanel, "", x, 172, buttonWidth, 44, () =>
            {
                if (ActiveDefenseGroup == DefenseWork.Moat) game.StartMoat();
                else if (ActiveDefenseGroup is DefenseWork kind) game.StartDefenseUpgrade(kind);
            }, true);
            defenseUpgrade.name = "Upgrade Defense";
            defenseUpgradeText = defenseUpgrade.GetComponentInChildren<TextMeshProUGUI>();
            defensePrimary = Button(defenseGroupPanel, "", x + buttonWidth + gap, 172, buttonWidth, 44, () =>
            {
                if (ActiveDefenseGroup is DefenseWork kind) game.BeginDefenseMode(kind == DefenseWork.Walls);
            });
            defensePrimary.name = "Defense Layout Action";
            defensePrimaryText = defensePrimary.GetComponentInChildren<TextMeshProUGUI>();
            Button(defenseGroupPanel, "Back", x, bodyHeight - x - backHeight, 124, backHeight, ReturnToDefenseCatalog);

            defenseDrawingPanel = Panel(root, "Defense Drawing", Bottom, new(0, 128), new(658, 146));
            drawingTitle = Label(defenseDrawingPanel, "", 21, 14, 5, 300, 39, Cream, true);
            drawingStatus = Label(defenseDrawingPanel, "", 16, 14, 52, 630, 37, Cream);
            drawingStatus.spriteAsset = game.Catalog.resourceSprites;
            drawingQuote = Label(defenseDrawingPanel, "", 17, 14, 94, 630, 40, Muted);
            drawingQuote.name = "Perimeter Quote";
            drawingQuote.spriteAsset = game.Catalog.resourceSprites;
            undoCorner = Button(defenseDrawingPanel, "Undo", 288, 8, 78, 33, game.UndoWallCorner);
            finishOutline = Button(defenseDrawingPanel, "Build perimeter", 375, 8, 168, 33, game.CommitWallOutline, true);
            Button(defenseDrawingPanel, "Cancel", 552, 8, 93, 33, game.ExitDefenseMode);
        }

        internal void EnterDefenseMode()
        {
            catalogOpen = false;
            appearanceItem = null;
            confirming = false;
            auxiliaryMenu = null;
            HideNavigationTooltip();
            Refresh();
        }

        void OpenDefenseGroup(DefenseWork kind)
        {
            catalogOpen = false;
            appearanceItem = null;
            confirming = false;
            auxiliaryMenu = DefenseName(kind);
            Refresh();
        }

        void ReturnToDefenseCatalog()
        {
            auxiliaryMenu = null;
            appearanceItem = null;
            category = System.Array.FindIndex(Groups, group => group.label == "Defenses");
            catalogOpen = true;
            Refresh();
        }

        internal void RefreshDefenseHud()
        {
            var section = ActiveDefenseGroup;
            defenseGroupPanel.gameObject.SetActive(section.HasValue);
            if (section is DefenseWork kind)
            {
                bool moat = kind == DefenseWork.Moat;
                var quote = moat ? game.State.QuoteMoat() : game.State.QuoteDefenseUpgrade(kind);
                string name = DefenseName(kind);
                string level = $"Level {game.State.DefenseLevel(kind)}";
                string priceAndTime = $"{CostText(quote.Cost)}  ·  {DurationText(quote.Seconds)}";
                defenseQuote.text = moat ? $"A three-tile trench with a bridge at the Gate.\n{(quote.MoatTiles > 0 ? priceAndTime : "")}" :
                    quote.Level == 0 ? level : $"{level} → {quote.Level}\n{priceAndTime}";
                defenseUpgradeText.text = moat ? "Build Moat" : $"Upgrade {name}";
                defenseUpgrade.gameObject.SetActive(!moat || (!game.State.HasMoat && !game.State.BuildingMoat));
                defenseUpgrade.interactable = quote.CanStart;
                bool hasLayoutAction = kind is DefenseWork.Walls or DefenseWork.Gate;
                defensePrimary.gameObject.SetActive(hasLayoutAction);
                string layoutProblem = hasLayoutAction ? game.State.ExpansionBlock() : null;
                defensePrimaryText.text = kind == DefenseWork.Walls ? "Expand Walls" : "Move Gate";
                defensePrimary.interactable = layoutProblem == null;
                var status = quote.Problem ?? layoutProblem;
                defenseStatus.text = status == null ? "" : WithResourceIcons(status);
            }

            defenseDrawingPanel.gameObject.SetActive(game.EditingDefenses);
            if (!game.EditingDefenses) return;
            bool drawing = game.DrawingWalls;
            var expansion = game.ExpansionQuote;
            drawingTitle.text = drawing ? "Expand Walls" : "Move Gate";
            drawingStatus.text = WithResourceIcons(game.DefenseMessage);
            undoCorner.gameObject.SetActive(drawing);
            undoCorner.interactable = game.CanUndoWallCorner;
            finishOutline.gameObject.SetActive(drawing);
            finishOutline.interactable = game.OutlineClosed && expansion.CanStart;
            drawingQuote.text = game.OutlineClosed && expansion.NewWalls + expansion.NewTowers > 0
                ? $"{expansion.NewWalls} wall pieces  ·  {expansion.NewTowers} towers  ·  " +
                    (expansion.MoatTiles > 0 ? $"{expansion.MoatTiles} Moat tiles  ·  " : "") +
                    $"{CostText(expansion.Cost)}  ·  {DurationText(expansion.Seconds)}" : "";
        }

        static string DurationText(float seconds) => seconds > 0 ? $"{Mathf.CeilToInt(seconds)}s" : "Instant";
    }
}
