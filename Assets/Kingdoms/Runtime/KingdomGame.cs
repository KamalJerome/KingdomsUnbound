using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Kingdoms
{
    public sealed partial class KingdomGame : MonoBehaviour
    {
        const double AutosaveInterval = 30;
        const int DefaultBuildTurn = 2;

        [SerializeField] KingdomCatalog catalog;
        [SerializeField] KingdomCamera controls;
        [SerializeField] Camera view;
        [SerializeField] GameObject gridLines;
        [SerializeField] Material previewMaterial, selectionMaterial;
        [SerializeField] KingdomHud hud;

        BuildingViews views;
        ConstructionFlourish constructionFlourish;
        readonly List<PlacedBuilding> completedBuildings = new();
        BuildingDefinition preview;
        PlacedBuilding moving;
        public bool LayoutView { get; private set; }
        int turn;
        KingdomSave save;
        double clockOrigin, timelineOrigin, nextSave;
        public double Now => timelineOrigin + (Time.realtimeSinceStartupAsDouble - clockOrigin);
        public Settlement State { get; private set; }
        public KingdomCatalog Catalog => catalog;
        public PlacedBuilding Selected { get; private set; }
        public bool IsPreviewing => preview != null;
        public string Status { get; private set; } = "Choose a building or open the build catalog.";
        public bool StatusError { get; private set; }

        public void Configure(KingdomCatalog data, Camera camera, KingdomCamera cameraControls, GameObject grid,
            Material previewStyle, Material selectionStyle, KingdomHud userInterface)
        {
            catalog = data;
            view = camera;
            controls = cameraControls;
            gridLines = grid;
            previewMaterial = previewStyle;
            selectionMaterial = selectionStyle;
            hud = userInterface;
        }

        void Start()
        {
            try
            {
                if (!catalog || !controls || !view || !gridLines || !previewMaterial || !selectionMaterial || !hud)
                    throw new InvalidOperationException("Starter Kingdom is missing a scene reference.");
                save = new KingdomSave(Path.Combine(Application.persistentDataPath, "kingdom-v1.json"));
                ShowSettlement(save.Load(catalog, DateTime.UtcNow, out var previousLevels, hud.StartingPlayerLevel));
                hud.Initialize(this, previousLevels);
            }
            catch (Exception error)
            {
                Debug.LogException(error, this);
                if (hud) hud.ShowStartupError("The kingdom could not start. Check the scene setup and local save in the Unity Console.");
                enabled = false;
            }
        }

        void ShowSettlement(Settlement settlement)
        {
            constructionFlourish?.Clear();
            State = settlement;
            clockOrigin = Time.realtimeSinceStartupAsDouble;
            timelineOrigin = State.SimulatedAt;
            nextSave = timelineOrigin + AutosaveInterval;
            views = new BuildingViews(transform, catalog, State, previewMaterial, selectionMaterial);
            views.Sync(State);
            defenseDrawing ??= new DefenseDrawing(transform, gridLines, catalog);
            displayedPerimeterRevision = State.PerimeterRevision;
            RefreshDefenseTerrain();
            RefreshDefenseDrawing();
            shownModels.Clear();
            foreach (var building in State.Buildings)
                shownModels[building] = DisplayState(building);
            RefreshGrid();
        }

        internal bool ResetLocalSave()
        {
            var starter = new Settlement(catalog, hud.StartingPlayerLevel);
            try { save.Reset(starter, DateTime.UtcNow); }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                Debug.LogWarning($"Could not reset the kingdom save: {error.Message}", this);
                return false;
            }

            if (IsPreviewing) EndPreview();
            if (EditingDefenses) ExitDefenseMode();
            Selected = null;
            LayoutView = false;
            views.Dispose();
            ShowSettlement(starter);
            SetStatus("Starter kingdom restored.");
            hud.ResetPanels();
            return true;
        }

        void OnDestroy()
        {
            constructionFlourish?.Dispose();
            views?.Dispose();
            defenseDrawing?.Dispose();
        }
        void OnApplicationQuit() { if (enabled && State != null) SaveState(); }
        void OnApplicationPause(bool paused) { if (paused && enabled && State != null) SaveState(); }

        void LateUpdate()
        {
            if (State == null) return;
            hud.UpdateConstructionProgress(view, !LayoutView && !EditingDefenses && controls.ShowsConstructionMarkers);
            hud.UpdateSelectionRing(view);
        }

        internal bool TryGetWorkMarker(PlacedBuilding building, out Vector3 point) => views.TryGetWorkMarker(building, out point);
        internal Vector3 BuildingTop(PlacedBuilding building) => views.TopPoint(building);

        void Update()
        {
            if (State == null) return;
            var mouse = Mouse.current;
            var keys = Keyboard.current;
            StepSimulation();
            if (State.SimulatedAt >= nextSave) SaveState();
            if (hud.IsResetPromptOpen || hud.IsLevelUpOpen)
            {
                if (keys?.escapeKey.wasPressedThisFrame == true) hud.ClosePanel();
                return;
            }
            bool overUi = mouse != null && hud.Covers(mouse.position.ReadValue());
            controls.Drive(overUi);
            if (EditingDefenses)
            {
                DriveDefenseInput(mouse, keys, overUi);
                return;
            }
            if (keys != null && !hud.EditingLimits)
            {
                if (keys.gKey.wasPressedThisFrame) ToggleGrid();
                if (keys.fKey.wasPressedThisFrame) FocusSelection();
                if (keys.escapeKey.wasPressedThisFrame)
                {
                    if (IsPreviewing) CancelPreview();
                    else hud.ClosePanel();
                }
                if (IsPreviewing)
                {
                    if (keys.rKey.wasPressedThisFrame || keys.eKey.wasPressedThisFrame) Rotate(1);
                    if (keys.qKey.wasPressedThisFrame) Rotate(-1);
                }
            }

            if (mouse == null) return;
            if (IsPreviewing && mouse.rightButton.wasPressedThisFrame) { CancelPreview(); return; }
            if (overUi)
            {
                if (IsPreviewing) views.HidePreview(true);
                return;
            }

            var ray = view.ScreenPointToRay(mouse.position.ReadValue());
            var ground = new Plane(Vector3.up, Vector3.zero);
            bool hitGround = ground.Raycast(ray, out float distance);
            Vector3 point = ray.GetPoint(distance);
            if (IsPreviewing)
            {
                if (!hitGround) { views.HidePreview(true); return; }
                var anchor = WorldGrid.CenteredAnchor(point, preview.Size(turn));
                var problem = moving == null ? State.PlacementBlock(preview, anchor, turn) : State.MoveBlock(moving, anchor, turn);
                views.DrawPreview(preview, moving?.Level ?? 1, anchor, turn, problem == null);
                SetStatus(problem ?? "Click a valid tile to confirm.", problem != null);
                if (mouse.leftButton.wasPressedThisFrame && problem == null) CommitPreview(anchor);
            }
            else if (mouse.leftButton.wasPressedThisFrame && !hud.IsConfirming)
            {
                var picked = views.Pick(ray);
                if (picked == null && hitGround) picked = State.Grid.At(WorldGrid.WorldToCell(point));
                Select(picked);
            }
        }

        readonly Dictionary<PlacedBuilding, (int tier, bool working)> shownModels = new();

        (int tier, bool working) DisplayState(PlacedBuilding building) =>
            (building.Definition.Tier(building.Level), building.PendingLevel != 0 || State.DefenseJobFor(building) != null);

        void StepSimulation()
        {
            bool selectedWasBusy = Selected?.PendingLevel > 0;
            completedBuildings.Clear();
            if (!State.Advance(Now, out bool workFinished, completedBuildings)) return;
            SyncCompleted();
            if (completedBuildings.Count > 0 && catalog.constructionFlourishShader)
            {
                constructionFlourish ??= new ConstructionFlourish(transform, catalog.constructionFlourishShader);
                foreach (var building in completedBuildings)
                    constructionFlourish.Burst(views.TopPoint(building), building.Size);
            }
            if (workFinished && (completedBuildings.Count > 0 || !hud.IsLevelUpOpen)) hud.PlayWorkComplete();
            if (!IsPreviewing && selectedWasBusy && Selected.PendingLevel == 0)
                SetStatus($"{Selected.Definition.title} reached level {Selected.Level}.");
        }

        bool SaveState()
        {
            StepSimulation();
            nextSave = State.SimulatedAt + AutosaveInterval;
            try
            {
                save.Save(State, DateTime.UtcNow);
                hud.ShowSaveWarning(false);
                return true;
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                Debug.LogWarning($"Could not save the kingdom: {error.Message}", this);
                hud.ShowSaveWarning(true);
                return false;
            }
        }

        void SyncCompleted()
        {
            if (displayedPerimeterRevision != State.PerimeterRevision)
            {
                displayedPerimeterRevision = State.PerimeterRevision;
                if (Selected != null && !State.Buildings.Contains(Selected)) Select(null);
                views.SyncPerimeter();
                foreach (var old in shownModels.Keys.Where(item => !State.Buildings.Contains(item)).ToArray())
                    shownModels.Remove(old);
                RefreshDefenseTerrain();
            }
            foreach (var building in State.Buildings)
            {
                var display = DisplayState(building);
                if (shownModels.TryGetValue(building, out var previous) && previous != display) views.Refresh(building);
                shownModels[building] = display;
            }
            if (OutlineClosed) UpdateExpansionQuote();
            else if (!EditingDefenses) RefreshDefenseDrawing();
            hud.RefreshEconomy();
        }

        public void BeginBuild(BuildingDefinition definition)
        {
            var problem = State.BuildBlock(definition);
            if (problem != null) { SetStatus(problem, true); return; }
            BeginPreview(definition, null);
        }

        public void BeginMove()
        {
            if (Selected?.Definition.id == "gate")
            {
                BeginDefenseMode(false);
                return;
            }
            var problem = State.MoveBlock(Selected);
            if (problem != null) { SetStatus(problem, true); return; }
            BeginPreview(Selected.Definition, Selected);
        }

        void BeginPreview(BuildingDefinition definition, PlacedBuilding original)
        {
            preview = definition;
            moving = original;
            turn = original?.Turn ?? DefaultBuildTurn;
            views.Select(null);
            views.BeginPreview(definition, original);
            views.HidePreview(true);
            SetStatus(original == null ? "Choose a tile to build." : "Choose a new location.");
            RefreshGrid();
            hud.EnterPreview();
        }

        public void Rotate(int direction) { if (IsPreviewing) turn = (turn + direction) & 3; }

        public void CancelPreview()
        {
            if (!IsPreviewing) return;
            EndPreview();
            views.Select(Selected);
            SetStatus("Placement canceled.");
            hud.Refresh();
        }

        void EndPreview()
        {
            preview = null;
            moving = null;
            views.ClearPreview();
            RefreshGrid();
        }

        void CommitPreview(Vector2Int anchor)
        {
            StepSimulation();
            var building = moving;
            string problem = building == null
                ? State.Place(preview, anchor, turn, State.SimulatedAt, out building)
                : State.Move(building, anchor, turn);
            if (problem != null) { SetStatus(problem, true); return; }
            bool moved = moving != null;
            if (!moved) views.Sync(State);
            shownModels[building] = DisplayState(building);
            EndPreview();
            Select(building);
            SaveState();
            hud.PlayPlacement();
            SetStatus(moved ? $"{building.Definition.title} moved." :
                building.PendingLevel != 0 ? $"Building {building.Definition.title}." : $"{building.Definition.title} built.");
        }

        public void Upgrade()
        {
            if (Selected == null) return;
            StepSimulation();
            string problem = State.Upgrade(Selected, State.SimulatedAt);
            if (problem != null) { SetStatus(problem, true); return; }
            SyncCompleted();
            SaveState();
            SetStatus(Selected.PendingLevel != 0 ? $"Upgrading {Selected.Definition.title}." :
                $"{Selected.Definition.title} reached level {Selected.Level}.");
        }

        public void ToggleProduction()
        {
            StepSimulation();
            if (Selected == null || !State.SetProductionPaused(Selected, !Selected.ProductionPaused)) return;
            hud.RefreshEconomy();
            SaveState();
        }

        public void SetProcessorLimits(PlacedBuilding building, int output, int reserve)
        {
            StepSimulation();
            if (!State.SetProcessorLimits(building, output, reserve)) return;
            hud.RefreshEconomy();
            SaveState();
        }

        public void Select(PlacedBuilding building)
        {
            Selected = building;
            views.Select(building);
            hud.SelectionChanged();
        }

        public void FocusSelection()
        {
            var building = Selected ?? State.Castle;
            controls.Focus(WorldGrid.Center(building.Anchor, building.Size));
        }

        internal void OpenWorld()
        {
            if (SaveState()) GameScenes.Open(GameScenes.World);
        }

        internal void FocusConstruction(PlacedBuilding building) =>
            controls.Focus(WorldGrid.Center(building.Anchor, building.Size));

        public void SetPlayerLevel(int level)
        {
            long previous = State.PlayerXp;
            State.SetPlayerLevel(level);
            if (State.PlayerXp == previous) return;
            hud.RefreshEconomy();
            SaveState();
        }

        internal void AcceptQuest(QuestKind kind)
        {
            StepSimulation();
            if (!State.AcceptQuest(kind)) return;
            hud.RefreshEconomy();
            SaveState();
        }

        internal void SetKingdomTax(TaxRate rate)
        {
            StepSimulation();
            if (!State.SetTaxRate(rate)) return;
            hud.RefreshEconomy();
            SaveState();
        }

        internal void BuyMarketBundle(Resource resource)
        {
            StepSimulation();
            if (!State.BuyMaterials(resource)) return;
            hud.RefreshEconomy();
            SaveState();
        }

        public void ToggleGrid()
        {
            if (EditingDefenses) return;
            if (IsPreviewing) views.ClearPreview();
            LayoutView = !LayoutView;
            views.SetLayout(LayoutView);
            if (IsPreviewing)
            {
                views.BeginPreview(preview, moving);
                views.HidePreview(true);
            }
            RefreshGrid();
            hud.Refresh();
        }

        public bool GridShown => gridLines && gridLines.activeSelf;
        public string PreviewTitle => preview?.title;
        public Vector2Int PreviewSize => preview?.Size(turn) ?? Vector2Int.zero;
        public bool Moving => moving != null;

        void RefreshGrid() => gridLines.SetActive(LayoutView || IsPreviewing || EditingDefenses);

        void SetStatus(string message, bool error = false)
        {
            if (Status == message && StatusError == error) return;
            Status = message;
            StatusError = error;
            hud.RefreshStatus();
        }
    }
}
