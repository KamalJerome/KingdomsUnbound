using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Kingdoms
{
    internal sealed class BuildingViews : IDisposable
    {
        readonly Dictionary<PlacedBuilding, GameObject> models = new();
        readonly Dictionary<Collider, PlacedBuilding> owners = new();
        readonly Dictionary<PlacedBuilding, Vector3> workMarkers = new();
        readonly KingdomCatalog catalog;
        readonly Settlement state;
        readonly Transform root;
        readonly Material ghostMaterial;
        readonly Material outlineMaterial;
        readonly GameObject footprint;
        readonly SelectionOutline selection;
        readonly LayoutViews layout;
        bool solidPerimeter;
        PlacedBuilding selected;
        GameObject ghost;
        PlacedBuilding movingPreview;
        readonly List<(Renderer renderer, Material[] materials, ShadowCastingMode shadows, bool receives,
            MaterialPropertyBlock properties)> moveRenderers = new();
        readonly List<Collider> moveColliders = new();
        LODGroup[] previewLods = Array.Empty<LODGroup>();

        public BuildingViews(Transform parent, KingdomCatalog catalog, Settlement state, Material preview, Material overlay)
        {
            this.catalog = catalog;
            this.state = state;
            root = new GameObject("Placed Buildings").transform;
            root.SetParent(parent);
            ghostMaterial = new Material(preview);
            outlineMaterial = new Material(overlay);
            footprint = Create("Footprint", null, true);
            footprint.GetComponent<Renderer>().sharedMaterial = outlineMaterial;
            footprint.SetActive(false);
            selection = new SelectionOutline(overlay);
            layout = new LayoutViews(root, catalog);
        }

        public void SetLayout(bool visible, bool keepPerimeter = false)
        {
            if (layout.Visible == visible && solidPerimeter == keepPerimeter) return;
            solidPerimeter = keepPerimeter;
            layout.SetVisible(visible);
            if (visible) selection.Show(null);
            foreach (var (building, model) in models)
            {
                bool tile = UsesLayout(building);
                if (tile) layout.Replace(building, model);
                else layout.Remove(building);
                model.SetActive(!tile);
            }
            if (!visible && selected != null) selection.Show(models[selected]);
        }

        bool UsesLayout(PlacedBuilding building) =>
            layout.Visible && (!solidPerimeter || building.Definition.copies != CopyRule.Perimeter);

        public void Sync(Settlement settlement)
        {
            foreach (var building in settlement.Buildings)
            {
                if (models.ContainsKey(building)) continue;
                Add(building);
            }
        }

        public void Refresh(PlacedBuilding building)
        {
            Remove(building);
            Add(building);
            if (!layout.Visible && selected == building) selection.Show(models[building]);
        }

        public void SyncPerimeter()
        {
            var old = new List<PlacedBuilding>();
            foreach (var building in models.Keys)
                if (building.Definition.copies == CopyRule.Perimeter) old.Add(building);
            foreach (var building in old) Remove(building);
            foreach (var building in state.Buildings)
                if (building.Definition.copies == CopyRule.Perimeter) Add(building);
            if (!layout.Visible && selected != null && models.TryGetValue(selected, out var model)) selection.Show(model);
        }

        void Remove(PlacedBuilding building)
        {
            if (!models.Remove(building, out var model)) return;
            if (selected == building) selection.Show(null);
            foreach (var collider in model.GetComponentsInChildren<Collider>(true)) owners.Remove(collider);
            workMarkers.Remove(building);
            layout.Remove(building);
            model.SetActive(false);
            UnityEngine.Object.Destroy(model);
        }

        void Add(PlacedBuilding building)
        {
            bool working = building.PendingLevel != 0 || state.DefenseJobFor(building) != null;
            var work = working ? catalog.ConstructionArt(building.Definition.footprint) : default;
            bool half = working && building.Definition.id == "wall_end" && !work.model;
            if (half) work = catalog.ConstructionArt(new Vector2Int(2, 2));
            var prefab = work.model ? work.model : building.Definition.Model(building.Level);
            var model = Create(building.Definition.title, prefab, false);
            if (half && work.model) model.transform.localScale = new Vector3(.5f, 1, 1);
            models[building] = model;
            Pose(model, prefab, building.Anchor, building.Size, building.Turn,
                work.model ? 0 : building.Definition.grassHeight);
            if (working)
            {
                float top = model.transform.position.y;
                foreach (var renderer in model.GetComponentsInChildren<Renderer>())
                {
                    if (work.material) renderer.sharedMaterial = work.material;
                    top = Mathf.Max(top, renderer.bounds.max.y);
                    if (work.model && renderer is MeshRenderer && renderer.TryGetComponent<MeshFilter>(out var mesh) &&
                        mesh.sharedMesh && !renderer.TryGetComponent<Collider>(out _))
                    {
                        var box = renderer.gameObject.AddComponent<BoxCollider>();
                        box.center = mesh.sharedMesh.bounds.center;
                        box.size = mesh.sharedMesh.bounds.size;
                    }
                }
                var point = WorldGrid.Center(building.Anchor, building.Size);
                point.y = top + .38f;
                workMarkers[building] = point;
            }
            else workMarkers.Remove(building);
            foreach (var collider in model.GetComponentsInChildren<Collider>()) owners[collider] = building;
            if (UsesLayout(building))
            {
                layout.Replace(building, model);
                model.SetActive(false);
            }
        }

        public bool TryGetWorkMarker(PlacedBuilding building, out Vector3 point) => workMarkers.TryGetValue(building, out point);

        public Vector3 TopPoint(PlacedBuilding building)
        {
            var point = WorldGrid.Center(building.Anchor, building.Size);
            if (UsesLayout(building)) return point + Vector3.up * .35f;
            if (models.TryGetValue(building, out var model))
            {
                var lod = model.GetComponent<LODGroup>();
                var renderers = lod ? lod.GetLODs()[0].renderers : model.GetComponentsInChildren<Renderer>();
                foreach (var renderer in renderers)
                    if (renderer) point.y = Mathf.Max(point.y, renderer.bounds.max.y);
            }
            return point + Vector3.up * .24f;
        }

        void Move(PlacedBuilding building) =>
            Pose(models[building], building.Definition.Model(building.Level), building.Anchor, building.Size, building.Turn,
                building.Definition.grassHeight);

        public PlacedBuilding Pick(Ray ray)
        {
            return !layout.Visible && Physics.Raycast(ray, out var hit, 150f) &&
                owners.TryGetValue(hit.collider, out var owner) ? owner : null;
        }

        public void Select(PlacedBuilding building)
        {
            selected = building;
            layout.Select(building);
            if (!layout.Visible) selection.Show(building == null ? null : models[building]);
        }

        public void BeginPreview(BuildingDefinition definition, PlacedBuilding original)
        {
            ClearPreview();
            movingPreview = original;
            if (layout.Visible)
            {
                layout.BeginPreview(definition, original);
                return;
            }
            ghost = original == null ? Create("Building Preview", definition.Model(1), true) : models[original];
            if (original != null)
            {
                foreach (var collider in ghost.GetComponentsInChildren<Collider>(true))
                {
                    if (!collider.enabled) continue;
                    moveColliders.Add(collider);
                    collider.enabled = false;
                }
            }
            previewLods = ghost.GetComponentsInChildren<LODGroup>();
            foreach (var group in previewLods)
                if (group.enabled) group.ForceLOD(0);
            foreach (var renderer in ghost.GetComponentsInChildren<Renderer>())
            {
                var originalMaterials = renderer.sharedMaterials;
                if (original != null)
                {
                    MaterialPropertyBlock properties = null;
                    if (renderer.HasPropertyBlock())
                    {
                        properties = new MaterialPropertyBlock();
                        renderer.GetPropertyBlock(properties);
                        renderer.SetPropertyBlock(null);
                    }
                    moveRenderers.Add((renderer, originalMaterials, renderer.shadowCastingMode, renderer.receiveShadows, properties));
                }
                var materials = new Material[originalMaterials.Length];
                Array.Fill(materials, ghostMaterial);
                renderer.sharedMaterials = materials;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
        }

        public void DrawPreview(BuildingDefinition definition, int level, Vector2Int anchor, int turn, bool valid)
        {
            var size = definition.Size(turn);
            if (layout.Visible)
            {
                layout.DrawPreview(anchor, size, valid);
                return;
            }
            Pose(ghost, definition.Model(level), anchor, size, turn, definition.grassHeight);
            PoseOverlay(footprint, anchor, size, .025f);
            Color color = valid ? new Color(.35f, .95f, .48f, .48f) : new Color(1f, .26f, .23f, .57f);
            ghostMaterial.SetColor("_BaseColor", color);
            outlineMaterial.SetColor("_BaseColor", new Color(color.r, color.g, color.b, .64f));
            HidePreview(false);
        }

        public void HidePreview(bool hide)
        {
            if (layout.Visible)
            {
                layout.HidePreview(hide);
                return;
            }
            if (ghost) ghost.SetActive(!hide);
            footprint.SetActive(!hide && ghost);
        }

        public void ClearPreview()
        {
            if (layout.Visible)
            {
                layout.ClearPreview();
                if (movingPreview != null)
                {
                    Move(movingPreview);
                    layout.Replace(movingPreview, models[movingPreview]);
                    movingPreview = null;
                }
                return;
            }
            var previewModel = ghost;
            ghost = null;
            footprint.SetActive(false);
            if (previewModel && movingPreview == null)
            {
                previewModel.SetActive(false);
                UnityEngine.Object.Destroy(previewModel);
            }
            else if (previewModel)
            {
                foreach (var (renderer, materials, shadows, receives, properties) in moveRenderers)
                {
                    renderer.sharedMaterials = materials;
                    renderer.shadowCastingMode = shadows;
                    renderer.receiveShadows = receives;
                    renderer.SetPropertyBlock(properties);
                }
                foreach (var collider in moveColliders) collider.enabled = true;

                // The committed grid state is unchanged on cancel and updated on confirm.
                Move(movingPreview);
                previewModel.SetActive(true);
                foreach (var group in previewLods)
                    if (group.enabled && group.gameObject.activeInHierarchy) group.ForceLOD(-1);
            }
            movingPreview = null;
            moveRenderers.Clear();
            moveColliders.Clear();
            previewLods = Array.Empty<LODGroup>();
        }

        GameObject Create(string label, GameObject prefab, bool nonInteractive)
        {
            var model = prefab ? UnityEngine.Object.Instantiate(prefab) : GameObject.CreatePrimitive(PrimitiveType.Cube);
            model.name = label;
            model.transform.SetParent(root, false);
            if (nonInteractive)
                foreach (var collider in model.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
            return model;
        }

        void Pose(GameObject model, GameObject prefab, Vector2Int anchor, Vector2Int size, int turn, float grassHeight)
        {
            Vector3 center = WorldGrid.Center(anchor, size);
            if (!prefab)
            {
                var footprintSize = (turn & 1) == 0 ? size : new Vector2Int(size.y, size.x);
                model.transform.localScale = new Vector3(footprintSize.x * .94f, 2.1f, footprintSize.y * .94f);
                model.transform.SetPositionAndRotation(center + Vector3.up * 1.05f, Quaternion.Euler(0, turn * 90, 0));
                if (model != ghost)
                {
                    var block = new MaterialPropertyBlock();
                    block.SetColor("_BaseColor", new Color(.49f, .32f, .22f));
                    model.GetComponent<Renderer>().SetPropertyBlock(block);
                }
                return;
            }

            // Let the continuous meadow cover each grass base while keeping the raised details.
            // A small inset keeps the two surfaces from flickering where they meet.
            float height = grassHeight > 0 ? -grassHeight - .003f : .002f;
            model.transform.SetPositionAndRotation(center + Vector3.up * height,
                Quaternion.Euler(0, turn * 90, 0) * prefab.transform.rotation);
        }

        static void PoseOverlay(GameObject overlay, Vector2Int anchor, Vector2Int size, float height)
        {
            overlay.transform.position = WorldGrid.Center(anchor, size) + Vector3.up * height;
            overlay.transform.localScale = new Vector3(size.x - .05f, .014f, size.y - .05f);
        }

        public void Dispose()
        {
            layout.Dispose();
            if (root)
            {
                root.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(root.gameObject);
            }
            UnityEngine.Object.Destroy(ghostMaterial);
            UnityEngine.Object.Destroy(outlineMaterial);
            selection.Dispose();
        }
    }
}
