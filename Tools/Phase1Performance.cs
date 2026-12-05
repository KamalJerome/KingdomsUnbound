using System.Diagnostics;
using System.Reflection;
using Kingdoms;
using Unity.Profiling;
using UnityEngine.SceneManagement;

const string starter = "Assets/Kingdoms/StarterKingdom.unity";
const BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
if (!Application.isPlaying || SceneManager.GetActiveScene().name != "StartMenu")
    throw new InvalidOperationException("Start Play Mode at the Start Menu before running this profile.");

var medium = new Vector2Int[] { new(-11, -10), new(31, -10), new(31, 30), new(-11, 30) };
var valley = new Vector2Int[]
{
    new(-22, -22), new(5, -22), new(5, -38), new(15, -38), new(15, -22), new(42, -22),
    new(42, 5), new(58, 5), new(58, 15), new(42, 15), new(42, 42), new(15, 42),
    new(15, 58), new(5, 58), new(5, 42), new(-22, 42), new(-22, 15), new(-38, 15),
    new(-38, 5), new(-22, 5)
};
var results = new List<object>();
KingdomGame game = null;
void CaptureScene(Scene scene, LoadSceneMode mode)
{
    if (scene.path != starter) return;
    game = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<KingdomGame>()).Single();
    game.enabled = false;
}

SceneManager.sceneLoaded += CaptureScene;
try
{
    foreach (var (name, outline, ornaments) in new[]
    {
        ("Starter", (Vector2Int[])null, 8), ("Mid-size", medium, 45), ("Valley stress", valley, 170)
    })
    {
        await Wait.For(SceneManager.LoadSceneAsync(starter));
        var state = new Settlement(game.Catalog, 60);
        var definitions = game.Catalog.buildings.ToDictionary(item => item.id);
        void CompleteWork(PlacedBuilding building)
        {
            if (building.PendingLevel != 0) state.Advance(building.ReadyAt);
        }
        void Build(string id, Vector2Int site)
        {
            var error = state.Place(definitions[id], site, 2, state.SimulatedAt, out var placed);
            if (error != null) throw new InvalidOperationException($"{name}: {id} at {site}: {error}");
            CompleteWork(placed);
        }
        if (outline != null)
        {
            while (state.CastleLevel < 9)
            {
                var error = state.Upgrade(state.Castle, state.SimulatedAt);
                if (error != null) throw new InvalidOperationException(error);
                CompleteWork(state.Castle);
            }
        }
        Build("lumberyard", new(14, 0));
        Build("quarry", new(14, 7));
        Build("farm", new(14, 14));
        Build("mine", new(7, 14));
        if (outline != null)
        {
            state.Advance(state.SimulatedAt + 14400);
            var error = state.ExpandWalls(outline, state.SimulatedAt);
            if (error != null) throw new InvalidOperationException($"{name}: {error}");
            state.Advance(state.DefenseJobs.Single().ReadyAt);
        }
        var sites = new List<Vector2Int>();
        foreach (var cell in state.Grid.Bounds.allPositionsWithin)
            if (state.Grid.IsBuildable(cell)) sites.Add(cell);
        sites.Sort((left, right) => (left - new Vector2Int(10, 10)).sqrMagnitude
            .CompareTo((right - new Vector2Int(10, 10)).sqrMagnitude));
        string[] ids = { "garden", "statue", "fountain", "flag_decoration" };
        for (int i = 0; i < ornaments; i++)
        {
            string id = ids[i % ids.Length];
            var card = definitions[id];
            var site = sites.First(cell => state.Grid.Check(cell, card.footprint) == null);
            if (state.BuildBlock(card) != null) state.Advance(state.SimulatedAt + 3600);
            Build(id, site);
        }
        var scene = SceneManager.GetActiveScene();
        var hud = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<KingdomHud>()).Single();
        typeof(KingdomGame).GetMethod("ShowSettlement", privateInstance).Invoke(game, new object[] { state });
        hud.Initialize(game);
        var stopwatch = Stopwatch.StartNew();
        double sampleTime = state.SimulatedAt;
        for (int i = 1; i <= 300; i++) state.Advance(sampleTime + i);
        double simulationMs = stopwatch.Elapsed.TotalMilliseconds;

        using var drawCalls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
        var frameTimes = new List<float>();
        long maximumDrawCalls = 0;
        for (int i = 0; i < 55; i++)
        {
            int frame = Time.frameCount;
            await Wait.Until(() => Time.frameCount > frame);
            if (i < 12) continue;
            frameTimes.Add(Time.unscaledDeltaTime * 1000);
            if (drawCalls.Valid) maximumDrawCalls = Math.Max(maximumDrawCalls, drawCalls.LastValue);
        }
        frameTimes.Sort();
        results.Add(new
        {
            layout = name, bounds = $"{state.Grid.Bounds.width}x{state.Grid.Bounds.height}", entities = state.Buildings.Count,
            simulationMs = Math.Round(simulationMs, 2), medianFrameMs = Math.Round(frameTimes[frameTimes.Count / 2], 2),
            p95FrameMs = Math.Round(frameTimes[(int)(frameTimes.Count * .95)], 2), maxDrawCalls = maximumDrawCalls
        });
    }
    return new { viewport = $"{Screen.width}x{Screen.height}", scenarios = results.ToArray() };
}
finally
{
    SceneManager.sceneLoaded -= CaptureScene;
}
