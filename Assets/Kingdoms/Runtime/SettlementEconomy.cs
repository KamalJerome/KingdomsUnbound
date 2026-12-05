using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kingdoms
{
    public sealed partial class Settlement
    {
        readonly List<PlacedBuilding> activeProduction = new();

        public double SimulatedAt { get; private set; }
        public int ResourceCapacity { get; private set; }

        void RefreshCapacity()
        {
            ResourceCapacity = 0;
            foreach (var building in buildings)
                if (building.PendingLevel != 1)
                    ResourceCapacity += building.Definition.StorageAt(building.Level);
        }

        public bool SetProductionPaused(PlacedBuilding building, bool paused)
        {
            if (building == null || !buildings.Contains(building) || !building.Definition.production.Enabled) return false;
            if (building.ProductionPaused == paused) return false;
            building.ProductionPaused = paused;
            return true;
        }

        public bool SetProcessorLimits(PlacedBuilding building, int outputLimit, int reserveLimit)
        {
            if (building == null || !buildings.Contains(building)) return false;
            var recipe = building.Definition.production;
            if (!recipe.IsProcessor) return false;
            outputLimit = Mathf.Clamp(outputLimit, 0, recipe.MaxOutputLimit(building.Level));
            reserveLimit = Mathf.Clamp(reserveLimit, 1, recipe.MaxReserveLimit(building.Level));
            if (building.OutputLimit == outputLimit && building.ReserveLimit == reserveLimit) return false;
            building.OutputLimit = outputLimit;
            building.ReserveLimit = reserveLimit;
            return true;
        }

        public string ProductionBlock(PlacedBuilding building)
        {
            var production = building.Definition.production;
            if (!production.Enabled) return "No production";
            if (building.PendingLevel != 0) return "Work in progress";
            if (building.ProductionPaused) return "Paused";

            int output = stock[production.output];
            int yield = production.YieldAt(building.Level);
            if (ResourceCapacity - output < (production.IsProcessor ? yield : 1)) return "Storage full";
            if (!production.IsProcessor) return null;
            if (building.OutputLimit - output < yield) return "Production limit reached";
            return stock[production.input] - building.ReserveLimit < production.inputAmount
                ? "Waiting for input above reserve" : null;
        }

        public bool Advance(double now) => Advance(now, out _, null);

        internal bool Advance(double now, out bool workFinished, List<PlacedBuilding> completedBuildings)
        {
            workFinished = false;
            if (double.IsNaN(now) || double.IsInfinity(now) || now <= SimulatedAt) return false;
            bool changed = false;
            while (SimulatedAt < now)
            {
                double step = now - SimulatedAt;
                double speed = ProductionSpeed;
                foreach (var job in defenseJobs)
                    step = Math.Min(step, Math.Max(0, job.ReadyAt - SimulatedAt));
                activeProduction.Clear();
                foreach (var building in buildings)
                {
                    if (building.PendingLevel != 0)
                        step = Math.Min(step, Math.Max(0, building.ReadyAt - SimulatedAt));
                    if (ProductionBlock(building) != null) continue;
                    activeProduction.Add(building);
                    step = Math.Min(step, (building.Definition.production.cycleSeconds - building.ProductionProgress) / speed);
                }

                // Jump straight to the next completion, including across long idle stretches.
                changed |= AdvanceTaxes(step);
                SimulatedAt = Math.Min(now, SimulatedAt + step);
                foreach (var building in activeProduction)
                {
                    var production = building.Definition.production;
                    double remaining = production.cycleSeconds - building.ProductionProgress;
                    building.ProductionProgress = step >= remaining / speed
                        ? production.cycleSeconds : building.ProductionProgress + step * speed;
                    if (building.ProductionProgress < production.cycleSeconds || ProductionBlock(building) != null) continue;

                    // Commit an entire batch. Earlier completions at this instant may have used the input or capacity.
                    if (production.IsProcessor) stock[production.input] -= production.inputAmount;
                    int produced = Math.Min(production.YieldAt(building.Level), ResourceCapacity - stock[production.output]);
                    stock[production.output] += produced;
                    RecordProduction(production.output, produced);
                    building.ProductionProgress = 0;
                    changed = true;
                }

                bool workCompleted = false;
                foreach (var building in buildings)
                {
                    if (building.PendingLevel == 0 || building.ReadyAt > SimulatedAt) continue;
                    building.Level = building.PendingLevel;
                    building.PendingLevel = 0;
                    building.ReadyAt = 0;
                    building.TimedDuration = 0;
                    RecordBuildingCompletion(building, building.Level);
                    completedBuildings?.Add(building);
                    workCompleted = true;
                }
                for (int i = defenseJobs.Count - 1; i >= 0; i--)
                {
                    var job = defenseJobs[i];
                    if (job.ReadyAt > SimulatedAt) continue;
                    CompleteDefenseJob(job);
                    defenseJobs.RemoveAt(i);
                    workCompleted = true;
                }
                if (workCompleted) RefreshCapacity();
                workFinished |= workCompleted;
                changed |= workCompleted;
            }
            return changed;
        }
    }
}
