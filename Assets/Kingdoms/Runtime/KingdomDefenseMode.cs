using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Kingdoms
{
    public sealed partial class KingdomGame
    {
        enum DefenseMode { None, Expand, MoveGate }
        DefenseMode defenseMode;
        DefenseDrawing defenseDrawing;
        readonly List<Vector2Int> defenseCorners = new();
        bool outlineClosed;
        PerimeterPlan draft;
        DefenseQuote expansionQuote;
        Vector2Int? draftCursor;
        DefensePiece? gateCursor;
        int displayedPerimeterRevision;

        public bool EditingDefenses => defenseMode != DefenseMode.None;
        internal bool DrawingWalls => defenseMode == DefenseMode.Expand;
        internal bool CanUndoWallCorner => defenseCorners.Count > 0;
        internal bool OutlineClosed => outlineClosed;
        internal DefenseQuote ExpansionQuote => expansionQuote;
        internal string DefenseMessage { get; private set; }

        internal void FocusExpansion(PerimeterPlan plan)
        {
            var center = plan.Bounds.center;
            controls.Focus(new Vector3(center.x, 0, WorldGrid.Side - center.y));
        }

        internal bool BeginDefenseMode(bool expand)
        {
            if (State.ExpansionBlock() != null) return false;
            if (IsPreviewing) CancelPreview();
            if (EditingDefenses) ExitDefenseMode();
            Select(null);
            defenseMode = expand ? DefenseMode.Expand : DefenseMode.MoveGate;
            DefenseMessage = expand ? "Click a corner to begin the new perimeter." : "Click a highlighted six-tile wall span to move the Gate.";
            views.SetLayout(true, true);
            RefreshDefenseTerrain();
            RefreshGrid();
            hud.EnterDefenseMode();
            return true;
        }

        internal void ExitDefenseMode()
        {
            if (!EditingDefenses) return;
            defenseMode = DefenseMode.None;
            outlineClosed = false;
            defenseCorners.Clear();
            draft = null;
            draftCursor = null;
            gateCursor = null;
            views.SetLayout(LayoutView);
            RefreshDefenseTerrain();
            RefreshGrid();
            RefreshDefenseDrawing();
            hud.Refresh();
        }

        internal void UndoWallCorner()
        {
            if (!DrawingWalls || defenseCorners.Count == 0) return;
            if (!outlineClosed) defenseCorners.RemoveAt(defenseCorners.Count - 1);
            outlineClosed = false;
            draft = null;
            draftCursor = null;
            DefenseMessage = defenseCorners.Count == 0 ? "Click a corner to begin the new perimeter." :
                "Click to add a corner. Click the first corner to close the loop.";
            RefreshDefenseDrawing();
            hud.RefreshDefenseHud();
        }

        internal void CommitWallOutline()
        {
            if (!DrawingWalls || !outlineClosed) return;
            StepSimulation();
            string problem = State.ExpandWalls(defenseCorners, State.SimulatedAt);
            if (problem != null)
            {
                UpdateExpansionQuote();
                return;
            }
            ExitDefenseMode();
            SyncCompleted();
            SaveState();
        }

        internal void StartDefenseUpgrade(DefenseWork kind)
        {
            StepSimulation();
            if (State.UpgradeDefense(kind, State.SimulatedAt) != null) return;
            SyncCompleted();
            SaveState();
        }

        internal void StartMoat()
        {
            StepSimulation();
            if (State.BuildMoat(State.SimulatedAt) != null) return;
            SyncCompleted();
            hud.Refresh();
            SaveState();
        }

        void DriveDefenseInput(Mouse mouse, Keyboard keys, bool overUi)
        {
            if (keys?.escapeKey.wasPressedThisFrame == true || mouse?.rightButton.wasPressedThisFrame == true)
            {
                ExitDefenseMode();
                return;
            }
            if (overUi || mouse == null || outlineClosed) return;
            var ray = view.ScreenPointToRay(mouse.position.ReadValue());
            if (!new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float distance)) return;
            var point = ray.GetPoint(distance);
            bool click = mouse.leftButton.wasPressedThisFrame;
            if (DrawingWalls)
            {
                var snapped = new Vector2Int(Mathf.RoundToInt(point.x), Mathf.RoundToInt(WorldGrid.Side - point.z));
                if (defenseCorners.Count > 0 && CornerTouchesOpenGround(snapped))
                {
                    var last = defenseCorners[defenseCorners.Count - 1];
                    var delta = snapped - last;
                    if (Mathf.Abs(delta.x) >= Mathf.Abs(delta.y)) snapped.y = last.y;
                    else snapped.x = last.x;
                }
                Vector2Int? cursor = CornerTouchesOpenGround(snapped) ? snapped : null;
                if (draftCursor != cursor)
                {
                    draftCursor = cursor;
                    RefreshDefenseDrawing();
                }
                if (click) AddDefenseCorner(snapped);
                return;
            }

            var candidates = State.Perimeter.GateSockets;
            float nearest = 2.25f * 2.25f;
            DefensePiece? found = null;
            foreach (var socket in candidates)
            {
                var center = WorldGrid.Center(socket.Anchor, PerimeterPlan.Footprint(socket));
                float offset = (center - point).sqrMagnitude;
                if (offset >= nearest) continue;
                nearest = offset;
                found = socket;
            }
            if (!Nullable.Equals(found, gateCursor))
            {
                gateCursor = found;
                RefreshDefenseDrawing();
            }
            if (!click || !found.HasValue) return;
            string gateProblem = State.MoveGate(found.Value);
            if (gateProblem == null)
            {
                ExitDefenseMode();
                SyncCompleted();
                SaveState();
            }
            else
            {
                DefenseMessage = gateProblem;
                hud.RefreshDefenseHud();
            }
        }

        internal void AddDefenseCorner(Vector2Int point)
        {
            if (!DrawingWalls || outlineClosed) return;
            if (!PerimeterPlan.CanDraw(point) || !CornerTouchesOpenGround(point))
                DefenseMessage = "Choose a corner on open ground inside the playable landscape.";
            else if (defenseCorners.Count > 0 && point == defenseCorners[defenseCorners.Count - 1]) return;
            else if (defenseCorners.Count > 1 && point == defenseCorners[0])
            {
                outlineClosed = true;
                UpdateExpansionQuote();
                return;
            }
            else if (defenseCorners.Count >= 88) DefenseMessage = "This outline has too many corners.";
            else
            {
                defenseCorners.Add(point);
                DefenseMessage = "Click to add a corner. Click the first corner to close the loop.";
            }
            RefreshDefenseDrawing();
            hud.RefreshDefenseHud();
        }

        internal void UpdateExpansionQuote()
        {
            if (!outlineClosed) return;
            expansionQuote = State.QuoteExpansion(defenseCorners, out draft);
            DefenseMessage = expansionQuote.Problem ?? "Review the quote, then build the new perimeter.";
            RefreshDefenseDrawing();
            hud.RefreshDefenseHud();
        }

        void RefreshDefenseDrawing()
        {
            if (DrawingWalls)
            {
                var cursor = outlineClosed ? defenseCorners[0] : draftCursor;
                var castleCenter = State.Castle.Anchor + State.Castle.Size / 2;
                var pieces = draft?.Pieces ?? PerimeterPlan.PreviewPieces(defenseCorners, cursor, castleCenter, State.Perimeter.Gate);
                if (!outlineClosed && pieces.Count == 0 &&
                    (defenseCorners.Count == 1 ? defenseCorners[0] : cursor) is Vector2Int origin &&
                    PerimeterPlan.CanDraw(origin) && CornerTouchesOpenGround(origin)) defenseDrawing.DrawOrigin(origin);
                else
                {
                    var visiblePieces = pieces.Where(FitsTerrain).ToArray();
                    MoatPlan trench = null;
                    if (State.HasMoat && draft != null) MoatPlan.TryCreate(draft, out trench);
                    defenseDrawing.DrawPieces(visiblePieces, outlineClosed ? expansionQuote.CanStart : visiblePieces.Length == pieces.Count,
                        trench?.Sections);
                }
            }
            else if (EditingDefenses && gateCursor is DefensePiece socket)
            {
                var problem = State.QuoteGateMove(socket, out var plan);
                MoatPlan trench = null;
                if (problem == null && State.HasMoat) MoatPlan.TryCreate(plan, out trench);
                defenseDrawing.DrawPieces(new[] { socket }, problem == null, trench == null ? null : new[] { trench.Bridge });
            }
            else defenseDrawing.Hide();
        }

        static bool CornerTouchesOpenGround(Vector2Int point) => KingdomTerrain.AllowsExpansion(point) ||
            KingdomTerrain.AllowsExpansion(point - Vector2Int.right) ||
            KingdomTerrain.AllowsExpansion(point - Vector2Int.up) ||
            KingdomTerrain.AllowsExpansion(point - Vector2Int.one);

        static bool FitsTerrain(DefensePiece piece)
        {
            foreach (var cell in new RectInt(piece.Anchor, PerimeterPlan.Footprint(piece)).allPositionsWithin)
                if (!KingdomTerrain.AllowsExpansion(cell)) return false;
            return true;
        }

        void RefreshDefenseTerrain()
        {
            defenseDrawing.SetGrid(State, DrawingWalls);
            controls.SetTerritoryBounds(DrawingWalls ? PerimeterPlan.DrawingBounds : State.Grid.Bounds);
        }
    }
}
