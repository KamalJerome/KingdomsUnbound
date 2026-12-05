using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kingdoms
{
    internal sealed class PerimeterScenery : IDisposable
    {
        sealed class ForestBatch
        {
            public readonly MeshFilter Filter;
            public readonly Mesh Source;
            public Mesh Cleared;
            public List<(Vector2Int cell, List<int> indices)> Parts;

            public ForestBatch(MeshFilter filter) => (Filter, Source) = (filter, filter.sharedMesh);
        }

        readonly List<ForestBatch> batches = new();
        PerimeterPlan displayed;
        MoatPlan displayedMoat;

        public PerimeterScenery(Transform forest)
        {
            if (!forest) return;
            foreach (var filter in forest.GetComponentsInChildren<MeshFilter>())
                if (filter.sharedMesh && filter.sharedMesh.isReadable) batches.Add(new ForestBatch(filter));
        }

        public void Refresh(Settlement state)
        {
            if (displayed == state.Perimeter && displayedMoat == state.Moat) return;
            displayed = state.Perimeter;
            displayedMoat = state.Moat;
            foreach (var batch in batches)
            {
                batch.Parts ??= ReadParts(batch);
                batch.Cleared ??= Object.Instantiate(batch.Source);
                var indices = new List<int>();
                foreach (var (cell, triangles) in batch.Parts)
                    if (!state.Grid.IsBuildable(cell) && state.Grid.At(cell)?.Definition.copies != CopyRule.Perimeter &&
                        displayedMoat?.Cells.Contains(cell) != true)
                        indices.AddRange(triangles);
                batch.Cleared.SetTriangles(indices, 0);
                batch.Filter.sharedMesh = batch.Cleared;
            }
        }

        static List<(Vector2Int cell, List<int> indices)> ReadParts(ForestBatch batch)
        {
            // The landscape combines its disconnected trunks and canopy shells into a few meshes.
            // Rejoin each shell's flat-shaded triangles by their shared positions.
            var vertices = batch.Source.vertices;
            var triangles = batch.Source.triangles;
            var parent = new int[vertices.Length];
            var distinct = new Dictionary<Vector3Int, int>();
            for (int i = 0; i < vertices.Length; i++)
            {
                var point = Vector3Int.RoundToInt(vertices[i] * 10000);
                if (!distinct.TryGetValue(point, out int first)) distinct.Add(point, first = i);
                parent[i] = first;
            }
            for (int i = 0; i < triangles.Length; i += 3)
            {
                parent[Root(triangles[i + 1])] = Root(triangles[i]);
                parent[Root(triangles[i + 2])] = Root(triangles[i]);
            }
            var components = new Dictionary<int, (Bounds bounds, List<int> indices)>();
            for (int i = 0; i < triangles.Length; i += 3)
            {
                int key = Root(triangles[i]);
                if (!components.TryGetValue(key, out var part))
                    part = (new Bounds(vertices[triangles[i]], Vector3.zero), new List<int>());
                for (int j = i; j < i + 3; j++)
                {
                    part.bounds.Encapsulate(vertices[triangles[j]]);
                    part.indices.Add(triangles[j]);
                }
                components[key] = part;
            }
            var result = new List<(Vector2Int cell, List<int> indices)>(components.Count);
            foreach (var part in components.Values)
                result.Add((WorldGrid.WorldToCell(batch.Filter.transform.TransformPoint(part.bounds.center)), part.indices));
            return result;

            int Root(int index)
            {
                while (parent[index] != index)
                {
                    parent[index] = parent[parent[index]];
                    index = parent[index];
                }
                return index;
            }
        }

        public void Dispose()
        {
            foreach (var batch in batches)
            {
                if (batch.Filter) batch.Filter.sharedMesh = batch.Source;
                if (batch.Cleared) Object.Destroy(batch.Cleared);
            }
        }
    }
}
