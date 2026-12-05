using System;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Kingdoms
{
    public enum TaxRate { Standard, Low, High, Severe }

    [Serializable]
    internal struct CivicsSnapshot
    {
        public long coins;
        public TaxRate rate;
        public double taxSeconds, pendingTax;
    }

    public sealed partial class Settlement
    {
        CivicsSnapshot civics;
        public long Coins => civics.coins;
        public TaxRate CurrentTaxRate => civics.rate;
        public bool CollectsTaxes => HasCompleted("treasury");
        public bool MarketOpen => CollectsTaxes && HasCompleted("marketplace");
        public int Population => buildings.Sum(b => b.Definition.id == "house" && b.PendingLevel != 1 ? 8 + 4 * (b.Level - 1) : 0);
        public int PopulationStrain => (Population + 11) / 12;
        public int OrderFromLevel => 2 * Math.Min(20, PlayerLevel - 1);
        public int OrnamentBonus => Math.Min(45, buildings.Sum(b => b.PendingLevel == 1 ? 0 : b.Definition.id switch
        {
            "garden" => 3, "statue" => 4, "fountain" => 5, "flag_decoration" => 1, _ => 0
        }));
        public int TaxPenalty => CollectsTaxes ? OrderPenalty(CurrentTaxRate) : 0;
        public int PublicOrder => Mathf.Clamp(72 + OrderFromLevel + OrnamentBonus - PopulationStrain - TaxPenalty, 0, 100);
        public double ProductionSpeed => PublicOrder switch { >= 80 => 1.1, >= 50 => 1, >= 25 => .9, _ => .75 };
        public double CoinsPerMinute => TaxIncome(CurrentTaxRate);

        public double TaxIncome(TaxRate rate)
        {
            if (!CollectsTaxes) return 0;
            int taxpayers = buildings.Sum(b => b.PendingLevel == 1 ? 0 : b.Definition.id switch
            {
                "house" => 2 + (b.Level - 1) / 3, "tavern" => 4 + (b.Level - 1) / 3, _ => 0
            });
            double multiplier = rate switch { TaxRate.Low => .5, TaxRate.High => 1.5, TaxRate.Severe => 2, _ => 1 };
            return taxpayers * (1 + .1 * (CastleLevel - 1)) * multiplier;
        }

        static int OrderPenalty(TaxRate rate) => rate switch { TaxRate.Low => 0, TaxRate.High => 25, TaxRate.Severe => 45, _ => 10 };

        public int PublicOrderAt(TaxRate rate) => CollectsTaxes
            ? Mathf.Clamp(72 + OrderFromLevel + OrnamentBonus - PopulationStrain - OrderPenalty(rate), 0, 100) : PublicOrder;

        public bool SetTaxRate(TaxRate rate)
        {
            if (!CollectsTaxes || rate == CurrentTaxRate || !Enum.IsDefined(typeof(TaxRate), rate)) return false;
            civics.rate = rate;
            return true;
        }

        public int MarketQuantity(Resource resource) => resource is Resource.Food or Resource.Iron ? 10 : 20;

        public int MarketPrice(Resource resource)
        {
            int basePrice = resource switch { Resource.Wood or Resource.Stone => 10, Resource.Food or Resource.Iron => 15, _ => 12 };
            var market = buildings.FirstOrDefault(b => b.Definition.id == "marketplace" && b.PendingLevel != 1);
            int discount = market == null ? 0 : 3 * (market.Level - 1);
            return Math.Max(1, (basePrice * (100 - discount) + 99) / 100);
        }

        public string MarketBlock(Resource resource)
        {
            if (!ResourcesList.All.Contains(resource)) return "Choose a material.";
            if (!MarketOpen) return "Complete the Marketplace and Treasury to trade.";
            if (Coins < MarketPrice(resource)) return "Need more Coins.";
            return ResourceCapacity - stock[resource] < MarketQuantity(resource) ? "Not enough material storage." : null;
        }

        public bool BuyMaterials(Resource resource)
        {
            if (MarketBlock(resource) != null) return false;
            civics.coins -= MarketPrice(resource);
            stock[resource] += MarketQuantity(resource);
            return true;
        }

        bool AdvanceTaxes(double elapsed)
        {
            if (!CollectsTaxes || elapsed <= 0) return false;
            double income = CoinsPerMinute;
            double seconds = civics.taxSeconds + elapsed;
            double minutes = Math.Floor((seconds + .00000001) / 60);
            if (minutes == 0)
            {
                civics.taxSeconds = seconds;
                civics.pendingTax += elapsed * income / 60;
                return false;
            }
            double tail = Math.Max(0, seconds - minutes * 60);
            double due = civics.pendingTax + Math.Max(0, elapsed - tail) * income / 60;
            double whole = Math.Floor(due + .00000001);
            long credit = whole >= long.MaxValue - Coins ? long.MaxValue - Coins : (long)whole;
            civics.coins += credit;
            civics.taxSeconds = tail;
            civics.pendingTax = Math.Max(0, due - whole) + tail * income / 60;
            return credit != 0;
        }

        internal void RestoreCivics(CivicsSnapshot saved)
        {
            if (saved.coins < 0 || !Enum.IsDefined(typeof(TaxRate), saved.rate) || !NonNegative(saved.taxSeconds) ||
                saved.taxSeconds >= 60 || !NonNegative(saved.pendingTax))
                throw new InvalidDataException("Invalid treasury state in the save.");
            civics = saved;
        }
    }
}
