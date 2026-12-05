using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

public sealed class BuildingPlacementTest : MonoBehaviour
{
    [Serializable]
    public class Building
    {
        public string name;
        public Vector2Int size;
        public GameObject[] tiers;
    }

    [Serializable]
    class Record
    {
        public int type, tier, x, z, turn;
    }

    [Serializable]
    class Layout
    {
        public List<Record> buildings = new();
    }

    class Placed
    {
        public Record data;
        public GameObject model;
    }

    public Building[] catalog;
    public Camera view;
    const int Width = 28, Depth = 24;
    const string SaveKey = "KingdomsUnbound.PlacementTest.v1";
    static readonly Rect Panel = new(12, 12, 320, 305);
    readonly Dictionary<Vector2Int, Placed> occupied = new();
    readonly List<Placed> buildings = new();
    GameObject ghost;
    Material previewMaterial;
    Placed selected;
    int type = -1, turn;
    string status = "Choose a building to start.";

    void Start()
    {
        previewMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        previewMaterial.SetFloat("_Surface", 1);
        previewMaterial.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        previewMaterial.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        previewMaterial.SetInt("_ZWrite", 0);
        previewMaterial.SetOverrideTag("RenderType", "Transparent");
        previewMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        previewMaterial.renderQueue = (int)RenderQueue.Transparent;
    }

    static Vector2Int Size(Building item, int rotation) =>
        rotation % 2 == 0 ? item.size : new(item.size.y, item.size.x);

    static IEnumerable<Vector2Int> Cells(Record data, Vector2Int size)
    {
        for (int z = data.z; z < data.z + size.y; z++)
            for (int x = data.x; x < data.x + size.x; x++)
                yield return new Vector2Int(x, z);
    }

    readonly Dictionary<GameObject, float> groundOffsets = new();

    void Pose(Transform model, Record data, Vector2Int size)
    {
        var prefab = catalog[data.type].tiers[data.tier];
        if (!groundOffsets.TryGetValue(prefab, out float lift))
        {
            // Measure the freshly instantiated model in its authored upright orientation.
            var lod = model.GetComponent<LODGroup>();
            var renderers = lod ? lod.GetLODs()[0].renderers : model.GetComponentsInChildren<Renderer>();
            float bottom = float.PositiveInfinity;
            foreach (var renderer in renderers)
                if (renderer) bottom = Mathf.Min(bottom, renderer.bounds.min.y);
            lift = float.IsPositiveInfinity(bottom) ? 0f : model.position.y - bottom;
            groundOffsets.Add(prefab, lift);
        }

        // Apply grid yaw in world space without dropping the FBX axis conversion.
        var rotation = Quaternion.Euler(0, data.turn * 90, 0) * prefab.transform.rotation;
        model.SetPositionAndRotation(new Vector3(data.x + size.x * .5f, lift, data.z + size.y * .5f), rotation);
    }

    static bool Fits(Record data, Vector2Int size, Dictionary<Vector2Int, Placed> grid)
    {
        foreach (var cell in Cells(data, size))
            if (cell.x < 0 || cell.y < 0 || cell.x >= Width || cell.y >= Depth || grid.ContainsKey(cell))
                return false;
        return true;
    }

    void Choose(int index)
    {
        CancelPreview();
        selected = null;
        type = index;
        turn = 0;
        ghost = Instantiate(catalog[type].tiers[0]);
        foreach (var collider in ghost.GetComponentsInChildren<Collider>())
            collider.enabled = false;
        foreach (var group in ghost.GetComponentsInChildren<LODGroup>())
            group.ForceLOD(0);
        foreach (var renderer in ghost.GetComponentsInChildren<Renderer>())
        {
            renderer.sharedMaterial = previewMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }
        status = "Move over the grid. Click to place.";
    }

    void CancelPreview()
    {
        if (ghost) Destroy(ghost);
        ghost = null;
        type = -1;
    }

    void Update()
    {
        if (Mouse.current == null || Keyboard.current == null) return;
        var keyboard = Keyboard.current;
        var mouse = Mouse.current;
        if (keyboard.escapeKey.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame)
        {
            CancelPreview();
            selected = null;
            status = "Placement cancelled.";
        }
        if (keyboard.digit1Key.wasPressedThisFrame) Choose(0);
        if (keyboard.digit2Key.wasPressedThisFrame) Choose(1);
        if (keyboard.rKey.wasPressedThisFrame && ghost) turn = (turn + 1) % 4;
        if (keyboard.uKey.wasPressedThisFrame) Upgrade();
        if (keyboard.deleteKey.wasPressedThisFrame) Demolish();
        Vector2 pointer = mouse.position.ReadValue();
        var ray = view.ScreenPointToRay(pointer);
        if (Panel.Contains(new Vector2(pointer.x, Screen.height - pointer.y)) ||
            !new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float distance))
        {
            if (ghost) ghost.SetActive(false);
            return;
        }
        Vector3 hit = ray.GetPoint(distance);
        if (!ghost)
        {
            if (mouse.leftButton.wasPressedThisFrame)
            {
                occupied.TryGetValue(new Vector2Int(Mathf.FloorToInt(hit.x), Mathf.FloorToInt(hit.z)), out selected);
                status = selected == null ? "No building selected." :
                    $"{catalog[selected.data.type].name} Tier {selected.data.tier + 1} selected.";
            }
            return;
        }

        var size = Size(catalog[type], turn);
        var data = new Record {type = type, turn = turn,
            x = Mathf.FloorToInt(hit.x - (size.x - 1) * .5f),
            z = Mathf.FloorToInt(hit.z - (size.y - 1) * .5f)};
        bool valid = Fits(data, size, occupied);
        ghost.SetActive(true);
        Pose(ghost.transform, data, size);
        previewMaterial.SetColor("_BaseColor", valid ? new Color(.25f, 1, .44f, .55f) : new Color(1, .18f, .12f, .64f));
        if (mouse.leftButton.wasPressedThisFrame)
        {
            if (valid) Place(data);
            status = valid ? "Placed. Keep building or right-click to stop." : "Blocked by another building or the map edge.";
        }
    }

    void Place(Record data)
    {
        var size = Size(catalog[data.type], data.turn);
        var item = new Placed {data = data, model = Instantiate(catalog[data.type].tiers[data.tier])};
        Pose(item.model.transform, data, size);
        foreach (var cell in Cells(data, size)) occupied.Add(cell, item);
        buildings.Add(item);
    }

    void Upgrade()
    {
        if (selected == null) return;
        var data = selected.data;
        var item = catalog[data.type];
        if (data.tier + 1 >= item.tiers.Length) { status = "Already at the highest tier."; return; }
        var replacement = Instantiate(item.tiers[++data.tier]);
        Pose(replacement.transform, data, Size(item, data.turn));
        Destroy(selected.model);
        selected.model = replacement;
        status = $"Upgraded to {item.name} Tier {data.tier + 1}.";
    }

    void Demolish()
    {
        if (selected == null) return;
        foreach (var cell in Cells(selected.data, Size(catalog[selected.data.type], selected.data.turn)))
            occupied.Remove(cell);
        Destroy(selected.model);
        buildings.Remove(selected);
        selected = null;
        status = "Demolished. Cells are available again.";
    }

    void Save()
    {
        var layout = new Layout();
        foreach (var item in buildings) layout.buildings.Add(item.data);
        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(layout));
        PlayerPrefs.Save();
        status = $"Saved {buildings.Count} building(s).";
    }

    void Load()
    {
        if (!PlayerPrefs.HasKey(SaveKey)) { status = "No saved layout yet."; return; }
        var layout = JsonUtility.FromJson<Layout>(PlayerPrefs.GetString(SaveKey));
        var validated = new Dictionary<Vector2Int, Placed>();
        foreach (var item in layout.buildings)
        {
            if (item.type < 0 || item.type >= catalog.Length || item.tier < 0 ||
                item.tier >= catalog[item.type].tiers.Length || item.turn < 0 || item.turn > 3 ||
                !Fits(item, Size(catalog[item.type], item.turn), validated))
            { status = "Saved layout contains an invalid building."; return; }
            foreach (var cell in Cells(item, Size(catalog[item.type], item.turn))) validated.Add(cell, null);
        }
        CancelPreview();
        foreach (var item in buildings) Destroy(item.model);
        buildings.Clear();
        occupied.Clear();
        selected = null;
        foreach (var item in layout.buildings) Place(item);
        status = $"Loaded {buildings.Count} building(s).";
    }

    void OnGUI()
    {
        GUILayout.BeginArea(Panel, GUI.skin.box);
        GUILayout.Label("KINGDOMS UNBOUND  /  PLACEMENT TEST");
        if (GUILayout.Button("1   House  /  3 × 3")) Choose(0);
        if (GUILayout.Button("2   Stables  /  10 × 8")) Choose(1);
        GUILayout.Label("Click to place or select   •   R rotate");
        GUILayout.Label("Right-click or Esc cancels placement");
        GUI.enabled = selected != null;
        if (GUILayout.Button("Upgrade selected  [U]")) Upgrade();
        if (GUILayout.Button("Demolish selected  [Delete]")) Demolish();
        GUI.enabled = true;
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Save layout")) Save();
        if (GUILayout.Button("Load layout")) Load();
        GUILayout.EndHorizontal();
        GUILayout.Label(status);
        GUILayout.Label($"{buildings.Count} building(s)  /  {occupied.Count} occupied cells");
        GUILayout.EndArea();
    }

    void OnDestroy()
    {
        if (previewMaterial) Destroy(previewMaterial);
    }
}

