using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Kingdoms
{
    public sealed partial class KingdomHud
    {
        const int PlayerBannerWidth = 322, PlayerBannerTop = 22, PlayerBannerHeight = 96;
        const int CoinRowTop = PlayerBannerHeight + 8, CoinRowHeight = 34;
        const int ResetButtonTop = CoinRowTop + CoinRowHeight + 6, ResetButtonHeight = 34;
        static readonly TaxRate[] TaxRates = { TaxRate.Low, TaxRate.Standard, TaxRate.High, TaxRate.Severe };
        readonly Button[] taxButtons = new Button[TaxRates.Length];
        readonly Button[] marketButtons = new Button[ResourcesList.All.Count];
        RectTransform ledgerPanel, publicOrderFill, playerXpFill;
        TextMeshProUGUI coinSummary, publicOrderValue, ledgerSummary, marketHint, playerLevelText, playerXpText;
        Image publicOrderTint;
        float publicOrderDisplay = -1, publicOrderTarget;

        RectTransform BuildPlayerBanner(RectTransform root)
        {
            var banner = Panel(root, "Player Banner", TopLeft, new(24, -PlayerBannerTop), new(PlayerBannerWidth, PlayerBannerHeight));
            Fill(Rect(banner, "Title Ribbon", TopLeft, new(2, -2), new(PlayerBannerWidth - 4, 37)), Wine, false);
            Fill(Rect(banner, "Level Background", TopLeft, new(2, -39), new(PlayerBannerWidth - 4, PlayerBannerHeight - 41)), Dark, false);
            string displayName = string.IsNullOrWhiteSpace(username) ? "Player" : username.Trim();
            var name = Label(banner, displayName, 22, 16, 3, PlayerBannerWidth - 76, 34, Cream, true, true);
            name.gameObject.name = "Username";
            name.richText = false;
            name.overflowMode = TextOverflowModes.Ellipsis;
            var playerInfo = Button(banner, null, PlayerBannerWidth - 44, 5, 34, 30, () => ToggleAuxiliary("Player Info"));
            playerInfo.name = "Player Info";
            var icon = ImageAt(playerInfo.transform, "Player Info Icon", 4, 2, 26, 26);
            ShowArt(icon, game.Catalog.profileEmblem, 26, 26);
            icon.color = Gold;

            playerLevelText = Label(banner, "", 18, 16, 43, 92, 26, Cream, true, true);
            playerLevelText.gameObject.name = "Player Level";
            playerXpFill = ProgressBar(banner, 114, 51, PlayerBannerWidth - 130, 11);
            playerXpFill.parent.name = "XP Progress";
            playerXpText = Label(banner, "", 15, 16, 71, PlayerBannerWidth - 32, 19, Muted, singleLine: true);
            playerXpText.gameObject.name = "XP to Next Level";
            playerXpText.enableAutoSizing = true;
            playerXpText.fontSizeMin = 11;
            playerXpText.fontSizeMax = 15;
            return banner;
        }

        void RefreshPlayerBanner(Settlement state)
        {
            int level = state.PlayerLevel;
            long xp = state.PlayerXp;
            long start = Settlement.XpForLevel(level), next = Settlement.XpForLevel(level + 1);
            playerLevelText.text = $"Level {level}";
            playerXpText.text = $"{xp:N0} XP · {Math.Max(0L, next - xp):N0} XP more to reach next level";
            SetProgress(playerXpFill, Mathf.Clamp01((float)(xp - start) / Math.Max(1L, next - start)));
        }

        void BuildProgressionControls(RectTransform identity)
        {
            var coins = Panel(identity, "Coin Balance", TopLeft, new(0, -CoinRowTop), new(PlayerBannerWidth, CoinRowHeight));
            ShowArt(ImageAt(coins, "Coin Icon", 10, 3, 28, 28), game.Catalog.coinIcon, 28, 28);
            coinSummary = Label(coins, "", 18, 46, 1, 173, 32, Cream, true, true);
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
            const int width = 400, height = 28, trackWidth = 120, trackHeight = 10;
            var meter = Panel(root, "Public Order", TopCenter, new(0, -22), new(width, height));
            Label(meter, "Public Order", 16, 10, 0, 110, 28, Cream, true, true);
            publicOrderFill = ProgressBar(meter, (width - trackWidth) / 2, (height - trackHeight) / 2, trackWidth, trackHeight);
            publicOrderFill.parent.GetComponent<Image>().color = Card;
            publicOrderTint = publicOrderFill.GetComponent<Image>();
            publicOrderValue = Label(meter, "", 15, 266, 0, 124, height, Cream, singleLine: true);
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
            RefreshPlayerBanner(state);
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
