using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Kingdoms
{
    public sealed partial class KingdomHud
    {
        static readonly TaxRate[] TaxRates = { TaxRate.Low, TaxRate.Standard, TaxRate.High, TaxRate.Severe };
        readonly Button[] taxButtons = new Button[TaxRates.Length];
        readonly Button[] marketButtons = new Button[ResourcesList.All.Count];
        RectTransform ledgerPanel, publicOrderFill;
        TextMeshProUGUI coinSummary, publicOrderValue, ledgerSummary, marketHint;
        Image publicOrderTint;
        float publicOrderDisplay = -1, publicOrderTarget;

        void BuildProgressionControls(RectTransform identity)
        {
            var coins = Panel(identity, "Coin Balance", TopLeft, new(0, -82), new(322, 34));
            Label(coins, "Coins", 16, 12, 1, 50, 32, Gold, true, true);
            coinSummary = Label(coins, "", 18, 68, 1, 151, 32, Cream, true, true);
            coinSummary.name = "Coin Total";
            coinSummary.enableAutoSizing = true;
            coinSummary.fontSizeMin = 11;
            coinSummary.fontSizeMax = 18;
            Button(coins, "Economy", 225, 4, 92, 26, () => ToggleAuxiliary("Economy"));
            BuildQuestJournal((RectTransform)canvas.transform);
            BuildLevelUp((RectTransform)canvas.transform);

            const int x = CenteredMenuPadding, width = CenteredMenuContentWidth, gap = CenteredMenuColumnGap;
            const int taxWidth = (width - gap * 3) / 4, marketWidth = (width - gap) / 2;
            ledgerPanel = Rect(auxiliaryPanel, "Kingdom Economy", TopLeft, new(0, -CenteredMenuBodyTop),
                new(CenteredMenuWidth, CenteredMenuHeight - CenteredMenuBodyTop));
            ledgerSummary = Label(ledgerPanel, "", 17, x, 8, width, 103, Cream);
            ledgerSummary.alignment = TextAlignmentOptions.TopLeft;
            for (int i = 0; i < TaxRates.Length; i++)
            {
                var rate = TaxRates[i];
                var button = Button(ledgerPanel, rate.ToString(), x + i * (taxWidth + gap), 114, taxWidth, 54, () => game.SetKingdomTax(rate));
                button.GetComponentInChildren<TextMeshProUGUI>().fontSize = 15;
                taxButtons[i] = button;
            }
            marketHint = Label(ledgerPanel, "", 17, x, 180, width, 33, Gold);
            for (int i = 0; i < ResourcesList.All.Count; i++)
            {
                var resource = ResourcesList.All[i];
                var button = Button(ledgerPanel, "", x + i % 2 * (marketWidth + gap), 220 + i / 2 * 43, marketWidth, 38,
                    () => game.BuyMarketBundle(resource));
                var text = button.GetComponentInChildren<TextMeshProUGUI>();
                text.spriteAsset = game.Catalog.resourceSprites;
                text.fontSize = 16;
                marketButtons[i] = button;
            }
        }

        void BuildPublicOrderMeter(RectTransform root)
        {
            var meter = Panel(root, "Public Order", TopCenter, new(0, -22), new(400, 28));
            Label(meter, "Public Order", 16, 10, 0, 110, 28, Cream, true, true);
            publicOrderFill = ProgressBar(meter, 123, 9, 121, 10);
            publicOrderFill.parent.GetComponent<Image>().color = Card;
            publicOrderTint = publicOrderFill.GetComponent<Image>();
            publicOrderValue = Label(meter, "", 15, 250, 0, 140, 28, Cream, singleLine: true);
            publicOrderValue.name = "Public Order Value";
            publicOrderValue.alignment = TextAlignmentOptions.Right;
        }

        void AnimatePublicOrder()
        {
            if (publicOrderDisplay == publicOrderTarget) return;
            publicOrderDisplay = Mathf.MoveTowards(publicOrderDisplay, publicOrderTarget, Time.unscaledDeltaTime * 2.5f);
            SetProgress(publicOrderFill, publicOrderDisplay);
        }

        static (string condition, Color color) DescribePublicOrder(int order) => order switch
        {
            >= 80 => ("Prosperous", QuestGreen),
            >= 50 => ("Stable", Gold),
            >= 25 => ("Restless", new Color(.94f, .60f, .36f)),
            _ => ("Unrest", Red)
        };

        void RefreshProgressionHud()
        {
            var state = game.State;
            playerLevelText.text = $"Level {state.PlayerLevel}  ·  {state.PlayerXp:N0} XP";
            coinSummary.text = state.Coins.ToString("N0");
            int order = state.PublicOrder;
            var (condition, color) = DescribePublicOrder(order);
            publicOrderValue.text = $"{order}%  ·  {condition}";
            publicOrderTint.color = color;
            publicOrderTarget = order / 100f;
            if (publicOrderDisplay < 0)
            {
                publicOrderDisplay = publicOrderTarget;
                SetProgress(publicOrderFill, publicOrderDisplay);
            }
            questPanel.gameObject.SetActive(auxiliaryMenu == "Quests");
            ledgerPanel.gameObject.SetActive(auxiliaryMenu == "Economy");
            if (questPanel.gameObject.activeSelf) RefreshQuestJournal(state);
            if (ledgerPanel.gameObject.activeSelf) RefreshLedger(state);
            RefreshLevelUp(state);
        }

        void RefreshLedger(Settlement state)
        {
            int order = state.PublicOrder;
            string condition = DescribePublicOrder(order).condition;
            string income = state.CollectsTaxes ? $"{state.Coins:N0} Coins  ·  {state.CoinsPerMinute:0.##} / min" :
                "Complete the Treasury to collect taxes.";
            ledgerSummary.text = $"{income}\nPopulation {state.Population:N0}  ·  Public order {order}/100 ({condition})  ·  Production {state.ProductionSpeed:P0}\n" +
                $"Level +{state.OrderFromLevel}  ·  Ornaments +{state.OrnamentBonus}  ·  Population −{state.PopulationStrain}  ·  Tax −{state.TaxPenalty}";
            for (int i = 0; i < TaxRates.Length; i++)
            {
                var button = taxButtons[i];
                var rate = TaxRates[i];
                button.gameObject.SetActive(state.CollectsTaxes);
                button.interactable = rate != state.CurrentTaxRate;
                if (state.CollectsTaxes)
                    button.GetComponentInChildren<TextMeshProUGUI>().text =
                        $"{rate}{(rate == state.CurrentTaxRate ? " (Current)" : "")}\n{state.TaxIncome(rate):0.##}/min · Order {state.PublicOrderAt(rate)}";
            }
            marketHint.text = state.MarketOpen ? "Marketplace bundles" : state.MarketBlock(Resource.Wood);
            for (int i = 0; i < marketButtons.Length; i++)
            {
                var button = marketButtons[i];
                button.gameObject.SetActive(state.MarketOpen);
                if (!state.MarketOpen) continue;
                var resource = ResourcesList.All[i];
                button.interactable = state.MarketBlock(resource) == null;
                button.GetComponentInChildren<TextMeshProUGUI>().text =
                    WithResourceIcons($"{state.MarketQuantity(resource)} {resource.Name()} · {state.MarketPrice(resource)} Coins");
            }
        }
    }
}
