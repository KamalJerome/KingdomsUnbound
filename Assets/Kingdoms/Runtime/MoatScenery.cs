using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Kingdoms
{
    internal sealed class MoatScenery : IDisposable
    {
        readonly Transform landscape;
        readonly GameObject[] modules;
        readonly MeshFilter meadow;
        readonly Mesh originalMeadow;
        GameObject root;
        Mesh carvedMeadow;
        MoatPlan displayed;

        public MoatScenery(Transform landscape, GameObject[] modules)
        {
            this.landscape = landscape;
            this.modules = modules;
            meadow = landscape.Find("Meadow")?.GetComponent<MeshFilter>();
            originalMeadow = meadow ? meadow.sharedMesh : null;
        }

        public void Refresh(MoatPlan moat)
        {
            if (displayed == moat) return;
            Clear();
            displayed = moat;
            if (moat == null) return;
            root = new GameObject("Moat");
            root.transform.SetParent(landscape, false);
            foreach (var section in moat.Sections)
            {
                var prefab = modules[(int)section.Module];
                var module = Object.Instantiate(prefab, root.transform);
                var rotation = Quaternion.Euler(0, section.Turn * 90, 0) * prefab.transform.localRotation;
                module.transform.SetLocalPositionAndRotation(section.Center, rotation);
                if (section.Module == MoatModule.Straight && section.Length == 1)
                    module.transform.localScale = Vector3.Scale(prefab.transform.localScale, new Vector3(.5f, 1, 1));
            }

            if (originalMeadow) meadow.sharedMesh = carvedMeadow = CutMeadow(originalMeadow.bounds, moat);
        }

        static Mesh CutMeadow(Bounds bounds, MoatPlan moat)
        {
            const float trenchFloor = -.9f;
            var vertices = new List<Vector3>();
            var indices = new List<int>();
            int firstRow = moat.Cells.Min(cell => cell.y);
            int lastRow = moat.Cells.Max(cell => cell.y);
            float left = bounds.min.x, right = bounds.max.x;
            Quad(left, right, WorldGrid.Side - firstRow, bounds.max.z, 0);
            Quad(left, right, bounds.min.z, WorldGrid.Side - lastRow - 1, 0);
            for (int row = firstRow; row <= lastRow; row++)
            {
                float north = WorldGrid.Side - row;
                float start = left;
                foreach (int x in moat.Cells.Where(cell => cell.y == row).Select(cell => cell.x).OrderBy(x => x))
                {
                    Quad(start, x, north - 1, north, 0);
                    Quad(x, x + 1, north - 1, north, trenchFloor);
                    var cell = new Vector2Int(x, row);
                    var nw = new Vector3(x, 0, north);
                    var ne = new Vector3(x + 1, 0, north);
                    var se = new Vector3(x + 1, 0, north - 1);
                    var sw = new Vector3(x, 0, north - 1);
                    if (!moat.Cells.Contains(cell + Vector2Int.down)) Wall(nw, ne);
                    if (!moat.Cells.Contains(cell + Vector2Int.right)) Wall(ne, se);
                    if (!moat.Cells.Contains(cell + Vector2Int.up)) Wall(se, sw);
                    if (!moat.Cells.Contains(cell + Vector2Int.left)) Wall(sw, nw);
                    start = x + 1;
                }
                Quad(start, right, north - 1, north, 0);
            }
            var mesh = new Mesh { name = "Meadow with Moat", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            return mesh;

            void Quad(float x0, float x1, float z0, float z1, float height)
            {
                if (x1 <= x0 || z1 <= z0) return;
                Face(new Vector3(x0, height, z1), new Vector3(x1, height, z1),
                    new Vector3(x1, height, z0), new Vector3(x0, height, z0));
            }

            void Wall(Vector3 a, Vector3 b) => Face(a, b, b + Vector3.up * trenchFloor, a + Vector3.up * trenchFloor);

            void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int i = vertices.Count;
                vertices.Add(a);
                vertices.Add(b);
                vertices.Add(c);
                vertices.Add(d);
                indices.Add(i); indices.Add(i + 1); indices.Add(i + 2);
                indices.Add(i); indices.Add(i + 2); indices.Add(i + 3);
            }
        }

        void Clear()
        {
            if (meadow) meadow.sharedMesh = originalMeadow;
            if (carvedMeadow) Object.Destroy(carvedMeadow);
            if (root)
            {
                root.SetActive(false);
                Object.Destroy(root);
            }
        }

        public void Dispose() => Clear();
    }
}
