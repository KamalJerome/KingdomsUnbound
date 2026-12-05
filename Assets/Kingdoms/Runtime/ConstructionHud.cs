using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Kingdoms
{
    public sealed partial class KingdomHud
    {
        const int ConstructionSidebarSpace = 212;
        const int ConstructionWidth = 200, SlotHeight = 65, SlotStride = 70;
        readonly List<ConstructionSlot> constructionSlots = new();
        RectTransform constructionPanel, constructionViewport, constructionContent, workMarkers;
        TextMeshProUGUI playerLevelText, slotCount;
        ScrollRect constructionScroll;
        Scrollbar constructionScrollbar;

        sealed class ConstructionSlot
        {
            public RectTransform Row, Fill, Marker, MarkerFill;
            public RawImage Hero;
            public TextMeshProUGUI Title, Target, Timer, Available;
            public PlacedBuilding Building;
            public DefenseJob Defense;
            public int TargetLevel;
            public int RemainingSeconds = -1;
            public double LastClick = double.NegativeInfinity;
        }

        void BuildConstructionPanel(RectTransform root)
        {
            var center = new Vector2(.5f, .5f);
            workMarkers = Rect(root, "Construction World Markers", center, Vector2.zero, Vector2.zero);
            workMarkers.SetAsFirstSibling();

            constructionPanel = Panel(root, "Constructions", TopRight, new(-24, -22), new(ConstructionWidth, 50));
            Fill(Rect(constructionPanel, "Title Ribbon", TopLeft, new(2, -2), new(ConstructionWidth - 4, 32)), Wine, false);
            Label(constructionPanel, "Constructions", 20, 10, 2, 146, 31, Cream, true, true);
            slotCount = Label(constructionPanel, "", 14, 149, 2, 41, 31, Cream, false, true);
            slotCount.alignment = TextAlignmentOptions.MidlineRight;

            var scroll = Rect(constructionPanel, "Construction Scroll", TopLeft, new(8, -40), new(176, 0));
            constructionScroll = scroll.gameObject.AddComponent<ScrollRect>();
            constructionViewport = Rect(scroll, "Viewport", TopLeft, Vector2.zero, scroll.sizeDelta);
            Fill(constructionViewport, Color.clear, true);
            constructionViewport.gameObject.AddComponent<RectMask2D>();
            constructionContent = Rect(constructionViewport, "Slots", TopLeft, Vector2.zero, constructionViewport.sizeDelta);
            constructionScroll.viewport = constructionViewport;
            constructionScroll.content = constructionContent;
            constructionScroll.horizontal = false;
            constructionScroll.movementType = ScrollRect.MovementType.Clamped;
            constructionScroll.inertia = false;
            constructionScroll.scrollSensitivity = SlotStride / 2f;
            var track = Rect(constructionPanel, "Construction Scrollbar", TopLeft, new(188, -40), new(5, 0));
            Fill(track, Dark, true);
            var sliding = Rect(track, "Sliding Area", TopLeft, Vector2.zero, Vector2.zero);
            sliding.anchorMin = Vector2.zero;
            sliding.anchorMax = Vector2.one;
            sliding.offsetMin = sliding.offsetMax = Vector2.zero;
            var handle = Rect(sliding, "Handle", TopLeft, Vector2.zero, Vector2.zero);
            var thumb = Fill(handle, Gold, true);
            constructionScrollbar = track.gameObject.AddComponent<Scrollbar>();
            constructionScrollbar.handleRect = handle;
            constructionScrollbar.targetGraphic = thumb;
            constructionScrollbar.direction = Scrollbar.Direction.BottomToTop;
            constructionScroll.verticalScrollbar = constructionScrollbar;
            constructionScroll.verticalNormalizedPosition = 1;
        }

        ConstructionSlot AddConstructionSlot(int index)
        {
            var slot = new ConstructionSlot();
            var button = Button(constructionContent, null, 0, index * SlotStride, 176, SlotHeight, () =>
            {
                if (slot.Defense == null && (slot.Building == null || slot.Building.PendingLevel == 0)) return;
                double now = Time.unscaledTimeAsDouble;
                if (now - slot.LastClick <= .35)
                {
                    if (slot.Defense?.Plan is PerimeterPlan plan)
                        game.FocusExpansion(plan);
                    else if (slot.Defense?.Kind == DefenseWork.Moat)
                        game.FocusExpansion(game.State.Perimeter);
                    else game.FocusConstruction(slot.Building);
                    slot.LastClick = double.NegativeInfinity;
                }
                else slot.LastClick = now;
            });
            button.name = $"Construction Slot {index + 1}";
            slot.Row = (RectTransform)button.transform;
            slot.Hero = ImageAt(slot.Row, "Upcoming Hero", 4, 5, 63, 55);
            slot.Title = Label(slot.Row, "", 15, 65, 4, 105, 23, Cream, true, true);
            slot.Available = Label(slot.Row, "Available", 15, 0, 0, 176, SlotHeight, Cream, true, true);
            slot.Available.alignment = TextAlignmentOptions.Center;
            slot.Available.gameObject.SetActive(false);
            slot.Title.overflowMode = TextOverflowModes.Ellipsis;
            slot.Target = Label(slot.Row, "", 14, 65, 26, 65, 20, Muted, false, true);
            slot.Timer = Label(slot.Row, "", 14, 121, 26, 49, 20, Cream, false, true);
            slot.Timer.alignment = TextAlignmentOptions.MidlineRight;
            slot.Fill = ProgressBar(slot.Row, 65, 48, 105, 7);
            slot.Marker = Rect(workMarkers, $"Construction Marker {index + 1}", new(.5f, .5f), Vector2.zero, new(54, 7));
            slot.MarkerFill = ProgressBar(slot.Marker, 0, 0, 54, 7);
            slot.Marker.gameObject.SetActive(false);
            constructionSlots.Add(slot);
            return slot;
        }

        static RectTransform ProgressBar(RectTransform parent, int x, int y, int width, int height)
        {
            var track = Rect(parent, "Progress Track", TopLeft, new(x, -y), new(width, height));
            Fill(track, Ink, false);
            var fill = Rect(track, "Progress Fill", TopLeft, new(1, -1), Vector2.zero);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(0, 1);
            fill.offsetMin = new Vector2(1, 1);
            fill.offsetMax = new Vector2(0, -1);
            Fill(fill, Gold, false);
            return fill;
        }

        static void SetProgress(RectTransform fill, float amount)
        {
            fill.gameObject.SetActive(amount > 0);
            fill.anchorMax = new Vector2(amount, 1);
        }

        void RefreshConstructionJobs()
        {
            var state = game.State;
            int capacity = state.ConstructionSlots;
            var jobs = state.Buildings.Where(building => building.PendingLevel != 0)
                .Select(building => (building, defense: (DefenseJob)null, start: building.ReadyAt - building.WorkDuration))
                .Concat(state.DefenseJobs.Select(job => (
                    building: job.Kind == DefenseWork.Moat ? null :
                        state.DefenseRepresentative(job.Kind == DefenseWork.Expansion ? DefenseWork.Walls : job.Kind),
                    defense: job, start: job.ReadyAt - job.Duration)))
                .OrderBy(job => job.start).ToArray();
            slotCount.text = $"{jobs.Length}/{capacity}";
            int slots = Mathf.Max(capacity, jobs.Length);
            int visibleHeight = Mathf.Min(3, slots) * SlotStride - (SlotStride - SlotHeight);
            constructionViewport.sizeDelta = new Vector2(176, visibleHeight);
            constructionContent.sizeDelta = new Vector2(176, slots * SlotStride - (SlotStride - SlotHeight));
            ((RectTransform)constructionScrollbar.transform).sizeDelta = new Vector2(5, visibleHeight);
            constructionScrollbar.gameObject.SetActive(slots > 3);
            constructionPanel.sizeDelta = new Vector2(ConstructionWidth, 48 + visibleHeight);
            ((RectTransform)constructionPanel.Find("Dark Inset")).sizeDelta = constructionPanel.sizeDelta - new Vector2(4, 4);
            constructionScroll.vertical = slots > 3;
            if (slots <= 3) constructionScroll.verticalNormalizedPosition = 1;

            for (int i = 0; i < Mathf.Max(slots, constructionSlots.Count); i++)
            {
                var slot = i < constructionSlots.Count ? constructionSlots[i] : AddConstructionSlot(i);
                slot.Row.gameObject.SetActive(i < slots);
                var (job, defense, _) = i < jobs.Length ? jobs[i] : default;
                bool active = job != null || defense != null;
                bool moat = defense?.Kind == DefenseWork.Moat;
                int target = defense?.Level ?? job?.PendingLevel ?? 0;
                if (slot.Building == job && slot.Defense == defense && slot.TargetLevel == target &&
                    (active || slot.Available.gameObject.activeSelf)) continue;
                slot.Building = job;
                slot.Defense = defense;
                slot.TargetLevel = target;
                slot.LastClick = double.NegativeInfinity;
                slot.RemainingSeconds = -1;
                slot.Title.text = defense != null ? DefenseName(defense.Kind) : job?.Definition.title ?? "";
                slot.Available.gameObject.SetActive(!active);
                slot.Target.text = active && !moat ? $"Level {target}" : "";
                slot.Timer.text = "";
                slot.Fill.parent.gameObject.SetActive(active);
                slot.Marker.gameObject.SetActive(false);
                Texture2D hero = null;
                var definition = moat ? state.MoatDefinition : job?.Definition;
                if (definition != null)
                {
                    int tier = definition.Tier(target) - 1;
                    var previews = definition.heroPreviews;
                    if (tier < previews.Length) hero = previews[tier];
                }
                ShowArt(slot.Hero, hero, 63, 55);
            }
        }

        internal void UpdateConstructionProgress(Camera worldCamera, bool showMarkers)
        {
            double now = game.Now;
            foreach (var slot in constructionSlots)
            {
                var job = slot.Building;
                if (job == null && slot.Defense == null) continue;
                double readyAt = slot.Defense?.ReadyAt ?? job.ReadyAt;
                float amount = slot.Defense == null ? job.WorkProgress(now) :
                    Mathf.Clamp01(1 - (float)((readyAt - now) / slot.Defense.Duration));
                SetProgress(slot.Fill, amount);
                int remaining = Mathf.Max(0, Mathf.CeilToInt((float)(readyAt - now)));
                if (slot.RemainingSeconds != remaining)
                {
                    slot.RemainingSeconds = remaining;
                    slot.Timer.text = $"{remaining}s";
                }
                if (showMarkers && TryGetConstructionMarker(slot, out var point, out var size))
                {
                    var viewport = MarkerViewport(worldCamera, point, size);
                    if (viewport.z > 0 && viewport.x > 0 && viewport.x < 1 && viewport.y > 0 && viewport.y < 1)
                    {
                        var screen = worldCamera.ViewportToScreenPoint(viewport);
                        var uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
                        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(workMarkers, screen, uiCamera, out var local))
                        {
                            slot.Marker.anchoredPosition = local + Vector2.up * 5;
                            SetProgress(slot.MarkerFill, amount);
                            slot.Marker.gameObject.SetActive(true);
                            continue;
                        }
                    }
                }
                slot.Marker.gameObject.SetActive(false);
            }
        }

        bool TryGetConstructionMarker(ConstructionSlot slot, out Vector3 point, out Vector2Int size)
        {
            if (slot.Building is PlacedBuilding building)
            {
                size = building.Size;
                return game.TryGetWorkMarker(building, out point);
            }
            var gate = game.State.Perimeter.Gate;
            size = PerimeterPlan.Footprint(gate);
            point = WorldGrid.Center(gate.Anchor, size) + Vector3.up;
            return slot.Defense?.Kind == DefenseWork.Moat;
        }

        static Vector3 MarkerViewport(Camera camera, Vector3 center, Vector2Int size)
        {
            var viewport = camera.WorldToViewportPoint(center);
            // Keep the marker above the apparent top of the roof as the camera orbits and tilts.
            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
            {
                var corner = center + new Vector3(x * size.x * .5f, 0, z * size.y * .5f);
                var projected = camera.WorldToViewportPoint(corner);
                if (projected.z > 0) viewport.y = Mathf.Max(viewport.y, projected.y);
            }
            return viewport;
        }
    }
}
