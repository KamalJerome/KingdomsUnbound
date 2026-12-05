using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Kingdoms
{
    internal sealed class LayoutViews : IDisposable
    {
        readonly struct Tile
        {
            public readonly GameObject root;
            public readonly MeshRenderer border, face;
            public readonly Material edge;
            public Tile(GameObject root, MeshRenderer border, MeshRenderer face, Material edge) =>
                (this.root, this.border, this.face, this.edge) = (root, border, face, edge);
        }

        readonly Transform root;
        readonly KingdomCatalog catalog;
        readonly Shader shader;
        readonly Mesh quad;
        readonly Material outline, shell, wire, valid, invalid, plate;
        readonly Dictionary<PlacedBuilding, Tile> pieces = new();
        readonly Dictionary<BuildingCategory, (Material ink, Material edge, Material emblem)> palettes = new();
        readonly Dictionary<Mesh, Mesh> wires = new();
        readonly List<Material> materials = new();
        PlacedBuilding selected;
        Tile preview;

        public bool Visible => root.gameObject.activeSelf;

        public LayoutViews(Transform parent, KingdomCatalog catalog)
        {
            this.catalog = catalog;
            root = new GameObject("Kingdom Layout").transform;
            root.SetParent(parent, false);
            root.gameObject.SetActive(false);
            shader = catalog.layoutShader ? catalog.layoutShader : Shader.Find("Kingdoms/Layout Overlay");
            if (shader == null) throw new InvalidOperationException("Missing kingdom layout shader.");
            quad = new Mesh
            {
                name = "Layout Quad",
                vertices = new[] { new Vector3(-.5f, 0, -.5f), new Vector3(-.5f, 0, .5f),
                    new Vector3(.5f, 0, .5f), new Vector3(.5f, 0, -.5f) },
                uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right },
                triangles = new[] { 0, 1, 2, 0, 2, 3 }
            };
            outline = MakeMaterial(new Color(1f, .91f, .50f, 1), 2994);
            shell = MakeMaterial(new Color(1, 1, .94f, .11f), 3001);
            shell.SetFloat("_Cull", (float)CullMode.Back);
            wire = MakeMaterial(new Color(1, 1, 1, .29f), 3003);
            valid = MakeMaterial(new Color(.35f, .77f, .57f, .76f), 3004);
            invalid = MakeMaterial(new Color(.88f, .28f, .24f, .78f), 3004);
            plate = MakeMaterial(new Color(.17f, .13f, .10f, .93f), 3007, NavigationIcons.Plate);
        }

        public void SetVisible(bool visible) => root.gameObject.SetActive(visible);

        public void Replace(PlacedBuilding building, GameObject model)
        {
            Remove(building);
            var piece = building.Definition.copies == CopyRule.Perimeter
                ? MakePerimeter(model)
                : MakeTile(building.Definition, WorldGrid.Center(building.Anchor, building.Size), building.Size);
            pieces[building] = piece;
            ApplySelection(building);
        }

        public void Remove(PlacedBuilding building)
        {
            if (pieces.Remove(building, out var previous)) Delete(previous.root);
        }

        public void Select(PlacedBuilding building)
        {
            var previous = selected;
            selected = building;
            ApplySelection(previous);
            ApplySelection(selected);
        }

        void ApplySelection(PlacedBuilding building)
        {
            if (building != null && pieces.TryGetValue(building, out var tile) && tile.border)
                tile.border.sharedMaterial = building == selected ? outline : tile.edge;
        }

        public void BeginPreview(BuildingDefinition definition, PlacedBuilding original)
        {
            preview = MakeTile(definition, Vector3.zero, definition.footprint);
            preview.root.name = "Layout Placement Preview";
            preview.root.SetActive(false);
            if (original != null) pieces[original].root.SetActive(false);
        }

        public void DrawPreview(Vector2Int anchor, Vector2Int size, bool allowed)
        {
            PoseTile(preview.root.transform, WorldGrid.Center(anchor, size), size);
            preview.face.sharedMaterial = allowed ? valid : invalid;
            preview.root.SetActive(true);
        }

        public void HidePreview(bool hidden) { if (preview.root) preview.root.SetActive(!hidden); }

        public void ClearPreview()
        {
            Delete(preview.root);
            preview = default;
        }

        Tile MakeTile(BuildingDefinition definition, Vector3 center, Vector2Int size)
        {
            var (ink, edge, emblem) = Palette(definition.category);
            var tile = new GameObject(definition.title + " Footprint");
            tile.transform.SetParent(root, false);
            var border = MeshObject("Tile Border", tile.transform, quad, edge);
            var face = MeshObject("Tile Color", tile.transform, quad, ink);
            MeshObject("Icon Backing", tile.transform, quad, plate);
            MeshObject("Category Emblem", tile.transform, quad, emblem);
            PoseTile(tile.transform, center, size);
            return new Tile(tile, border, face, edge);
        }

        static void PoseTile(Transform tile, Vector3 center, Vector2Int size)
        {
            tile.position = center;
            var border = tile.GetChild(0);
            border.localPosition = Vector3.up * .015f;
            border.localScale = new Vector3(size.x - .075f, 1, size.y - .075f);
            var face = tile.GetChild(1);
            face.localPosition = Vector3.up * .022f;
            face.localScale = new Vector3(size.x - .19f, 1, size.y - .19f);
            float icon = Mathf.Clamp(Mathf.Min(size.x, size.y) * .45f, .9f, 1.5f);
            tile.GetChild(2).localPosition = Vector3.up * .057f;
            tile.GetChild(2).localScale = new Vector3(icon * 1.24f, 1, icon * 1.24f);
            tile.GetChild(3).localPosition = Vector3.up * .064f;
            tile.GetChild(3).localScale = new Vector3(icon * .83f, 1, icon * .83f);
        }

        (Material ink, Material edge, Material emblem) Palette(BuildingCategory category)
        {
            if (palettes.TryGetValue(category, out var palette)) return palette;
            var (color, art) = category switch
            {
                BuildingCategory.Production or BuildingCategory.Processing =>
                    (new Color(.88f, .73f, .30f), catalog.resourcesEmblem),
                BuildingCategory.Military => (new Color(.77f, .37f, .30f), catalog.militaryEmblem),
                BuildingCategory.Economy => (new Color(.54f, .47f, .77f), catalog.economyEmblem),
                BuildingCategory.Engineering => (new Color(.44f, .65f, .54f), catalog.engineeringEmblem),
                BuildingCategory.Research => (new Color(.76f, .58f, .73f), catalog.researchEmblem),
                BuildingCategory.Decorations => (new Color(.47f, .70f, .34f), NavigationIcons.Pennant),
                BuildingCategory.Defense => (new Color(.69f, .70f, .65f), catalog.defensesEmblem),
                _ => (new Color(.34f, .65f, .75f), catalog.civicEmblem)
            };
            var edge = Color.Lerp(color, new Color(.15f, .12f, .09f), .37f);
            color.a = .64f;
            palette = (MakeMaterial(color, 2996), MakeMaterial(edge, 2993),
                MakeMaterial(new Color(1, .92f, .71f), 3008, art));
            palettes.Add(category, palette);
            return palette;
        }

        Tile MakePerimeter(GameObject model)
        {
            var piece = new GameObject(model.name + " Wireframe");
            piece.transform.SetParent(root, false);
            var group = model.GetComponent<LODGroup>();
            var lods = group ? group.GetLODs() : Array.Empty<LOD>();
            var sources = lods.Length == 0 ? model.GetComponentsInChildren<Renderer>(true) : lods[lods.Length - 1].renderers;
            foreach (var source in sources)
            {
                if (!source || !source.TryGetComponent<MeshFilter>(out var filter) || !filter.sharedMesh) continue;
                var hull = MeshObject(source.name, piece.transform, filter.sharedMesh, shell);
                hull.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
                hull.transform.localScale = source.transform.lossyScale;
                var lines = WireMesh(filter.sharedMesh);
                if (lines) MeshObject("White Edges", hull.transform, lines, wire);
            }
            return new Tile(piece, null, null, null);
        }

        Mesh WireMesh(Mesh source)
        {
            if (!source.isReadable) return null;
            if (wires.TryGetValue(source, out var result)) return result;
            var input = source.vertices;
            var remap = new int[input.Length];
            var unique = new Dictionary<Vector3, int>();
            var vertices = new List<Vector3>();
            for (int i = 0; i < input.Length; i++)
            {
                var key = new Vector3(Mathf.Round(input[i].x * 10000), Mathf.Round(input[i].y * 10000),
                    Mathf.Round(input[i].z * 10000));
                if (!unique.TryGetValue(key, out int index))
                {
                    index = vertices.Count;
                    unique.Add(key, index);
                    vertices.Add(input[i]);
                }
                remap[i] = index;
            }
            var edges = new Dictionary<(int a, int b), (Vector3 normal, bool joined, bool crease)>();
            var triangles = source.triangles;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                int a = remap[triangles[i]], b = remap[triangles[i + 1]], c = remap[triangles[i + 2]];
                var normal = Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]).normalized;
                if (normal == Vector3.zero) continue;
                Record(a, b, normal);
                Record(b, c, normal);
                Record(c, a, normal);
            }
            void Record(int a, int b, Vector3 normal)
            {
                var edge = a < b ? (a, b) : (b, a);
                if ((vertices[a] - vertices[b]).sqrMagnitude < .04f) return;
                if (edges.TryGetValue(edge, out var seen))
                    edges[edge] = (seen.normal, true, seen.crease || Vector3.Dot(seen.normal, normal) < .79f);
                else edges.Add(edge, (normal, false, false));
            }
            var indices = new List<int>();
            foreach (var entry in edges)
            {
                if (entry.Value.joined && !entry.Value.crease) continue;
                indices.Add(entry.Key.a);
                indices.Add(entry.Key.b);
            }
            result = new Mesh { name = source.name + " Edges", indexFormat = IndexFormat.UInt32 };
            result.SetVertices(vertices);
            result.SetIndices(indices.ToArray(), MeshTopology.Lines, 0);
            wires.Add(source, result);
            return result;
        }

        static MeshRenderer MeshObject(string name, Transform parent, Mesh mesh, Material material)
        {
            var obj = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            obj.transform.SetParent(parent, false);
            obj.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = obj.GetComponent<MeshRenderer>();
            var slots = new Material[mesh.subMeshCount];
            Array.Fill(slots, material);
            renderer.sharedMaterials = slots;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        Material MakeMaterial(Color tint, int queue, Texture2D texture = null)
        {
            var material = new Material(shader) { renderQueue = queue };
            material.SetColor("_BaseColor", tint);
            if (texture) material.SetTexture("_BaseMap", texture);
            materials.Add(material);
            return material;
        }

        static void Delete(GameObject obj) { if (obj) { obj.SetActive(false); Object.Destroy(obj); } }

        public void Dispose()
        {
            if (root) Delete(root.gameObject);
            Object.Destroy(quad);
            foreach (var mesh in wires.Values) Object.Destroy(mesh);
            foreach (var material in materials) Object.Destroy(material);
        }
    }
}
