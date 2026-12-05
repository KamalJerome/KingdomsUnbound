using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Kingdoms
{
    internal sealed class DefenseDrawing : IDisposable
    {
        readonly MeshFilter grid;
        readonly Mesh originalGrid, territoryGrid, drawing;
        readonly GameObject preview;
        readonly Material material;
        readonly PerimeterScenery scenery;
        readonly MoatScenery moat;
        readonly List<Vector3> vertices = new();
        readonly List<int> indices = new();

        public DefenseDrawing(Transform parent, GameObject gridLines, KingdomCatalog catalog)
        {
            grid = gridLines.GetComponent<MeshFilter>();
            scenery = new PerimeterScenery(gridLines.transform.parent.Find("Exterior Forest"));
            moat = new MoatScenery(gridLines.transform.parent, catalog.moatModules);
            originalGrid = grid.sharedMesh;
            territoryGrid = new Mesh { name = "Territory Grid", indexFormat = IndexFormat.UInt32 };
            drawing = new Mesh { name = "Perimeter Preview" };
            preview = new GameObject("Perimeter Preview", typeof(MeshFilter), typeof(MeshRenderer));
            preview.transform.SetParent(parent, false);
            preview.GetComponent<MeshFilter>().sharedMesh = drawing;
            material = new Material(catalog.layoutShader) { renderQueue = 3010 };
            var renderer = preview.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            preview.SetActive(false);
        }

        public void SetGrid(Settlement state, bool editing)
        {
            scenery.Refresh(state);
            moat.Refresh(state.Moat);
            var bounds = editing ? PerimeterPlan.DrawingBounds : state.Grid.Bounds;
            vertices.Clear();
            foreach (var cell in bounds.allPositionsWithin)
            {
                if (!Usable(cell)) continue;
                // Adjacent squares share edges. Emit the far two only at the edge of the grid.
                Edge(cell, cell + Vector2Int.right, .034f);
                Edge(cell, cell + Vector2Int.up, .034f);
                if (!Usable(cell + Vector2Int.right))
                    Edge(cell + Vector2Int.right, cell + Vector2Int.one, .034f);
                if (!Usable(cell + Vector2Int.up))
                    Edge(cell + Vector2Int.up, cell + Vector2Int.one, .034f);
            }
            territoryGrid.Clear();
            territoryGrid.SetVertices(vertices);
            indices.Clear();
            for (int i = 0; i < vertices.Count; i++) indices.Add(i);
            territoryGrid.SetIndices(indices.ToArray(), MeshTopology.Lines, 0);
            grid.sharedMesh = territoryGrid;

            bool Usable(Vector2Int cell) => editing ? KingdomTerrain.AllowsExpansion(cell) : state.Grid.IsBuildable(cell);
        }

        public void DrawOrigin(Vector2Int point)
        {
            vertices.Clear();
            indices.Clear();
            Square(WorldGrid.Center(point, Vector2Int.zero), .32f, .32f);
            UpdateMesh(new Color(.48f, .88f, .58f, .85f));
        }

        public void DrawPieces(IEnumerable<DefensePiece> pieces, bool valid, IEnumerable<MoatPlan.Section> trench = null)
        {
            vertices.Clear();
            indices.Clear();
            foreach (var piece in pieces)
            {
                var size = PerimeterPlan.Footprint(piece);
                Square(WorldGrid.Center(piece.Anchor, size), size.x - .10f, size.y - .10f);
            }
            if (trench != null)
                foreach (var section in trench)
                    Square(section.Center, section.Footprint.width - .10f, section.Footprint.height - .10f);
            UpdateMesh(valid ? new Color(.48f, .88f, .58f, .65f) : new Color(.96f, .32f, .27f, .65f));
        }

        void Edge(Vector2Int from, Vector2Int to, float height)
        {
            vertices.Add(WorldGrid.Center(from, Vector2Int.zero) + Vector3.up * height);
            vertices.Add(WorldGrid.Center(to, Vector2Int.zero) + Vector3.up * height);
        }

        void Square(Vector3 center, float width, float depth)
        {
            int i = vertices.Count;
            center.y = .081f;
            vertices.Add(center + new Vector3(-width / 2, 0, -depth / 2));
            vertices.Add(center + new Vector3(-width / 2, 0, depth / 2));
            vertices.Add(center + new Vector3(width / 2, 0, depth / 2));
            vertices.Add(center + new Vector3(width / 2, 0, -depth / 2));
            indices.Add(i); indices.Add(i + 1); indices.Add(i + 2);
            indices.Add(i); indices.Add(i + 2); indices.Add(i + 3);
        }

        void UpdateMesh(Color color)
        {
            drawing.Clear();
            drawing.SetVertices(vertices);
            drawing.SetTriangles(indices, 0);
            material.SetColor("_BaseColor", color);
            preview.SetActive(vertices.Count > 0);
        }

        public void Hide() => preview.SetActive(false);

        public void Dispose()
        {
            scenery.Dispose();
            moat.Dispose();
            if (grid) grid.sharedMesh = originalGrid;
            Object.Destroy(preview);
            Object.Destroy(drawing);
            Object.Destroy(territoryGrid);
            Object.Destroy(material);
        }
    }
}
