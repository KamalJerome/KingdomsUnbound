using System.Collections.Generic;
using System.Linq;
using Kingdoms;
using UnityEditor;
using UnityEngine;

public static class StarterLandscape
{
    static readonly Color Meadow = new(.37f, .49f, .23f), Ridge = new(.32f, .37f, .37f),
        Summit = new(.70f, .75f, .73f);
    static readonly Color[] PineColors = { new(.15f, .29f, .17f), new(.21f, .36f, .20f), new(.27f, .40f, .20f) };

    public static GameObject Create()
    {
        var world = new GameObject("Scenic Landscape").transform;
        var grass = new Faces();
        grass.Patch(-112, -112, 244, 244, 0);
        Bake(world, "Meadow", grass, Meadow);

        var mountains = KingdomTerrain.Mountains().ToArray();
        var (ranges, peaks) = CreateMountainMeshes(mountains);
        Attach(world, ranges.name, ranges, StarterKingdomAuthoring.Material(ranges.name, Ridge));
        Attach(world, peaks.name, peaks, StarterKingdomAuthoring.Material(peaks.name, Summit));
        AddForest(world, mountains.Select(mountain => (new Vector2(mountain.Center.x, mountain.Center.z), mountain.Radius)).ToArray());

        var fog = new Faces();
        fog.Patch(KingdomTerrain.FogMin, KingdomTerrain.FogMin, KingdomTerrain.FogSpan, KingdomTerrain.FogSpan, 0);
        var shader = Shader.Find("Kingdoms/Rolling Fog");
        if (!shader) throw new System.InvalidOperationException("The rolling fog shader could not be loaded.");
        for (int i = 0; i < 3; i++)
        {
            var material = StarterKingdomAuthoring.Material($"Fog Layer {i + 1}", Color.white, shader: shader);
            material.SetColor("_Color", new Color(.68f, .77f, .74f, .32f - i * .04f));
            material.SetVector("_Drift", new Vector4(.65f - i * .21f, .22f + i * .19f));
            EditorUtility.SetDirty(material);
            var layer = Attach(world, $"Rolling Fog {i + 1}", fog.ToMesh("Fog Sheet"), material);
            layer.transform.localPosition = new Vector3(0, .50f + i * 1.9f, 0);
            var renderer = layer.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        var grid = Attach(world, "Starter Plot Grid", CreateStarterGrid(),
            StarterKingdomAuthoring.Material("Grid", new Color(.95f, .84f, .53f, .65f), true, true));
        grid.SetActive(false);
        return grid;
    }

    internal static Mesh CreateStarterGrid()
    {
        var mesh = new Mesh { name = "Starter Plot Grid" };
        var lines = new List<Vector3>();
        var bounds = PerimeterPlan.StarterBounds;
        for (int x = bounds.xMin; x <= bounds.xMax; x++)
            Line(new Vector2Int(x, bounds.yMin), new Vector2Int(x, bounds.yMax));
        for (int y = bounds.yMin; y <= bounds.yMax; y++)
            Line(new Vector2Int(bounds.xMin, y), new Vector2Int(bounds.xMax, y));
        mesh.SetVertices(lines);
        mesh.SetIndices(Enumerable.Range(0, lines.Count).ToArray(), MeshTopology.Lines, 0);
        return mesh;

        void Line(Vector2Int from, Vector2Int to)
        {
            lines.Add(WorldGrid.Center(from, Vector2Int.zero) + Vector3.up * .034f);
            lines.Add(WorldGrid.Center(to, Vector2Int.zero) + Vector3.up * .034f);
        }
    }

    internal static (Mesh ranges, Mesh peaks) CreateMountainMeshes(IEnumerable<KingdomTerrain.Mountain> mountains)
    {
        var ranges = new Faces();
        var peaks = new Faces();
        foreach (var mountain in mountains)
        {
            ranges.Connect(mountain.Center, mountain.Radius, mountain.Shoulder, mountain.ShoulderRadius, 6, mountain.Angle);
            peaks.Connect(mountain.Shoulder, mountain.ShoulderRadius, mountain.Summit, 0, 6, mountain.Angle);
        }
        return (ranges.ToMesh("Mountain Ranges"), peaks.ToMesh("Mountain Peaks"));
    }

    static void AddForest(Transform world, (Vector2 center, float radius)[] mountains)
    {
        var forest = new GameObject("Exterior Forest").transform;
        forest.SetParent(world, false);
        var random = new System.Random(8031);
        float Range(float low, float high) => Mathf.Lerp(low, high, (float)random.NextDouble());
        var placements = new List<Vector2>();
        var trunks = new Faces();
        var canopies = PineColors.Select(_ => new Faces()).ToArray();
        var groves = new (Vector2 center, int count, float radius)[]
        {
            (new(-7, 6), 8, 3.4f), (new(5, -8), 5, 3.5f), (new(24, -6), 11, 5),
            (new(28, 12), 13, 5.8f), (new(14, 29), 11, 5.5f), (new(-7, 25), 10, 5),
            (new(-16, 11), 14, 6.5f), (new(-7, -16), 11, 5.4f), (new(19, -20), 12, 6.5f),
            (new(39, -2), 17, 7.5f), (new(35, 34), 16, 7.7f), (new(0, 40), 15, 7.5f),
            (new(-24, 27), 19, 8), (new(18, 48), 16, 7.5f)
        };

        foreach (var grove in groves)
        {
            int planted = 0;
            for (int attempt = 0; attempt < grove.count * 9 && planted < grove.count; attempt++)
            {
                float angle = Range(0, Mathf.PI * 2);
                float spread = Mathf.Sqrt(Range(0, 1)) * grove.radius;
                var point = grove.center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * spread;
                if (point.x > -4 && point.x < 24 && point.y > -4 && point.y < 24) continue;
                if (mountains.Any(mountain => (mountain.center - point).sqrMagnitude < mountain.radius * mountain.radius)) continue;
                if (placements.Any(previous => (previous - point).sqrMagnitude < 1.4f * 1.4f)) continue;
                placements.Add(point);
                planted++;

                var center = new Vector3(point.x, -.015f, point.y);
                float height = Range(1.7f, 4.8f), width = height * Range(.21f, .34f), yaw = Range(0, Mathf.PI * 2);
                trunks.Connect(center, width * .145f, center + Vector3.up * (height * .58f), width * .09f, 5, yaw);
                int shade = random.Next(canopies.Length);
                for (int layer = 0; layer < 3; layer++)
                {
                    float baseHeight = height * (.23f + layer * .19f);
                    var baseCenter = center + Vector3.up * baseHeight;
                    float radius = width * (1 - layer * .20f);
                    var leaves = canopies[shade];
                    leaves.Connect(baseCenter, radius * .42f, baseCenter + Vector3.up * (height * .035f), radius, 6, yaw);
                    leaves.Connect(baseCenter + Vector3.up * (height * .035f), radius,
                        baseCenter + Vector3.up * (height * .39f), 0, 6, yaw);
                }
            }
        }

        Bake(forest, "Forest Trunks", trunks, new Color(.32f, .23f, .15f));
        for (int i = 0; i < canopies.Length; i++)
            Bake(forest, $"Forest Canopy {i + 1}", canopies[i], PineColors[i]);
    }

    static void Bake(Transform parent, string name, Faces faces, Color color) =>
        Attach(parent, name, faces.ToMesh(name), StarterKingdomAuthoring.Material(name, color));

    static GameObject Attach(Transform parent, string name, Mesh mesh, Material material)
    {
        string path = $"{StarterKingdomAuthoring.Generated}/{name}.asset";
        var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (old) { EditorUtility.CopySerialized(mesh, old); Object.DestroyImmediate(mesh); mesh = old; }
        else AssetDatabase.CreateAsset(mesh, path);
        var obj = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        obj.transform.SetParent(parent, false);
        obj.GetComponent<MeshFilter>().sharedMesh = mesh;
        obj.GetComponent<MeshRenderer>().sharedMaterial = material;
        return obj;
    }

    sealed class Faces
    {
        readonly List<Vector3> points = new();
        readonly List<int> triangles = new();

        public void Patch(float x, float z, float width, float depth, float y)
        {
            var near = new Vector3(x, y, z);
            var far = new Vector3(x + width, y, z + depth);
            Triangle(near, new Vector3(x, y, z + depth), far);
            Triangle(near, far, new Vector3(x + width, y, z));
        }

        public void Connect(Vector3 bottom, float radius, Vector3 top, float upperRadius, int sides, float angle)
        {
            for (int i = 0; i < sides; i++)
            {
                Vector3 a = Direction(i), b = Direction(i + 1);
                Triangle(bottom + a * radius, top + a * upperRadius, bottom + b * radius);
                if (upperRadius > 0) Triangle(bottom + b * radius, top + a * upperRadius, top + b * upperRadius);
            }
            Vector3 Direction(int i)
            {
                var t = angle + i * 2 * Mathf.PI / sides;
                return new Vector3(Mathf.Cos(t), 0, Mathf.Sin(t));
            }
        }

        void Triangle(Vector3 a, Vector3 b, Vector3 c)
        {
            int first = points.Count;
            points.Add(a); points.Add(b); points.Add(c);
            triangles.Add(first); triangles.Add(first + 1); triangles.Add(first + 2);
        }

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(points);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            return mesh;
        }
    }
}

